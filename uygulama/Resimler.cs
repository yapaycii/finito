// Kullanıcının eklediği resimler. Küçültülmüş kopya programın yanındaki "resimler" klasöründe durur; asıl dosyaya dokunulmaz.
// Dosya adı: r<zaman>.png, hareketli GIF'te r<zaman>_<kare sayısı>_<kare süresi>.png. Verilen adlar adlar.txt içinde.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Wic = System.Windows.Media.Imaging;

static class Resimler {
    public const int EnCok = 24; const int Boy = 300, En = 360, GifKare = 40; const long EnBuyuk = 40L << 20;
    static readonly Regex Desen = new Regex(@"^(r[0-9a-f]+)(?:_(\d{1,2})_(\d{1,4}))?\.png$");
    static string Klasor { get { return Path.Combine(Ayar.Klasor, Ayar.Ad("resimler", "pictures")); } } static string AdDosya { get { return Path.Combine(Klasor, Ayar.Ad("adlar.txt", "names.txt")); } }
    class Uygunsuz : Exception { public Uygunsuz(string tr, string en) : base(Soz.S(tr, en)) { } }
    static bool Dosyadan(Exception e) { return e is IOException || e is UnauthorizedAccessException; }

    public static List<Figur> Listele() {
        var L = new List<Figur>(); try {
            if (!Directory.Exists(Klasor)) return L; var A = Adlar();
            foreach (var y in Directory.GetFiles(Klasor, "r*.png").OrderBy(x => x, StringComparer.Ordinal)) {
                var m = Desen.Match(Path.GetFileName(y)); if (!m.Success) continue; var f = new Figur { Ad = m.Groups[1].Value, Dosya = y, KareSay = m.Groups[2].Success ? Math.Max(1, int.Parse(m.Groups[2].Value)) : 1, Ms = m.Groups[3].Success ? Math.Max(40, int.Parse(m.Groups[3].Value)) : 100 };
                var b = new byte[24]; using (var s = File.OpenRead(y)) if (s.Read(b, 0, 24) < 24 || b[1] != 'P') continue; float w = b[18] << 8 | b[19], h = b[22] << 8 | b[23]; if (w < f.KareSay || h < 1) continue;   // boy PNG başlığından
                f.Oran = (w - (f.KareSay - 1)) / f.KareSay / h; f.Tr = f.En = A.ContainsKey(f.Ad) ? A[f.Ad] : Soz.S("Resim", "Picture"); L.Add(f);
            }
        } catch (Exception e) { if (!Dosyadan(e)) throw; } return L;
    }
    static Dictionary<string, string> Adlar() { return File.Exists(AdDosya) ? File.ReadAllLines(AdDosya).Select(x => x.Split(new[] { '=' }, 2)).Where(p => p.Length == 2).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.Last()[1]) : new Dictionary<string, string>(); }
    public static string Duzelt(string ad) { ad = new string((ad ?? "").Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim(); return ad.Length > 24 ? ad.Substring(0, char.IsHighSurrogate(ad[23]) ? 23 : 24).Trim() : ad; }
    public static bool Adla(string id, string ad) { try { var A = Adlar(); A[id] = Duzelt(ad); File.WriteAllLines(AdDosya, A.Select(p => p.Key + "=" + p.Value)); return true; } catch (Exception e) { if (!Dosyadan(e)) throw; return false; } }
    public static bool Sil(Figur f) { f.Birak(); try { File.Delete(f.Dosya); var A = Adlar(); if (A.Remove(f.Ad)) File.WriteAllLines(AdDosya, A.Select(p => p.Key + "=" + p.Value)); return true; } catch (Exception e) { if (!Dosyadan(e)) throw; return false; } }
    public static void HepsiniSil() { try { if (!Directory.Exists(Klasor)) return; foreach (var y in Directory.GetFiles(Klasor)) if (Desen.IsMatch(Path.GetFileName(y)) || y == AdDosya) File.Delete(y); if (!Directory.EnumerateFileSystemEntries(Klasor).Any()) Directory.Delete(Klasor); } catch (Exception e) { if (!Dosyadan(e)) throw; } }

    // Eklenirse null döner ve id dolar; olmazsa kullanıcıya söylenecek cümle.
    public static string Ekle(string yol, out string id) {
        id = null; string ek = Path.GetExtension(yol).ToLowerInvariant(), gecici = null;
        try {
            if (Directory.Exists(yol) || !new[] { ".png", ".jpg", ".jpeg", ".gif", ".webp" }.Contains(ek)) throw new Uygunsuz("Yalnız PNG, JPG, GIF ya da WebP resmi olur.", "Only PNG, JPG, GIF or WebP pictures work.");
            if (Listele().Count >= EnCok) throw new Uygunsuz("En çok 24 resim durabilir. Önce birini sil.", "You can keep up to 24 pictures. Delete one first.");
            if (new FileInfo(yol).Length > EnBuyuk) throw new Uygunsuz("Bu dosya çok büyük. En çok 40 MB olabilir.", "This file is too big. The limit is 40 MB.");
            int kare = 1, ms = 0; using (var m = new MemoryStream(File.ReadAllBytes(yol))) using (var b = Kare(m, ref kare, ref ms) ?? Tek(m)) {
                Directory.CreateDirectory(Klasor); var A = Listele(); long z = DateTime.UtcNow.Ticks; while (A.Any(x => x.Ad == "r" + z.ToString("x"))) z++; id = "r" + z.ToString("x"); gecici = Path.Combine(Klasor, id + ".yeni"); b.Save(gecici, ImageFormat.Png); File.Move(gecici, Path.Combine(Klasor, id + (kare > 1 ? "_" + kare + "_" + ms : "") + ".png"));
            }
            var ad = Duzelt(Path.GetFileNameWithoutExtension(yol)); Adla(id, ad == "" ? Soz.S("Resim", "Picture") : ad); return null;
        } catch (Uygunsuz e) { return e.Message; }
        catch (IOException) { return Soz.S("Dosya okunamadı ya da kopyalanamadı.", "The file could not be read or copied."); }
        catch (UnauthorizedAccessException) { return Soz.S("Dosyaya ya da programın klasörüne izin yok.", "No permission for the file or the app's folder."); }
        catch (OutOfMemoryException) { return Bozuk(ek); }   // GDI+ bozuk resimde de bunu verir
        catch (Exception e) { if (!(e is NotSupportedException || e is FormatException || e is ArgumentException || e is InvalidOperationException || e is OverflowException || e is ExternalException)) throw; return Bozuk(ek); }
        finally { if (gecici != null) try { File.Delete(gecici); } catch (Exception e) { if (!Dosyadan(e)) throw; } }
    }
    static string Bozuk(string ek) { return ek == ".webp" ? Soz.S("Bu WebP açılamadı. Resmi PNG olarak kaydedip yeniden dene.", "This WebP could not be opened. Save it as PNG and try again.") : Soz.S("Bu resim açılamadı. Bozuk olabilir; başka bir dosya dene.", "This picture could not be opened. It may be damaged; try another file."); }
    static void BoyBak(long w, long h) { if (w * h > 80000000 || w > 20000 || h > 20000) throw new Uygunsuz("Bu resmin ölçüsü çok büyük. Küçültüp yeniden dene.", "This picture's dimensions are too large. Shrink it and try again."); }

    // Durağan resim: Windows'un kendi açıcısıyla (WebP de oradan). Önce kabaca küçültülür ki dev resim belleği doldurmasın.
    static Bitmap Tek(MemoryStream m) {
        m.Position = 0; var c = Wic.BitmapDecoder.Create(m, Wic.BitmapCreateOptions.PreservePixelFormat | Wic.BitmapCreateOptions.IgnoreColorProfile, Wic.BitmapCacheOption.None).Frames[0]; int w = c.PixelWidth, h = c.PixelHeight; BoyBak(w, h);
        int yon = 1; try { var q = c.Metadata as Wic.BitmapMetadata; var v = q == null ? null : q.GetQuery("/app1/ifd/{ushort=274}"); if (v is ushort) yon = (ushort)v; } catch (NotSupportedException) { } catch (ArgumentException) { } catch (InvalidOperationException) { } catch (IOException) { }   // telefonda yan çekilmiş fotoğraf
        double o = Math.Min(1, 4.0 * Boy / Math.Max(w, h)); Wic.BitmapSource s = c; if (o < 1) s = new Wic.TransformedBitmap(s, new System.Windows.Media.ScaleTransform(o, o)); s = new Wic.FormatConvertedBitmap(s, System.Windows.Media.PixelFormats.Bgra32, null, 0);
        using (var b = new Bitmap(s.PixelWidth, s.PixelHeight, PixelFormat.Format32bppArgb)) {
            var k = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, b.PixelFormat); try { s.CopyPixels(System.Windows.Int32Rect.Empty, k.Scan0, k.Stride * k.Height, k.Stride); } finally { b.UnlockBits(k); }
            var d = new[] { RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipX, RotateFlipType.Rotate180FlipNone, RotateFlipType.RotateNoneFlipY, RotateFlipType.Rotate90FlipX, RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate270FlipX, RotateFlipType.Rotate270FlipNone }; if (yon > 1 && yon <= 8) b.RotateFlip(d[yon - 1]);
            return Serit(new List<Bitmap> { b }, Boy, En);
        }
    }
    // Hareketli GIF: en çok 40 kare, daha küçük boyda. Hareketli değilse null.
    static Bitmap Kare(MemoryStream m, ref int kare, ref int ms) {
        var ilk = new byte[4]; m.Position = 0; if (m.Read(ilk, 0, 4) < 4 || ilk[0] != 'G' || ilk[1] != 'I' || ilk[2] != 'F') return null; m.Position = 0;
        var K = new List<Bitmap>(); try {
            using (var g = Image.FromStream(m)) {
                BoyBak(g.Width, g.Height); int n = g.GetFrameCount(FrameDimension.Time); if (n < 2) return null; int adim = (n + GifKare - 1) / GifKare; double o = Math.Min(1, Boy / (double)Math.Max(g.Width, g.Height));
                int bek = 0; try { var p = g.GetPropertyItem(0x5100).Value; for (int i = 0; i < n && i * 4 + 3 < p.Length; i++) { int v = BitConverter.ToInt32(p, i * 4); bek += v < 2 ? 100 : v * 10; } } catch (ArgumentException) { } ms = Math.Max(40, Math.Min(2000, (bek == 0 ? 100 : bek / n) * adim));
                for (int i = 0; i < n; i += adim) { g.SelectActiveFrame(FrameDimension.Time, i); var b = new Bitmap(Math.Max(1, (int)(g.Width * o)), Math.Max(1, (int)(g.Height * o)), PixelFormat.Format32bppArgb); K.Add(b); using (var c = Graphics.FromImage(b)) { c.InterpolationMode = InterpolationMode.HighQualityBicubic; c.PixelOffsetMode = PixelOffsetMode.HighQuality; c.DrawImage(g, new Rectangle(0, 0, b.Width, b.Height)); } }
            }
            kare = K.Count; return Serit(K, 150, 180);
        } finally { foreach (var b in K) b.Dispose(); }
    }
    // Saydam kenarları kırpar (şekil masaya otursun), küçültür, kareleri yan yana dizer.
    static Bitmap Serit(List<Bitmap> K, int boy, int en) {
        var s = Rectangle.Empty; foreach (var b in K) { var r = Sinir(b); if (!r.IsEmpty) s = s.IsEmpty ? r : Rectangle.Union(s, r); }
        if (s.IsEmpty) throw new Uygunsuz("Bu resim tamamen saydam, görünecek bir şey yok.", "This picture is fully transparent, so there is nothing to show."); double oran = (double)s.Width / s.Height; if (oran > 6 || oran < 1 / 6.0) throw new Uygunsuz("Bu resim çok ince uzun, köşede görünmez.", "This picture is too long and thin to show in the corner.");
        double o = Math.Min(1, Math.Min((double)boy / s.Height, (double)en / s.Width)); int w = Math.Max(1, (int)Math.Round(s.Width * o)), h = Math.Max(1, (int)Math.Round(s.Height * o)); var c = new Bitmap((w + 1) * K.Count - 1, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(c)) using (var a = new ImageAttributes()) { a.SetWrapMode(WrapMode.TileFlipXY); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; for (int i = 0; i < K.Count; i++) g.DrawImage(K[i], new Rectangle(i * (w + 1), 0, w, h), s.X, s.Y, s.Width, s.Height, GraphicsUnit.Pixel, a); }
        return c;
    }
    static Rectangle Sinir(Bitmap b) {
        var k = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); int x1 = b.Width, y1 = b.Height, x2 = -1, y2 = -1; var p = new int[b.Width];
        try { for (int y = 0; y < b.Height; y++) { Marshal.Copy(k.Scan0 + y * k.Stride, p, 0, p.Length); for (int x = 0; x < p.Length; x++) if ((uint)p[x] >> 24 > 12) { if (x < x1) x1 = x; if (x > x2) x2 = x; if (y < y1) y1 = y; y2 = y; } } } finally { b.UnlockBits(k); }
        return x2 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x1, y1, x2 + 1, y2 + 1);
    }
}
