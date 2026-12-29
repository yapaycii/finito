// Köşedekinin çizimi. Bardaklar üç katmandır, çayın rengi koyulaşır. Öbür şekiller ve kullanıcının resimleri tek resimdir; soluktan canlıya, alttan yukarı dolar.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;

class Figur {
    public string Ad, Tr, En, Dosya; public float Oran, Bx, By; public int KareSay = 1, Ms;
    public Bitmap Alt, Sivi, Ust;   // bardak katmanları
    public Bitmap Serit;            // tek resim; hareketliyse kareler yan yana, aralarında birer saydam piksel
    public bool Bardak { get { return Alt != null; } } public bool Kendi { get { return Dosya != null; } } public string Isim { get { return Soz.S(Tr, En); } }
    // Kullanıcının resmi ancak gerekince belleğe alınır. Dosya silinmiş ya da bozulmuşsa false.
    public bool Yukle() { if (Serit != null || Bardak) return true; try { using (var m = new MemoryStream(File.ReadAllBytes(Dosya))) using (var b = new Bitmap(m)) Serit = new Bitmap(b); return true; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is OutOfMemoryException)) throw; return false; } }
    public void Birak() { if (Kendi && Serit != null) { Serit.Dispose(); Serit = null; } }
}

class Sahne : IDisposable {
    // Küçük boyda, yüzde 100 ölçekte piksel: pencere ve içindeki şekil.
    public const int En = 56, Boy = 66; const float SekilBoy = 38, SekilEn = 46; public const float Dip = 63;
    static readonly Color Murekkep = Color.FromArgb(33, 19, 5), Kagit = Color.FromArgb(255, 242, 220), Isaret = Color.FromArgb(200, 55, 28), Damla = Color.FromArgb(255, 176, 32);
    static readonly ColorMatrix Soluk = new ColorMatrix(new[] { new[] { .45f, .2f, .2f, 0, 0 }, new[] { .4f, .65f, .4f, 0, 0 }, new[] { .15f, .15f, .4f, 0, 0 }, new[] { 0, 0, 0, .42f, 0 }, new float[5] });
    public readonly List<Figur> Hazir = new List<Figur>(); public List<Figur> Kendi = new List<Figur>();

    public Sahne() {
        using (var zip = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("cizim.zip"))) using (var r = new StreamReader(zip.GetEntry("liste.txt").Open())) for (string s; (s = r.ReadLine()) != null;) {
            var p = s.Split('|'); Func<int, float> f = i => float.Parse(p[i], CultureInfo.InvariantCulture); var b = new Figur { Ad = p[0], Tr = p[1], En = p[2], Oran = f(3) / f(4) }; Hazir.Add(b);
            if (p.Length > 5) { b.Bx = f(5); b.By = f(6); b.Alt = Ac(zip, p[0] + "-alt"); b.Sivi = Ac(zip, p[0] + "-sivi"); b.Ust = Ac(zip, p[0] + "-ust"); } else b.Serit = Ac(zip, p[0]);
        }
        Tazele();
    }
    static Bitmap Ac(ZipArchive z, string ad) { using (var s = z.GetEntry(ad + ".png").Open()) using (var m = new MemoryStream()) { s.CopyTo(m); using (var b = new Bitmap(m)) return new Bitmap(b); } }
    public void Tazele() { foreach (var f in Kendi) f.Birak(); Kendi = Resimler.Listele(); }
    public void Dispose() { foreach (var f in Kendi) f.Birak(); foreach (var b in Hazir) foreach (var i in new[] { b.Alt, b.Sivi, b.Ust, b.Serit }) if (i != null) i.Dispose(); }
    public Figur Bul(string ad) { var f = Hazir.Concat(Kendi).FirstOrDefault(b => b.Ad == ad); return f != null && f.Yukle() ? f : Hazir[0]; }
    public void Hafifle(string secili) { foreach (var f in Kendi) if (f.Ad != secili) f.Birak(); }

    // Dakikaya göre dem: ilk su, açık, tavşan kanı, demli, zift.
    static readonly double[] Dk = { 0, 1, 4, 12, 40 };
    static readonly Color[] Dem = { Color.FromArgb(240, 208, 140), Color.FromArgb(224, 148, 62), Color.FromArgb(170, 58, 20), Color.FromArgb(112, 33, 14), Color.FromArgb(48, 17, 9) };
    public static Color Cay(double sn) {
        double d = sn / 60; int i = 1; while (i < Dk.Length - 1 && d > Dk[i]) i++; double f = Math.Max(0, Math.Min(1, (d - Dk[i - 1]) / (Dk[i] - Dk[i - 1])));
        Func<int, int, int> a = (x, y) => (int)Math.Round(x + (y - x) * f); return Color.FromArgb(a(Dem[i - 1].R, Dem[i].R), a(Dem[i - 1].G, Dem[i].G), a(Dem[i - 1].B, Dem[i].B));
    }
    // İşin ne kadar süreceği bilinmez: hızlı başlar, yavaşlar, tam dolmayı bitişe bırakır. 1 dakikada üçte bir, 5 dakikada onda dokuz.
    public static double Doluluk(double sn) { return 1 - Math.Exp(-Math.Max(0, sn) / 130); }

    // Çizim sol üstten (0,0) başlar; yeri ve boyu çağıranın dönüşümü belirler.
    public void Ciz(Graphics g, Resim z, Figur b) {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        float h = Math.Min(SekilBoy, SekilEn / b.Oran), w = h * b.Oran, x0 = En / 2f; var cay = Cay(z.Sure);
        if (z.Vurus >= 0 && z.Vurus < 1) {   // masaya inince iki yana çıkan çizgiler ve sıçrayan damlalar
            float f = z.Vurus, e = 1 - (1 - f) * (1 - f); int al = (int)(255 * (1 - f)); using (var a = new Pen(Color.FromArgb(al, Kagit), 3.4f)) using (var c = new Pen(Color.FromArgb(al, Murekkep), 1.7f)) using (var d = new SolidBrush(Color.FromArgb((int)(255 * (1 - f * f)), b.Bardak ? cay : Damla))) {
                foreach (var k in new[] { a, c }) { k.StartCap = k.EndCap = LineCap.Round; foreach (var y in new[] { -1, 1 }) foreach (var i in new[] { 0, 1 }) { float s = 18 + 4 * e, q = i * 5; g.DrawLine(k, x0 + y * s, Dip - 6 - q, x0 + y * (s + 4), Dip - 8 - q * 1.7f); } }
                foreach (var y in new[] { -1f, -.4f, .5f, 1 }) g.FillEllipse(d, x0 + y * (4 + 11 * f) - 1.3f, Dip - h + 3 - 26 * f * (1.4f - Math.Abs(y) * .5f) + 34 * f * f, 2.6f, 2.6f);
            }
        }
        var once = g.Transform; g.TranslateTransform(x0 + z.Kay, Dip - 14 * z.Kalk); g.RotateTransform(z.Aci); var yer = new RectangleF(-w / 2, -h, w, h);
        if (b.Bardak) {
            if (z.Buhar) for (int i = 0; i < 2; i++) {   // açık zeminde de görünsün diye altında ince gri var
                double a = z.An * .45 + i * .5, f = a - Math.Floor(a); float al = (float)Math.Sin(f * Math.PI), y = -h * (1 - b.By) - 1 - 9 * (float)f, x = (b.Bx - .5f) * w - 2.5f + i * 5, s = (float)Math.Sin(z.An * 1.7 + i * 2) * 1.8f;
                using (var p = new GraphicsPath()) { p.AddBezier(x, y, x + 2.5f + s, y - 3, x - 3 + s, y - 6, x + s, y - 9); foreach (var c in new[] { new Pen(Color.FromArgb((int)(70 * al), 60, 50, 40), 2.8f), new Pen(Color.FromArgb((int)(235 * al), 255, 255, 255), 1.6f) }) using (c) { c.StartCap = c.EndCap = LineCap.Round; g.DrawPath(c, p); } }
            }
            g.DrawImage(b.Alt, yer); Koy(g, b.Sivi, yer, new RectangleF(0, 0, b.Sivi.Width, b.Sivi.Height), new ColorMatrix(new[] { new[] { cay.R / 255f, 0, 0, 0, 0 }, new[] { 0, cay.G / 255f, 0, 0, 0 }, new[] { 0, 0, cay.B / 255f, 0, 0 }, new[] { 0, 0, 0, 1f, 0 }, new float[5] })); g.DrawImage(b.Ust, yer);
        } else {
            float kw = (b.Serit.Width - (b.KareSay - 1f)) / b.KareSay; int n = b.KareSay > 1 ? (int)(z.An * 1000 / b.Ms) % b.KareSay : 0; var kaynak = new RectangleF(n * (kw + 1), 0, kw, b.Serit.Height);
            float dolu = (float)Math.Max(Doluluk(z.Sure), z.Dolu), cizgi = -h * dolu, dalga = z.Buhar && dolu < .99f ? .9f : 0;
            if (dolu < 1) { var k = g.Save(); g.SetClip(new RectangleF(-w, -h - 1, 2 * w, h + cizgi + 1 + dalga), CombineMode.Intersect); Koy(g, b.Serit, yer, kaynak, Soluk); g.Restore(k); }
            using (var p = new GraphicsPath()) {   // üst kenarı usulca dalgalanır
                var N = new List<PointF>(); for (int i = 0; i <= 12; i++) { float x = -w / 2 - 1 + (w + 2) * i / 12; N.Add(new PointF(x, (dolu >= 1 ? -h - 1 : cizgi) + dalga * (float)Math.Sin(i * .9 + z.An * 3))); } N.Add(new PointF(w / 2 + 1, 1)); N.Add(new PointF(-w / 2 - 1, 1)); p.AddPolygon(N.ToArray());
                var k = g.Save(); g.SetClip(p, CombineMode.Intersect); Koy(g, b.Serit, yer, kaynak, null); g.Restore(k);
            }
        }
        g.Transform = once;
        if (z.Soru) using (var i = new SolidBrush(Isaret)) using (var k = new Pen(Kagit, 1.5f)) using (var f = new Font("Arial Black", 10.5f, FontStyle.Regular, GraphicsUnit.Pixel)) using (var y = new SolidBrush(Color.White)) using (var o = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
            var d = new RectangleF(En - 17, Dip - SekilBoy - 9, 15, 15); g.FillEllipse(i, d); g.DrawEllipse(k, d); d.Offset(0, .3f); g.DrawString("?", f, y, d, o);
        }
    }
    static void Koy(Graphics g, Bitmap b, RectangleF yer, RectangleF kaynak, ColorMatrix m) { using (var o = new ImageAttributes()) { if (m != null) o.SetColorMatrix(m); g.DrawImage(b, new[] { yer.Location, new PointF(yer.Right, yer.Y), new PointF(yer.X, yer.Bottom) }, kaynak, GraphicsUnit.Pixel, o); } }
}
