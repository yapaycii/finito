// Kullanıcının seçtiği vurma sesi. Windows'un kendi çalıcısıyla (MCI) çalınır; dosyanın kopyası programın yanında durur, aslı silinse de çalar.
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

static class KendiSesi {
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int mciSendString(string k, StringBuilder y, int n, IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetShortPathName(string u, StringBuilder k, int n);
    public const int EnUzun = 10, EnBuyukMB = 20; static readonly string[] Turler = { ".wav", ".mp3" }; static bool acik;
    public static string Yol { get { return Turler.Select(t => Path.Combine(Ayar.Klasor, Ayar.Ad("ses", "sound") + t)).FirstOrDefault(File.Exists); } }
    static string Sor(string k) { var y = new StringBuilder(64); return mciSendString(k, y, 64, IntPtr.Zero) == 0 ? y.ToString() : null; }
    static bool Ac(string yol, string ad) {
        var k = new StringBuilder(400); if (yol.Length > 120 && GetShortPathName(yol, k, 400) > 0) yol = k.ToString();   // MCI uzun yolu açamıyor
        return Sor("open \"" + yol + "\" type " + (yol.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? "waveaudio" : "mpegvideo") + " alias " + ad) != null;
    }
    // Uygunsa kopyalar ve null döner; değilse kullanıcıya söylenecek cümleyi döner, eski ses yerinde kalır.
    public static string Sec(string kaynak) {
        string t = Path.GetExtension(kaynak).ToLowerInvariant(); if (!Turler.Contains(t)) return Soz.S("Yalnız WAV ya da MP3 dosyası olur.", "Only WAV or MP3 files work.");
        string gecici = Path.Combine(Ayar.Klasor, "ses-yeni" + t);
        try {
            if (new FileInfo(kaynak).Length > EnBuyukMB * 1048576L) return Soz.S("Bu dosya çok büyük. En çok 20 MB olabilir.", "This file is too big. The limit is 20 MB.");
            File.Copy(kaynak, gecici, true); File.SetAttributes(gecici, FileAttributes.Normal); int ms = 0; bool ok = Ac(gecici, "kosedene") && Sor("set kosedene time format milliseconds") != null && int.TryParse(Sor("status kosedene length"), out ms); Sor("close kosedene");
            if (!ok || ms <= 0) return Soz.S("Bu dosya çalınamıyor. Bozuk olabilir; başka bir WAV ya da MP3 dene.", "This file can't be played. It may be damaged; try another WAV or MP3.");
            // MCI bazı mp3'lerin süresini beşte bir kadar uzun sanıyor; sınırdaki dosya boşuna geri çevrilmesin.
            if (ms > EnUzun * (t == ".mp3" ? 1250 : 1000)) return string.Format(Soz.S("Bu ses çok uzun. En çok {0} saniye olabilir; kısaltıp yeniden seç.", "This sound is too long. The limit is {0} seconds; trim it and choose again."), EnUzun);
            Sil(); File.Move(gecici, Path.Combine(Ayar.Klasor, Ayar.Ad("ses", "sound") + t)); return null;
        } catch (IOException) { return Soz.S("Dosya okunamadı ya da kopyalanamadı.", "The file could not be read or copied."); } catch (UnauthorizedAccessException) { return Soz.S("Dosyaya ya da programın klasörüne izin yok.", "No permission for the file or the app's folder."); }
        finally { try { File.Delete(gecici); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
    public static bool Cal() { Birak(true); var y = Yol; if (y == null || !(acik = Ac(y, "kose"))) return false; if (Sor("play kose") != null) return true; Birak(true); return false; }
    public static void Birak(bool hemen) { if (acik && (hemen || Sor("status kose mode") != "playing")) { Sor("close kose"); acik = false; } }   // çalma bitince bellek ve dosya bırakılır
    public static void Sil() { Birak(true); foreach (var t in Turler) try { File.Delete(Path.Combine(Ayar.Klasor, Ayar.Ad("ses", "sound") + t)); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}
