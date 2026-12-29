using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;


static class Program {
    public static string Arg(string[] a, string ad) { return a.Where(x => x.StartsWith("--" + ad + "=")).Select(x => x.Substring(ad.Length + 3)).FirstOrDefault(); }
    [STAThread] static int Main(string[] a) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        if (Arg(a, "dil") != null) Soz.Tr = Arg(a, "dil") == "tr"; if (Arg(a, "ayar") != null) { Ayar.Klasor = Acilis.Klasor = Arg(a, "ayar"); Acilis.Yerler = new[] { Directory.CreateDirectory(Path.Combine(Ayar.Klasor, "kisayol")).FullName }; }   // deneme: gerçek kısayollara dokunmaz
        if (a.Contains("--test")) return Test.Kos(); if (Arg(a, "kare") != null) { Test.Kareler(Arg(a, "kare")); return 0; }
        if (Arg(a, "ekran") != null) { Test.Ekranlar(Arg(a, "ekran"), a); return 0; }
        if (Arg(a, "bekle") != null) Guncelleme.Bekle(int.Parse(Arg(a, "bekle"))); string ad = "YapayciKose" + (Arg(a, "ad") ?? ""); bool ilk;
        using (var kilit = new Mutex(true, ad, out ilk)) using (var ac = new EventWaitHandle(false, EventResetMode.AutoReset, ad + "Ac")) {
            if (!ilk) { ac.Set(); return 0; }   // zaten açık: yeni kopya yerine penceresi açılır
            Ayar.Tasi(); using (var u = new Uygulama(a, ac)) Application.Run(u); GC.KeepAlive(kilit);
        }
        return 0;
    }
}

class Uygulama : ApplicationContext {
    public readonly Ayar A = Ayar.Oku(); public readonly Sahne Sahne = new Sahne(); readonly Izleyici iz = new Izleyici(); readonly Akis akis = new Akis(); readonly Pencere pencere = new Pencere(); readonly NotifyIcon simge;
    readonly System.Windows.Forms.Timer bakis = new System.Windows.Forms.Timer { Interval = 1000 }, cizim = new System.Windows.Forms.Timer { Interval = 100 };
    readonly Stopwatch saat = Stopwatch.StartNew(); readonly List<string> klasorler; readonly SoundPlayer vur = new SoundPlayer(Assembly.GetExecutingAssembly().GetManifestResourceStream("vur.wav")); readonly RegisteredWaitHandle dinle; readonly Control ui = new Control();
    double sonBakis, sonCizim, gorunme = 1; bool tamEkran; float olcek = 1; Size boyut; Point yer; Bitmap tuval; AyarPencere ap; string sonResim; Screen ekran = Screen.PrimaryScreen; public List<Oturum> Son = new List<Oturum>();

    public Uygulama(string[] a, EventWaitHandle ac) {
        DilKoy(); vur.Load(); ui.CreateControl(); var h = ui.Handle; klasorler = Program.Arg(a, "oturumlar") != null ? new List<string> { Program.Arg(a, "oturumlar") } : Oturumlar.Klasorler().ToList(); iz.EnKisa = A.EnKisa; Acilis.Tazele(); Acilis.Kur(A);
        var m = new ContextMenuStrip { Renderer = new ToolStripProfessionalRenderer(new MenuRenk()) { RoundedEdges = false }, Font = new Font("Segoe UI", 10), ForeColor = MenuRenk.Yazi }; m.Items.Add("", null, (o, e) => AyarAc()); m.Items.Add("", null, (o, e) => Dene()); m.Items.Add(new ToolStripSeparator()); m.Items.Add("", null, (o, e) => ExitThread()); m.Opening += (o, e) => { m.Items[0].Text = Soz.S("Ayarlar", "Settings"); m.Items[1].Text = Soz.S("Dene", "Try it"); m.Items[3].Text = Soz.S("Çık", "Quit"); if (m.Items[0].Image == null) { m.Items[0].Image = MenuRenk.Ikon(Ikonlar.Ayarlar); m.Items[1].Image = MenuRenk.Ikon(Ikonlar.Bildirim); m.Items[3].Image = MenuRenk.Ikon(Ikonlar.Cik); foreach (ToolStripItem x in m.Items) if (x is ToolStripMenuItem) x.Padding = new Padding(0, 5, 0, 5); } };
        simge = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location), Text = Kimlik.Ad, ContextMenuStrip = m, Visible = true }; simge.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) AyarAc(); };
        dinle = ThreadPool.RegisterWaitForSingleObject(ac, (o, z) => ui.BeginInvoke((Action)AyarAc), null, -1, false);
        bakis.Tick += (o, e) => Bak(); cizim.Tick += (o, e) => Ciz(); bakis.Start(); Bak();
        if (!a.Contains("--sessiz")) AyarAc();   // elle açılınca pencere gelir; bilgisayarla açılınca gelmez
    }
    double An { get { return saat.Elapsed.TotalSeconds; } }
    public void Dene() { YerBul(); akis.Buyur(An, 260); Baslat(); }
    void Baslat() { sonCizim = An; sonResim = null; cizim.Interval = 20; cizim.Start(); Ciz(); }
    // Kapanınca toplama: pencerenin resimleri bellekte beklemesin.
    void AyarAc() { if (ap == null) PencereKur(); ap.Goster(); }
    void PencereKur() { var y = ap = new AyarPencere(this); y.Closed += (o, e) => { if (ap != y) return; ap = null; Sahne.Hafifle(A.Figur); var g = new System.Windows.Forms.Timer { Interval = 1500 }; g.Tick += (x, z) => { g.Dispose(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }; g.Start(); }; }
    public void DilKoy() { Soz.Tr = A.Dil == "tr"; }
    public void DilSec(string d) { A.Dil = d; DilKoy(); Uygula(); Sahne.Tazele(); if (ap != null) { var eski = ap; PencereKur(); ap.Devral(eski); eski.Close(); } }
    public void Uygula() { iz.EnKisa = A.EnKisa; YerBul(); sonResim = null; if (!A.Yaz()) simge.ShowBalloonTip(5000, Kimlik.Ad, Soz.S("Ayar kaydedilemedi. Programı yazılabilir bir klasöre koy.", "Settings could not be saved. Move the app to a writable folder."), ToolTipIcon.Warning); }

    void Bak() {
        if (A.Guncel && Yeni == null && DateTime.UtcNow >= bakilacak) GuncelBak(); double an = An; KendiSesi.Birak(false); Son = Oturumlar.Oku(klasorler); iz.Bak(Son, an - sonBakis); sonBakis = an;
        if (ap != null) ap.Durum();
        simge.Text = Kimlik.Ad + (Soru ? Soz.S(": Claude cevabını bekliyor", ": Claude is waiting for you") : iz.Calisan > 0 ? ": " + string.Format(Soz.S("{0} iş, {1}", "{0} jobs, {1}"), iz.Calisan, Soz.Sure(iz.Sure)) : "");
        bool once = tamEkran; if (!akis.Mesgul) YerBul(); tamEkran = Pencere.TamEkran(ekran);
        if (tamEkran) { if (!once) pencere.Gizle(); return; }   // bitenler birikir, tam ekrandan çıkınca söylenir
        if (!akis.Mesgul && iz.Bitenler.Count > 0) { akis.Buyur(an, iz.Bitenler.Max()); iz.Bitenler.Clear(); Baslat(); }
        if (!cizim.Enabled && (Soru || BardakSure() > 0 && A.Goster)) Baslat();
    }
    // Günde bir, yalnız son sürümün numarası sorulur. Depo yoksa, sınır dolduysa ya da internet yoksa ses çıkarmaz.
    public Guncelleme.Yeni Yeni; DateTime bakilacak = DateTime.UtcNow.AddSeconds(5);
    async void GuncelBak() {
        bakilacak = DateTime.UtcNow.AddDays(1); try { var y = await System.Threading.Tasks.Task.Run(() => Guncelleme.Bak()); if (A.Guncel) Yeni = y; } catch (Exception e) { if (!Guncelleme.Olagan(e)) throw; if (!Guncelleme.Yok(e)) bakilacak = DateTime.UtcNow.AddHours(1); }
        if (ap != null) ap.GuncelCiz();
    }
    public void GuncelAyar(bool ac) { A.Guncel = ac; Yeni = null; bakilacak = DateTime.UtcNow; Uygula(); }
    bool Soru { get { return A.Soru && iz.Soru; } }
    // İlk üç saniyede bir şey görünmez; kısa cevaplarda ekran kıpırdamasın.
    double BardakSure() { return iz.Sure >= 3 ? iz.Sure : 0; }
    void YerBul() {
        ekran = A.Ekran == "fare" ? Screen.FromPoint(Cursor.Position) : Screen.PrimaryScreen; olcek = Pencere.Olcek(ekran) * A.Boy / 100f; var c = ekran.WorkingArea; int p = (int)(4 * olcek); var b = new Size((int)Math.Ceiling(Sahne.En * olcek), (int)Math.Ceiling(Sahne.Boy * olcek));
        if (b != boyut) { boyut = b; TuvalAt(); }
        yer = new Point(A.Kose.StartsWith("sol") ? c.Left + p : c.Right - b.Width - p, A.Kose.EndsWith("alt") ? c.Bottom - b.Height - p : c.Top + p);
    }
    void TuvalAt() { if (tuval != null) tuval.Dispose(); tuval = null; sonResim = null; }
    void Ciz() {
        double an = An, dt = Math.Min(.25, an - sonCizim); sonCizim = an; if (tamEkran) { cizim.Stop(); return; }
        // Tıklama zaten alta geçer; fare üstüne gelince altındakini göstermek için soluklaşır.
        double hedef = new Rectangle(yer, boyut).Contains(Cursor.Position) ? .12 : 1; gorunme += (hedef - gorunme) * Math.Min(1, dt * 12); if (Math.Abs(hedef - gorunme) < .02) gorunme = hedef;
        double bosta = Pencere.Bosta(); var r = akis.Adim(an, dt, BardakSure(), A.Goster, Soru, bosta > 15);
        if (akis.Vurdu) { akis.Vurdu = false; Cal(); }
        if (!akis.Gorunur) { cizim.Stop(); pencere.Gizle(); TuvalAt(); return; }
        if (bosta > 60 || !Pencere.Hareket) r.Buhar = false;   // başında kimse yokken buhar tütmez
        float alfa = akis.Saydam * (float)gorunme; var sekil = Sahne.Bul(A.Figur); bool hareketli = r.Buhar && sekil.KareSay > 1; string ad = r.Duruyor ? A.Figur + (int)r.Sure / 2 + r.Soru + r.Dolu + alfa + yer : null;
        cizim.Interval = akis.Mesgul || r.Aci != 0 ? 20 : hareketli ? Math.Max(40, sekil.Ms) : 100; if (ad != null && ad == sonResim) return; sonResim = ad;
        if (tuval == null) tuval = new Bitmap(boyut.Width, boyut.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(tuval)) { g.Clear(Color.Transparent); g.ScaleTransform(olcek, olcek); Sahne.Ciz(g, r, sekil); } pencere.Koy(tuval, yer, alfa);
    }
    public void Cal() { if (A.Ses != "sessiz" && !(A.Ses == "kendi" && KendiSesi.Cal())) vur.Play(); }   // kendi sesi çalınamazsa vurma sesi
    public void Kaldir(bool kendi) { Acilis.Temizle(); Ayar.Sil(kendi); ExitThread(); }
    protected override void ExitThreadCore() { bakis.Stop(); cizim.Stop(); KendiSesi.Birak(true); dinle.Unregister(null); simge.Visible = false; simge.Dispose(); pencere.Dispose(); Sahne.Dispose(); base.ExitThreadCore(); }
}

// Saatin yanındaki simgenin menüsü: ortak renkler ve çizgi ikonlar (Tema.xaml ile aynı değerler).
class MenuRenk : ProfessionalColorTable {
    public static readonly Color Yazi = Color.FromArgb(0x1C, 0x1B, 0x18), Ustte = Color.FromArgb(0xEB, 0xE9, 0xE1), Cizgi = Color.FromArgb(0xE6, 0xE3, 0xD9);
    public override Color ToolStripDropDownBackground { get { return Color.White; } } public override Color ImageMarginGradientBegin { get { return Color.White; } } public override Color ImageMarginGradientMiddle { get { return Color.White; } } public override Color ImageMarginGradientEnd { get { return Color.White; } }
    public override Color MenuItemSelected { get { return Ustte; } } public override Color MenuItemBorder { get { return Ustte; } } public override Color MenuBorder { get { return Cizgi; } } public override Color SeparatorDark { get { return Cizgi; } } public override Color SeparatorLight { get { return Color.White; } }
    public static Bitmap Ikon(string cizim) {
        var kalem = new System.Windows.Media.Pen(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(Yazi.R, Yazi.G, Yazi.B)), 1.6) { StartLineCap = System.Windows.Media.PenLineCap.Round, EndLineCap = System.Windows.Media.PenLineCap.Round, LineJoin = System.Windows.Media.PenLineJoin.Round };
        var v = new System.Windows.Media.DrawingVisual(); using (var c = v.RenderOpen()) { c.PushTransform(new System.Windows.Media.ScaleTransform(32 / 24.0, 32 / 24.0)); c.DrawGeometry(null, kalem, System.Windows.Media.Geometry.Parse(cizim)); }
        var r = new System.Windows.Media.Imaging.RenderTargetBitmap(32, 32, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); r.Render(v); var k = new System.Windows.Media.Imaging.PngBitmapEncoder(); k.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(r)); using (var m = new MemoryStream()) { k.Save(m); using (var b = new Bitmap(m)) return new Bitmap(b); }
    }
}
