// Güncelleme: GitHub'daki son sürümün numarasına bakar, istenirse program dosyasını değiştirip yeniden açar. Kullanım bilgisi göndermez; ayar, resim ve seslere dokunmaz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;

static class Guncelleme {
    // --yayin=http://127.0.0.1:<kapı>: yalnız bu bilgisayardaki sahte yayınla deneme
    static readonly string Deneme = Environment.GetCommandLineArgs().Where(x => x.StartsWith("--yayin=http://127.0.0.1:")).Select(x => x.Substring(8)).FirstOrDefault();
    static string Son { get { return (Deneme ?? "https://api.github.com/repos/yapaycii/finito") + "/releases/latest"; } } static string Indirme { get { return (Deneme ?? "https://github.com/yapaycii/finito") + "/releases/download/"; } }
    static string Exe { get { return Assembly.GetExecutingAssembly().Location; } }
    public class Yeni { public Version Surum; public string Adres, Ozet; }
    public static bool Olagan(Exception e) { return e is WebException || e is IOException || e is UnauthorizedAccessException || e is InvalidDataException || e is ArgumentException || e is FormatException || e is OverflowException || e is KeyNotFoundException || e is InvalidOperationException || e is InvalidCastException || e is NullReferenceException || e is System.ComponentModel.Win32Exception; }   // beklenmedik cevap ve yazılamayan klasör

    // Yayın sayfası yok (404): ertesi gün yeniden bakılır. İnternetsizlik, istek sınırı ve sunucu hatasında bir saat sonra.
    public static bool Yok(Exception e) { var w = e as WebException; var y = w == null ? null : w.Response as HttpWebResponse; return y != null && y.StatusCode == HttpStatusCode.NotFound; }
    public static string Neden(Exception e) {
        var w = e as WebException; if (w != null) return w.Response == null ? Soz.S("Güncellenemedi. İnternetin açık mı, bak ve yeniden dene.", "The update didn't work. Check your internet connection and try again.") : Soz.S("GitHub şu an yanıt vermiyor. Biraz sonra yeniden dene.", "GitHub is not responding right now. Try again later.");
        if (e is UnauthorizedAccessException || e is IOException && !(e is InvalidDataException)) return Soz.S("Güncellenemedi. Programın klasörüne yazılamıyor.", "The update didn't work. The app's folder can't be written to."); return Soz.S("Güncellenemedi, eski sürüm yerinde. Biraz sonra yeniden dene.", "The update didn't work, your version is unchanged. Try again later.");
    }

    public static Yeni Bak() { return Oku(System.Text.Encoding.UTF8.GetString(Indir(Son, 10000)), new Version(Kimlik.Surum)); }   // yeni sürüm yoksa null
    public static Yeni Oku(string json, Version simdi) {
        var m = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json); var v = new Version(((string)m["tag_name"]).TrimStart('v')); if (v <= simdi) return null;
        var d = ((System.Collections.IEnumerable)m["assets"]).Cast<Dictionary<string, object>>().First(x => (string)x["name"] == Kimlik.Dosya + ".zip"); string adres = (string)d["browser_download_url"], ozet = (string)d["digest"];
        if (!adres.StartsWith(Indirme, StringComparison.OrdinalIgnoreCase) || !ozet.StartsWith("sha256:")) throw new InvalidDataException(); return new Yeni { Surum = v, Adres = adres, Ozet = ozet.Substring(7) };
    }
    static byte[] Indir(string adres, int sure) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; var r = (HttpWebRequest)WebRequest.Create(adres); r.UserAgent = "Finito"; r.Timeout = r.ReadWriteTimeout = sure;   // GitHub adsız isteği geri çevirir
        using (var y = r.GetResponse()) using (var s = y.GetResponseStream()) { var m = new MemoryStream(); var b = new byte[65536]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 50 << 20) throw new InvalidDataException(); } return m.ToArray(); }
    }

    // İndirir, değiştirir, yeni sürümü başlatır; dönünce çağıran programı kapatmalı. Olmazsa eskisi yerinde kalır.
    public static void Kur(Yeni y) {
        var zip = Indir(y.Adres, 30000); using (var s = SHA256.Create()) if (!BitConverter.ToString(s.ComputeHash(zip)).Replace("-", "").Equals(y.Ozet, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
        Degistir(zip, y.Surum, Exe, () => Process.Start(new ProcessStartInfo(Exe, "--bekle=" + Process.GetCurrentProcess().Id + string.Concat(Environment.GetCommandLineArgs().Skip(1).Where(a => !a.StartsWith("--bekle=") && a != "--sessiz").Select(a => " \"" + a + "\""))) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(Exe) }));
    }
    public static void Degistir(byte[] zip, Version surum, string exe, Action baslat) {
        string yeni = exe + ".yeni", eski = exe + ".eski"; 
        try {
            using (var z = new ZipArchive(new MemoryStream(zip))) using (var g = z.Entries.First(e => e.Name == Kimlik.Dosya + ".exe").Open()) using (var f = File.Create(yeni)) g.CopyTo(f);
            var b = FileVersionInfo.GetVersionInfo(yeni); if (b.ProductName != Kimlik.Ad || new Version(b.FileMajorPart, b.FileMinorPart, b.FileBuildPart) != surum) throw new InvalidDataException();
            File.Delete(eski); File.Move(exe, eski);   // çalışan dosya silinemez ama adı değişebilir
            try { File.Move(yeni, exe); baslat(); } catch (Exception) { File.Delete(exe); File.Move(eski, exe); throw; }
        } finally { File.Delete(yeni); }
    }
    // Güncellemeden sonra açılan kopya önce eskisinin kapanmasını bekler, sonra onun dosyasını siler.
    public static void Bekle(int pid) {
        try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(15000); } catch (ArgumentException) { }
        new Thread(() => { for (int i = 0; i < 20; i++) try { File.Delete(Exe + ".eski"); return; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(500); } }) { IsBackground = true }.Start();
    }
}
