// Ayarlar programın yanında, ayar.txt (İngilizce pakette settings.txt) içinde "ad=değer" satırlarıyla durur.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

class Ayar {
    public bool Goster = true, Soru = true, Guncel = true, Kisayol; public string Figur = "incebelli", Dil = "", Ses = "vurma", Kose = "sagalt", Ekran = "ana"; public int Boy = 100, EnKisa = 10;
    public static string Klasor = AppDomain.CurrentDomain.BaseDirectory; static string Dosya { get { return Path.Combine(Klasor, Ad("ayar.txt", "settings.txt")); } }
    // İngilizce pakette dosya adları da İngilizcedir. Türkçe paketle başlamış klasör eski adlarıyla sürer.
    public static string Ad(string tr, string en) { return Kimlik.Dil == "en" && !File.Exists(Path.Combine(Klasor, "ayar.txt")) ? en : tr; }
    public static readonly string[] Koseler = { "sagalt", "solalt", "sagust", "solust" }, Sesler = { "vurma", "kendi", "sessiz" }, Ekranlar = { "ana", "fare" }, Diller = { "tr", "en" }; public static readonly int[] Boylar = { 100, 132 }, Kisalar = { 1, 10, 30, 60, 300 };
    // Dil: yeni kullanıcıda paketin dili. Dil seçmeden kullanmış olan, bugüne kadar gördüğü Windows dilinde kalır.
    public static Ayar Oku() {
        var a = new Ayar(); Dictionary<string, string> D;
        try { D = File.ReadAllLines(Dosya).Select(x => x.Split(new[] { '=' }, 2)).Where(p => p.Length == 2).GroupBy(p => p[0].Trim()).ToDictionary(g => g.Key, g => g.Last()[1].Trim()); }
        catch (FileNotFoundException) { a.Dil = Kimlik.Dil; return a; } catch (IOException) { a.Dil = Soz.Sistem; return a; } catch (UnauthorizedAccessException) { a.Dil = Soz.Sistem; return a; }
        Func<string, string, string[], string> s = (k, y, L) => D.ContainsKey(k) && (L == null || L.Contains(D[k])) ? D[k] : y; Func<string, int, int[], int> n = (k, y, L) => { int v; return D.ContainsKey(k) && int.TryParse(D[k], out v) && L.Contains(v) ? v : y; };
        a.Goster = s("goster", "1", null) != "0"; a.Soru = s("soru", "1", null) != "0"; a.Figur = s("figur", s("bardak", a.Figur, null), null); a.Dil = s("dil", Soz.Sistem, Diller); a.Guncel = s("guncel", "1", null) != "0"; a.Kisayol = s("kisayol", "0", null) == "1"; a.Ses = s("ses", a.Ses, Sesler); a.Kose = s("kose", a.Kose, Koseler); a.Ekran = s("ekran", a.Ekran, Ekranlar); a.Boy = n("boy", a.Boy, Boylar); a.EnKisa = n("enkisa", a.EnKisa, Kisalar); return a;
    }
    public bool Yaz() {
        try { File.WriteAllLines(Dosya, new[] { "figur=" + Figur, "boy=" + Boy, "ses=" + Ses, "goster=" + (Goster ? 1 : 0), "soru=" + (Soru ? 1 : 0), "kose=" + Kose, "ekran=" + Ekran, "enkisa=" + EnKisa, "dil=" + Dil, "guncel=" + (Guncel ? 1 : 0), "kisayol=" + (Kisayol ? 1 : 0) }); return true; }
        catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }
    public static void Sil(bool kendi) { if (kendi) { KendiSesi.Sil(); Resimler.HepsiniSil(); } try { File.Delete(Dosya); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    public static bool KendiVar { get { return KendiSesi.Yol != null || Resimler.Listele().Count > 0; } }
    // Ad değişince: ayar yoksa eski adla kalmış ayar, ses ve resimler alınır. Kendi klasörüne, yandaki eski adlı klasöre ve eski açılış kısayolunun gösterdiği yere bakar.
    public static void Tasi() {
        try {
            var kisa = Kimlik.Eski.Select(Acilis.Hedef).FirstOrDefault(x => x != null); if (!File.Exists(Dosya)) {
                var ust = Path.GetDirectoryName(Path.GetFullPath(Klasor).TrimEnd('\\')); var yerler = new[] { Klasor }.Concat(kisa == null ? new string[0] : new[] { Path.GetDirectoryName(kisa) }).Concat(ust == null ? new string[0] : Kimlik.Eski.Select(x => Path.Combine(ust, x)));
                foreach (var k in yerler) { var ayar = new[] { "ayar.txt", "settings.txt", "Cayci-ayar.txt" }.Select(x => Path.Combine(k, x)).FirstOrDefault(File.Exists); if (ayar == null) continue;
                    foreach (var t in new[] { ".wav", ".mp3" }) foreach (var x in new[] { "ses", "Cayci-ses" }) if (File.Exists(Path.Combine(k, x + t)) && !File.Exists(Path.Combine(Klasor, Ad("ses", "sound") + t))) File.Copy(Path.Combine(k, x + t), Path.Combine(Klasor, Ad("ses", "sound") + t));
                    var r = Path.Combine(k, "resimler"); if (Directory.Exists(r)) { Directory.CreateDirectory(Path.Combine(Klasor, Ad("resimler", "pictures"))); foreach (var y in Directory.GetFiles(r)) { var h = Path.Combine(Klasor, Ad("resimler", "pictures"), Path.GetFileName(y)); if (!File.Exists(h)) File.Copy(y, h); } }
                    File.Copy(ayar, Dosya); break; }   // ayar en son: yarıda kalırsa bir dahaki açılışta yeniden denenir
            }
            if (kisa != null) { Acilis.Koy(true); foreach (var x in Kimlik.Eski) Acilis.Kaldir(x); }
        } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException || e is System.Runtime.InteropServices.COMException)) throw; }
    }
}

// Kısayollar. Başlat menüsü ve masaüstüne ilk açılışta bir kez konur, kullanıcı silerse geri gelmez. Bilgisayarla başlama yalnız ayardaki anahtarla açılır.
static class Acilis {
    public static string Klasor = Environment.GetFolderPath(Environment.SpecialFolder.Startup); public static string[] Yerler = { Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) };
    static string Yol(string ad, string k = null) { return Path.Combine(k ?? Klasor, ad + ".lnk"); }
    static string Exe { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }
    static bool Olagan(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is System.Runtime.InteropServices.COMException; }
    static dynamic Kisayol(string yol) { return ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(yol); }
    static string HedefYol(string yol) { return File.Exists(yol) ? (string)Kisayol(yol).TargetPath : null; } public static string Hedef(string ad) { return HedefYol(Yol(ad)); }
    static bool Bizim(string yol) { return string.Equals(HedefYol(yol), Exe, StringComparison.OrdinalIgnoreCase); }
    static void Yaz(string yol, string arg) { var k = Kisayol(yol); k.TargetPath = Exe; k.Arguments = arg; k.WorkingDirectory = Path.GetDirectoryName(Exe); k.Save(); }
    public static bool Acik { get { return File.Exists(Yol(Kimlik.Ad)); } }
    public static void Kaldir(string ad) { File.Delete(Yol(ad)); }
    public static void Koy(bool ac) { if (ac) Yaz(Yol(Kimlik.Ad), "--sessiz"); else Kaldir(Kimlik.Ad); }
    public static void Kur(Ayar a) {
        if (a.Kisayol || Yerler.Length > 1 && Exe.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)) return;   // zip'in içinden açılan geçici kopyaya kısayol konmaz
        foreach (var k in Yerler) try { var y = Yol(Kimlik.Ad, k); if (!File.Exists(y)) Yaz(y, ""); } catch (Exception e) { if (!Olagan(e)) throw; } a.Kisayol = true; a.Yaz();   // kısayolsuz da çalışır
    }
    // Program başka klasöre taşındıysa kısayollar onu izler. Başlat menüsündeki, eski yerinde hâlâ bir kopya duruyorsa ona kalır.
    public static void Tazele() {
        try { if (Acik && !Bizim(Yol(Kimlik.Ad))) Koy(true); foreach (var k in Yerler) { var y = Yol(Kimlik.Ad, k); var h = HedefYol(y); if (h != null && !File.Exists(h)) Yaz(y, ""); } } catch (Exception e) { if (!Olagan(e)) throw; }
    }
    // Yalnız bu kopyanın kısayolları kalkar.
    public static void Temizle() { foreach (var k in Yerler.Concat(new[] { Klasor })) try { var y = Yol(Kimlik.Ad, k); if (Bizim(y)) File.Delete(y); } catch (Exception e) { if (!Olagan(e)) throw; } }
}
