// Claude Code çalışıyor mu? Claude Code her açık oturum için ~/.claude/sessions/<süreç no>.json tutar; içindeki
// "status" alanı ("claude agents --json" komutunun gösterdiği) busy, idle ya da waiting olur. Yalnız okunur ve
// yalnız dört alana bakılır: pid, procStart, status, statusUpdatedAt. Sohbetin kendisi başka yerdedir, ona hiç bakılmaz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class Oturum { public int Pid; public string Durum; public double Once; }  // Once: durum kaç saniyedir böyle

static class Oturumlar {
    public static bool DurumYok;   // dosya var ama durum alanı yok: Claude Code'un bu sürümü bilgi vermiyor
    static string Al(string s, string ad) { var m = Regex.Match(s, "\"" + ad + "\":\\s*\"?([A-Za-z0-9_]+)"); return m.Success ? m.Groups[1].Value : null; }
    public static IEnumerable<string> Klasorler() {
        string o = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"), e = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
        return new[] { o, e }.Where(x => !string.IsNullOrEmpty(x)).Select(x => Path.Combine(x, "sessions")).Distinct(StringComparer.OrdinalIgnoreCase);
    }
    public static List<Oturum> Oku(IEnumerable<string> klasorler) {
        var L = new List<Oturum>(); int dosya = 0;
        foreach (var k in klasorler) {
            string[] D; try { D = Directory.GetFiles(k, "*.json"); } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
            foreach (var f in D) {
                string s; try { using (var a = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(a, Encoding.UTF8)) s = r.ReadToEnd(); }
                catch (IOException) { s = null; } catch (UnauthorizedAccessException) { s = null; }
                int pid; if (!int.TryParse(Path.GetFileNameWithoutExtension(f), out pid)) continue;
                // Yazılırken okunan yarım dosya: oturum yok sayılmaz, bir sonraki bakışta düzelir.
                if (string.IsNullOrEmpty(s) || !s.TrimEnd().EndsWith("}")) { L.Add(new Oturum { Pid = pid }); continue; }
                if (!Yasiyor(pid, Al(s, "procStart"))) continue;
                var d = Al(s, "status"); dosya++; if (d == null) continue;
                double ms; double.TryParse(Al(s, "statusUpdatedAt") ?? "", out ms);
                double once = ms > 0 ? (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds - ms / 1000 : 0;
                L.Add(new Oturum { Pid = pid, Durum = d, Once = Math.Max(0, once) });
            }
        }
        DurumYok = dosya > 0 && L.All(x => x.Durum == null); return L;
    }
    // Çöken Claude dosyasını silemez; numarası başka programa geçmiş olabilir. O yüzden başlama anı da karşılaştırılır.
    static bool Yasiyor(int pid, string baslama) {
        try { using (var p = Process.GetProcessById(pid)) { long b; return !long.TryParse(baslama, out b) || Math.Abs(p.StartTime.ToFileTimeUtc() - b) < 20000000L; } }
        catch (ArgumentException) { return false; } catch (InvalidOperationException) { return false; } catch (System.ComponentModel.Win32Exception) { return true; }
    }
}

// Oturumların durumundan olay çıkarır. Ekran, ses ve dosya bilmez; testi kolay olsun diye ayrı.
class Izleyici {
    class Is { public double Sure, Bos, Bekleme; public bool Calisiyor; }
    readonly Dictionary<int, Is> isler = new Dictionary<int, Is>();
    bool ilk = true;
    public double EnKisa = 10;                         // bundan kısa işte haber verilmez
    public readonly List<double> Bitenler = new List<double>();   // haber verilecek işlerin süreleri
    public int Calisan { get { return isler.Values.Count(x => x.Calisiyor && x.Bekleme == 0); } }
    public bool Soru { get { return isler.Values.Any(x => x.Bekleme >= 2); } }
    public double Sure { get { return isler.Values.Where(x => x.Calisiyor).Select(x => x.Sure).DefaultIfEmpty(0).Max(); } }

    // dt: son bakıştan beri geçen saniye. Uykuda geçen süre işe sayılmaz, o yüzden sınırlanır.
    public void Bak(List<Oturum> L, double dt) {
        dt = Math.Min(Math.Max(dt, 0), 3);
        foreach (var pid in isler.Keys.Except(L.Select(x => x.Pid)).ToList()) isler.Remove(pid);  // Claude kapandı: söylenecek bir şey yok
        foreach (var o in L) {
            Is i; bool yeni = !isler.TryGetValue(o.Pid, out i); if (yeni) isler[o.Pid] = i = new Is();
            switch (o.Durum) {
                case "busy":
                    if (!i.Calisiyor) { i.Calisiyor = true; i.Sure = yeni && ilk ? Math.Min(o.Once, 12 * 3600) : 0; } else i.Sure += dt;
                    i.Bos = i.Bekleme = 0; break;
                case "waiting":
                    // İzin çoğu zaman hemen verilir; iki saniyeden kısa bekleme soru sayılmaz.
                    if (!i.Calisiyor) { i.Calisiyor = true; i.Sure = 0; }
                    i.Bos = 0; i.Bekleme += dt + .001; break;
                case "idle":
                    if (!i.Calisiyor) break;
                    // Sıradaki mesaja geçerken durum bir an boşa düşebilir; bitti demeden önce beklenir.
                    i.Bos += dt; i.Bekleme = 0; if (i.Bos < 1.5) break;
                    i.Calisiyor = false; if (i.Sure >= EnKisa) Bitenler.Add(i.Sure); i.Sure = 0; break;
                default: break;  // yarım okunan dosya ya da tanınmayan durum: eskisi geçerli
            }
        }
        ilk = false;
    }
}
