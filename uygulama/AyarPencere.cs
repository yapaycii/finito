// Programın penceresi: şekil seçme ve ayarlar. Görünüşü ayar.xaml'da. Her seçim hemen geçerli olur; kaydet düğmesi yok.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Gdi = System.Drawing;

class AyarPencere {
    readonly Uygulama u; readonly Window w; readonly Ayar a; readonly Dictionary<string, RadioButton> kartlar = new Dictionary<string, RadioButton>(); bool doluyor = true, silSor;
    readonly DispatcherTimer canli = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) }; readonly Stopwatch saat = Stopwatch.StartNew(); Akis akis = new Akis(); double son, evreBas; int evre; bool sabit; Gdi.Bitmap tuval; WriteableBitmap ekran;
    public event EventHandler Closed { add { w.Closed += value; } remove { w.Closed -= value; } }
    T Bul<T>(string ad) where T : class { return (T)w.FindName(ad); }
    static string Xaml(string ad) { using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(ad))) return r.ReadToEnd(); }
    static FrameworkElement Ikon(string cizim, string yazi = null, double boy = 18) { var i = new Viewbox { Width = boy, Height = boy, Child = new System.Windows.Shapes.Path { Width = 24, Height = 24, Data = Geometry.Parse(cizim), Stroke = new SolidColorBrush(Color.FromRgb(0x1C, 0x1B, 0x18)), StrokeThickness = 1.4 * 24 / boy, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round } }; if (yazi == null) return i; var s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(i); s.Children.Add(new TextBlock { Text = yazi, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }); return s; }
    void Dugme(string ad, string cizim, string yazi, double boy, Action is_) { var b = Bul<Button>(ad); b.Content = Ikon(cizim, yazi, boy); b.Click += (o, e) => is_(); }

    static bool hazir; static void Hazirla() { if (hazir) return; hazir = true; RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; }   // küçük pencereye ekran kartı gerekmez, belleği büyütür
    public AyarPencere(Uygulama u) {
        this.u = u; a = u.A; Hazirla(); var tema = Regex.Match(Xaml("Tema.xaml"), @"<ResourceDictionary[^>]*>(.*)</ResourceDictionary>", RegexOptions.Singleline).Groups[1].Value;
        w = (Window)System.Windows.Markup.XamlReader.Parse(Regex.Replace(Xaml("ayar.xaml").Replace("<!--TEMA-->", tema), "~([^|~<>]*)\\|([^~<>]*)~", m => m.Groups[Soz.Tr ? 1 : 2].Value));
        w.FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./font/#Gabarito, Segoe UI Variable Text, Segoe UI"); w.Title = Bul<TextBlock>("Ad").Text = Kimlik.Ad; w.Language = System.Windows.Markup.XmlLanguage.GetLanguage(Soz.Tr ? "tr-TR" : "en-US"); w.Height = Math.Min(w.Height, SystemParameters.WorkArea.Height - 16); w.Width = Math.Min(w.Width, SystemParameters.WorkArea.Width - 16);
        using (var s = Gdi.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location)) w.Icon = Imaging.CreateBitmapSourceFromHIcon(s.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("simge.ico")) Bul<Image>("Logo").Source = BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderBy(x => Math.Abs(x.PixelWidth - 64)).First();
        System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(w); w.SourceInitialized += (o, e) => HwndSource.FromHwnd(new WindowInteropHelper(w).Handle).AddHook(Kanca); w.StateChanged += (o, e) => Boyla(); w.SizeChanged += (o, e) => Boyla(); Boyla();
        Bul<Button>("Kapat").Tag = Geometry.Parse("M0,0 L10,10 M10,0 L0,10"); Bul<Button>("Kucult").Tag = Geometry.Parse("M0,5 L10,5"); Bul<Button>("Kapat").Click += (o, e) => w.Close(); Bul<Button>("Kucult").Click += (o, e) => w.WindowState = WindowState.Minimized; Bul<Button>("Buyut").Click += (o, e) => BuyutCevir();
        Dugme("AyarDug", Ikonlar.Ayarlar, null, 18, () => PanelAc(!Acik("Panel"))); Dugme("Ekle", Ikonlar.Ekle, Soz.S("Resim ekle", "Add picture"), 15, ResimSec);
        w.PreviewKeyDown += (o, e) => { if (e.Key != System.Windows.Input.Key.Escape) return; e.Handled = true; if (Acik("KaldirSor")) KaldirKapat(); else if (Acik("Panel")) PanelAc(false); else w.Close(); };
        // Panel açıkken sayfaya tıklamak yalnız paneli kapatır, altındakini değiştirmez.
        Bul<Grid>("Sayfa").PreviewMouseDown += (o, e) => { if (Acik("Panel")) { PanelAc(false); e.Handled = true; } }; Bul<Grid>("KaldirSor").MouseDown += (o, e) => { if (e.OriginalSource == o) KaldirKapat(); };
        // Kartlar satırı doldurur; sağda boş sütun kalmaz.
        var kay = Bul<ScrollViewer>("KartKaydir"); kay.SizeChanged += (o, e) => { double en = kay.ActualWidth - 12; if (en > 0) Bul<WrapPanel>("Kartlar").ItemWidth = Math.Floor(en / Math.Max(1, Math.Floor(en / 98))); };
        w.Loaded += (o, e) => { RadioButton k; if (kartlar.TryGetValue(a.Figur, out k)) k.BringIntoView(); };
        KartlariKur(); int n = 0; foreach (var x in new[] { "Calisiyor", "Soruyor", "Bitti" }) { int i = n++; Bul<RadioButton>(x).Click += (o, e) => { sabit = true; Evre(i); }; } Bul<Button>("Dene").Click += (o, e) => u.Dene();
        Secim("Boy", Ayar.Boylar, new[] { Soz.S("Küçük", "Small"), Soz.S("Orta", "Medium") }, a.Boy, v => { a.Boy = v; u.Uygula(); });
        if (a.Ses == "kendi" && KendiSesi.Yol == null) a.Ses = "vurma"; Secim("Ses", Ayar.Sesler, new[] { Soz.S("Vurma", "Clink"), Soz.S("Kendi sesin", "Your own"), Soz.S("Sessiz", "Silent") }, a.Ses, v => { SesKoy(v); if (v != "sessiz" && !(v == "kendi" && KendiSesi.Yol == null)) u.Cal(); }); Bul<Button>("SesSec").Click += (o, e) => SesDosyasi(); SesYaz();
        var kose = Bul<Grid>("Kose"); string[] ka = { Soz.S("Sağ alt", "Bottom right"), Soz.S("Sol alt", "Bottom left"), Soz.S("Sağ üst", "Top right"), Soz.S("Sol üst", "Top left") };
        for (int i = 0; i < 4; i++) { var ad = Ayar.Koseler[i]; var k = new RadioButton { Style = (Style)w.FindResource("Kose"), GroupName = "kose", IsChecked = a.Kose == ad, ToolTip = ka[i], HorizontalAlignment = ad.StartsWith("sol") ? HorizontalAlignment.Left : HorizontalAlignment.Right, VerticalAlignment = ad.EndsWith("alt") ? VerticalAlignment.Bottom : VerticalAlignment.Top }; AutomationProperties.SetName(k, ka[i]); k.Checked += (o, e) => { a.Kose = ad; u.Uygula(); if (!doluyor) u.Dene(); }; kose.Children.Add(k); }
        if (System.Windows.Forms.Screen.AllScreens.Length > 1) Secim("Ekran", Ayar.Ekranlar, new[] { Soz.S("Ana ekran", "Main"), Soz.S("Farenin olduğu", "Where the mouse is") }, a.Ekran, v => { a.Ekran = v; u.Uygula(); }); else Bul<DockPanel>("EkranSatir").Visibility = Visibility.Collapsed;
        Secim("EnKisa", Ayar.Kisalar, new[] { Soz.S("Hepsi", "Any"), Soz.S("10 sn", "10 s"), Soz.S("30 sn", "30 s"), Soz.S("1 dk", "1 min"), Soz.S("5 dk", "5 min") }, a.EnKisa, v => { a.EnKisa = v; u.Uygula(); });
        Kutu("Goster", a.Goster, v => { a.Goster = v; u.Uygula(); }); Kutu("Soru", a.Soru, v => { a.Soru = v; u.Uygula(); }); CheckBox ac = null; ac = Kutu("Acilis", Acilis.Acik, v => { try { Acilis.Koy(v); Uyar(null); } catch (Exception h) { if (!(h is IOException || h is UnauthorizedAccessException || h is COMException)) throw; Uyar(Soz.S("Başlangıç klasörüne yazılamadı.", "The Startup folder could not be written to.")); doluyor = true; ac.IsChecked = Acilis.Acik; doluyor = false; } });
        Secim("Dil", new[] { "tr", "en" }, new[] { "Türkçe", "English" }, Soz.Tr ? "tr" : "en", v => w.Dispatcher.BeginInvoke((Action)(() => u.DilSec(v))));
        Kutu("Guncel", a.Guncel, v => { u.GuncelAyar(v); GuncelCiz(); }); foreach (var x in new[] { "Gunc", "Gunc2" }) Bul<Button>(x).Click += (o, e) => Guncelle(); GuncelCiz(); foreach (var x in new Panel[] { Bul<Panel>("Boy"), Bul<Panel>("Ses"), Bul<Panel>("EnKisa"), Bul<Panel>("Ekran"), Bul<Panel>("Dil"), Bul<Panel>("Kose"), Bul<Panel>("Haller"), Bul<Panel>("Kartlar") }) TekDurak(x);
        Bul<TextBlock>("Hakkinda").Text = Kimlik.Ad + " " + Kimlik.Surum + ". " + Soz.S("Sohbetlerini okumaz.", "Never reads your chats."); Dugme("Cik", Ikonlar.Cik, Soz.S("Uygulamayı kapat", "Quit the app"), 18, () => { w.Close(); u.ExitThread(); }); Dugme("Kaldir", Ikonlar.Sil, Soz.S("Uygulamayı kaldır", "Uninstall the app"), 18, KaldirSor);
        Bul<TextBlock>("KaldirBaslik").Text = string.Format(Soz.S("{0} kaldırılsın mı?", "Uninstall {0}?"), Kimlik.Ad); Bul<TextBlock>("KaldirYazi").Text = string.Format(Soz.S("{0} kapanır, ayarların ve kısayolları silinir. Sonra {0} klasörünü silebilirsin.", "{0} will quit. Your settings and its shortcuts are deleted. You can then delete the {0} folder."), Kimlik.Ad);
        Bul<Button>("KaldirHayir").Click += (o, e) => KaldirKapat(); Bul<Button>("KaldirEvet").Click += (o, e) => { bool kendi = Bul<CheckBox>("KendiDe").IsChecked == true; w.Close(); u.Kaldir(kendi); };
        var isim = Bul<TextBox>("Isim"); isim.LostKeyboardFocus += (o, e) => Adla(); isim.KeyDown += (o, e) => { if (e.Key == System.Windows.Input.Key.Enter) Adla(); }; Bul<Button>("Sil").Click += (o, e) => Sil();
        w.PreviewDragOver += (o, e) => { bool ok = e.Data.GetDataPresent(DataFormats.FileDrop); e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None; Goster("Birak", ok); e.Handled = true; }; w.PreviewDragLeave += (o, e) => Goster("Birak", false); w.PreviewDrop += (o, e) => { Goster("Birak", false); e.Handled = true; var d = e.Data.GetData(DataFormats.FileDrop) as string[]; if (d != null) w.Dispatcher.BeginInvoke((Action)(() => Ekle(d))); };
        canli.Tick += (o, e) => { if (w.WindowState != WindowState.Minimized) Canlandir(); }; w.Closing += (o, e) => { Adla(); canli.Stop(); }; w.Closed += (o, e) => { if (tuval != null) tuval.Dispose(); }; doluyor = false; Durum(); if (!Pencere.Hareket) sabit = true; Evre(0); canli.Start();
    }
    void Goster(string ad, bool ac) { Bul<FrameworkElement>(ad).Visibility = ac ? Visibility.Visible : Visibility.Collapsed; }
    bool Acik(string ad) { return Bul<FrameworkElement>(ad).Visibility == Visibility.Visible; }
    void PanelAc(bool ac) { Goster("Panel", ac); if (ac) { Durum(); Bul<Panel>("Dil").Children.OfType<RadioButton>().First(x => x.IsChecked == true).Focus(); } else Bul<Button>("AyarDug").Focus(); }
    void KaldirSor() { Goster("KendiDe", Ayar.KendiVar); Bul<CheckBox>("KendiDe").IsChecked = false; Goster("Panel", false); Goster("KaldirSor", true); w.UpdateLayout(); Bul<Button>("KaldirHayir").Focus(); }
    void KaldirKapat() { Goster("KaldirSor", false); PanelAc(true); Bul<Button>("Kaldir").Focus(); }
    // Sekme tuşu her seçenek grubunda bir kez, seçili olanda durur; oklar grubun içinde gezer.
    static void TekDurak(Panel p) {
        System.Windows.Input.KeyboardNavigation.SetTabNavigation(p, System.Windows.Input.KeyboardNavigationMode.Once); System.Windows.Input.KeyboardNavigation.SetDirectionalNavigation(p, System.Windows.Input.KeyboardNavigationMode.Contained);
        p.PreviewGotKeyboardFocus += (o, e) => { var s = p.Children.OfType<RadioButton>().FirstOrDefault(x => x.IsChecked == true); if (s == null || e.NewFocus == s || p.IsKeyboardFocusWithin || System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed) return; e.Handled = true; s.Focus(); };
    }

    // --- pencere: ortak üst şerit ---
    [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref Izle i); [StructLayout(LayoutKind.Sequential)] struct Izle { public int Boy, Bayrak; public IntPtr H; public int Sure; }
    void BuyutCevir() { w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }
    void Boyla() {
        bool b = w.WindowState == WindowState.Maximized; var d = Bul<Button>("Buyut"); d.Tag = Geometry.Parse(b ? "M2.5,2.5 v-2 h7 v7 h-2 M.5,2.5 h7 v7 h-7 z" : "M.5,.5 h9 v9 h-9 z"); AutomationProperties.SetName(d, b ? Soz.S("Önceki boyut", "Restore") : Soz.S("Büyüt", "Maximize"));
        double tasma = 0; var kay = PresentationSource.FromVisual(w);
        if (b && kay != null) { var alan = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(w).Handle).WorkingArea; tasma = Math.Max(0, (alan.Left - w.PointToScreen(new Point(0, 0)).X) / kay.CompositionTarget.TransformToDevice.M11); }
        Bul<Grid>("Kok").Margin = new Thickness(tasma);   // büyütülen pencerenin kenarı ekranın dışına taşar
        double en = w.ActualWidth > 0 ? w.ActualWidth : w.Width, boy = w.ActualHeight > 0 ? w.ActualHeight : w.Height, sol = Math.Max(290, Math.Min(480, en * .36)), r = Math.Max(120, Math.Min(sol - 24, (boy - 240) * Sahne.En / Sahne.Boy)); Bul<ColumnDefinition>("Sol").Width = new GridLength(sol); var i = Bul<Image>("Buyuk"); i.Width = Math.Round(r); i.Height = Math.Round(r * Sahne.Boy / Sahne.En);
    }
    // Büyüt düğmesi Windows'a tanıtılır; üstünde durunca Windows 11 yerleşim önerilerini açar. O alanın tıklaması da buradan gelir.
    IntPtr Kanca(IntPtr h, int m, IntPtr wp, IntPtr lp, ref bool tamam) {
        var b = Bul<Button>("Buyut"); if (m == 0x84) { var n = b.PointFromScreen(new Point((short)(long)lp, (short)((long)lp >> 16))); if (n.X >= 0 && n.Y >= 0 && n.X < b.ActualWidth && n.Y < b.ActualHeight) { tamam = true; return (IntPtr)9; } Ustunde(false); }
        else if (m == 0xA0) { bool u_ = (int)wp == 9; Ustunde(u_); if (u_) { var i = new Izle { Boy = Marshal.SizeOf(typeof(Izle)), Bayrak = 0x12, H = h }; TrackMouseEvent(ref i); } } else if (m == 0x2A2) Ustunde(false); else if (m == 0xA1 && (int)wp == 9) tamam = true; else if (m == 0xA2 && (int)wp == 9) { tamam = true; BuyutCevir(); } return IntPtr.Zero;
    }
    void Ustunde(bool v) { var b = Bul<Button>("Buyut"); b.Background = v ? (Brush)w.FindResource("YCukur") : Brushes.Transparent; }
    // Dil değişince yeni pencere eskisinin yerine, aynı boyda ve aynı yerde açılır.
    public void Devral(AyarPencere eski) {
        var r = eski.w.WindowState == WindowState.Normal ? new Rect(eski.w.Left, eski.w.Top, eski.w.Width, eski.w.Height) : eski.w.RestoreBounds; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = r.Left; w.Top = r.Top; w.Width = r.Width; w.Height = r.Height; w.WindowState = eski.w.WindowState; w.ShowInTaskbar = eski.w.ShowInTaskbar; w.ShowActivated = eski.w.ShowActivated;
        w.Show(); PanelAc(true); Bul<ScrollViewer>("Ayarlar").ScrollToVerticalOffset(eski.Bul<ScrollViewer>("Ayarlar").VerticalOffset);
    }

    // --- güncelleme ---
    public void GuncelCiz() { bool v = u.Yeni != null; Goster("Gunc", v); Goster("GuncSatir", v); if (v) Bul<TextBlock>("GuncYazi").Text = Soz.S("Yeni sürüm: ", "New version: ") + u.Yeni.Surum; }
    async void Guncelle() {
        var y = u.Yeni; if (y == null) return; Action<bool> mesgul = v => { foreach (var x in new[] { "Gunc", "Gunc2" }) { var b = Bul<Button>(x); b.IsEnabled = !v; b.Content = v ? Soz.S("Güncelleniyor…", "Updating…") : Soz.S("Güncelle", "Update"); } }; Uyar(null); mesgul(true);
        try { await System.Threading.Tasks.Task.Run(() => Guncelleme.Kur(y)); } catch (Exception e) { if (!Guncelleme.Olagan(e)) throw; mesgul(false); Uyar(Guncelleme.Neden(e)); return; }
        w.Close(); u.ExitThread();
    }
    void Disari() { w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -9000; w.ShowActivated = false; w.ShowInTaskbar = false; }
    public void Goster() { if (Environment.GetCommandLineArgs().Contains("--disarida")) { Disari(); w.Show(); return; } w.Show(); if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; w.Activate(); }
    public void Close() { w.Close(); }
    void Uyar(string s) { Bul<TextBlock>("Uyari").Text = Bul<TextBlock>("Uyari2").Text = s ?? ""; Goster("Uyari", s != null); Goster("Uyari2", s != null); if (s != null) Bul<ScrollViewer>("Ayarlar").ScrollToTop(); }
    void Secim<T>(string yer, T[] D, string[] Y, T ilk, Action<T> is_) { var p = Bul<StackPanel>(yer); for (int i = 0; i < D.Length; i++) { var d = D[i]; var k = new RadioButton { GroupName = yer, Content = Y[i], Tag = d, IsChecked = d.Equals(ilk) }; k.Checked += (o, e) => { if (!doluyor) is_(d); }; p.Children.Add(k); } }
    CheckBox Kutu(string ad, bool ilk, Action<bool> is_) { var c = Bul<CheckBox>(ad); c.IsChecked = ilk; RoutedEventHandler h = (o, e) => { if (!doluyor) is_(c.IsChecked == true); }; c.Checked += h; c.Unchecked += h; return c; }   // Click olayı ekran okuyucuyla gelmez

    // --- şekiller ---
    void KartlariKur() {
        var p = Bul<WrapPanel>("Kartlar"); p.Children.Clear(); kartlar.Clear(); var secili = u.Sahne.Bul(a.Figur);
        foreach (var f in u.Sahne.Hazir.Concat(u.Sahne.Kendi)) {
            var b = f; var resim = Kucuk(f); if (resim == null) continue;   // elle silinmiş ya da bozulmuş resim gösterilmez
            var yazi = new TextBlock { Text = f.Isim, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(5, 0, 5, 6) }; var i = new StackPanel(); i.Children.Add(new Image { Source = resim, Width = 76, Height = 68, Stretch = Stretch.Uniform, Margin = new Thickness(0, 4, 0, 2) }); i.Children.Add(yazi);
            var k = new RadioButton { Style = (Style)w.FindResource("Kart"), GroupName = "sekil", Content = i, IsChecked = f == secili, ToolTip = f.Isim, Tag = yazi }; AutomationProperties.SetName(k, f.Isim); k.Checked += (o, e) => { if (doluyor) return; Adla(); a.Figur = b.Ad; u.Uygula(); u.Sahne.Hafifle(b.Ad); Uyar(null); KendiYaz(); if (Pencere.Hareket) sabit = false; Evre(0); }; p.Children.Add(k); kartlar[f.Ad] = k;
        }
        u.Sahne.Hafifle(secili.Ad); KendiYaz();
    }
    void ResimSec() { var d = new Microsoft.Win32.OpenFileDialog { Title = Soz.S("Resim seç", "Choose a picture"), Multiselect = true, Filter = Soz.S("Resim", "Picture") + "|*.png;*.jpg;*.jpeg;*.gif;*.webp" }; if (d.ShowDialog(w) == true) Ekle(d.FileNames); 
    }
    BitmapSource Kucuk(Figur f) {
        const int K = 3; if (!f.Yukle()) return null; using (var b = new Gdi.Bitmap(52 * K, 46 * K, Gdi.Imaging.PixelFormat.Format32bppPArgb)) {
            using (var g = Gdi.Graphics.FromImage(b)) { g.ScaleTransform(K, K); g.TranslateTransform(-2, 45 - Sahne.Dip); u.Sahne.Ciz(g, new Resim { Sure = 240, Dolu = 1 }, f); }
            var r = new WriteableBitmap(b.Width, b.Height, 96, 96, PixelFormats.Pbgra32, null); Aktar(b, r); r.Freeze(); f.Birak(); return r;
        }
    }
    static void Aktar(Gdi.Bitmap b, WriteableBitmap r) { var k = b.LockBits(new Gdi.Rectangle(0, 0, b.Width, b.Height), Gdi.Imaging.ImageLockMode.ReadOnly, Gdi.Imaging.PixelFormat.Format32bppPArgb); try { r.WritePixels(new Int32Rect(0, 0, b.Width, b.Height), k.Scan0, k.Stride * k.Height, k.Stride); } finally { b.UnlockBits(k); } }
    Figur Secili { get { return u.Sahne.Bul(a.Figur); } }
    void KendiYaz() { var f = Secili; silSor = false; Bul<Button>("Sil").Content = Soz.S("Sil", "Delete"); Goster("Kendi", f.Kendi); Bul<TextBox>("Isim").Text = f.Kendi ? f.Isim : ""; }
    void Ekle(string[] D) {
        string h = null, id = null; Adla(); System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait; try { foreach (var y in D) { string yeni, s = Resimler.Ekle(y, out yeni); if (s == null) id = yeni; else h = (D.Length > 1 ? Path.GetFileName(y) + ": " : "") + s; } } finally { System.Windows.Input.Mouse.OverrideCursor = null; }
        if (id != null) { a.Figur = id; u.Sahne.Tazele(); u.Uygula(); KartlariKur(); if (Pencere.Hareket) sabit = false; Evre(0); } Uyar(h); if (id != null) { w.UpdateLayout(); kartlar[id].BringIntoView(); }   // önizleme üç hali sırayla oynatır
    }
    void Adla() {
        var f = Secili; if (!f.Kendi) return; var ad = Resimler.Duzelt(Bul<TextBox>("Isim").Text); if (ad == "" || ad == f.Isim) { Bul<TextBox>("Isim").Text = f.Isim; return; }
        if (!Resimler.Adla(f.Ad, ad)) { Uyar(Soz.S("Ad kaydedilemedi.", "The name could not be saved.")); return; } f.Tr = f.En = ad; RadioButton k; if (kartlar.TryGetValue(f.Ad, out k)) { ((TextBlock)k.Tag).Text = ad; k.ToolTip = ad; AutomationProperties.SetName(k, ad); }
    }
    void Sil() {
        var f = Secili; if (!f.Kendi) return; if (!silSor) { silSor = true; Bul<Button>("Sil").Content = Soz.S("Emin misin? Sil", "Sure? Delete"); return; }
        if (!Resimler.Sil(f)) { Uyar(Soz.S("Resim silinemedi. Dosya başka bir programda açık olabilir.", "The picture could not be deleted. Another app may be using it.")); return; } a.Figur = u.Sahne.Hazir[0].Ad; u.Sahne.Tazele(); u.Uygula(); KartlariKur(); Uyar(null); Evre(0); kartlar[a.Figur].Focus();
    }

    // --- ses ---
    void SesKoy(string ad) { a.Ses = ad; doluyor = true; foreach (RadioButton k in Bul<StackPanel>("Ses").Children) k.IsChecked = (string)k.Tag == ad; doluyor = false; SesYaz(); u.Uygula(); }
    void SesYaz() { Goster("SesSec", a.Ses == "kendi"); Bul<Button>("SesSec").Content = KendiSesi.Yol == null ? Soz.S("Ses seç", "Choose sound") : Soz.S("Sesi değiştir", "Change sound"); }
    // Vazgeçilirse ya da dosya uygun değilse eski seçim kalır.
    void SesDosyasi() { var d = new Microsoft.Win32.OpenFileDialog { Title = Soz.S("Ses seç (en çok 10 saniye)", "Choose a sound (up to 10 seconds)"), Filter = Soz.S("Ses", "Sound") + " (*.wav, *.mp3)|*.wav;*.mp3" }; if (d.ShowDialog(w) != true) return; var h = KendiSesi.Sec(d.FileName); Uyar(h); if (h == null) { SesKoy("kendi"); u.Cal(); } }

    public void Durum() {
        int n = u.Son.Count(x => x.Durum != null), c = u.Son.Count(x => x.Durum == "busy"), s = u.Son.Count(x => x.Durum == "waiting");
        string yazi, renk; if (Oturumlar.DurumYok) { renk = "YMercan"; yazi = Soz.S("Claude Code'un bu sürümü çalıştığını söylemiyor. Güncellemeyi dene.", "This version of Claude Code doesn't report when it's working. Try updating it."); }
        else if (n == 0) { renk = "YGri"; yazi = Soz.S("Açık Claude Code yok", "Claude Code isn't open"); } else if (s > 0) { renk = "YMercan"; yazi = string.Format(Soz.S("Claude seni bekliyor: {0}", "Claude is waiting for you: {0}"), s); }
        else if (c > 0) { renk = "YTurkuaz"; yazi = string.Format(Soz.S("Claude çalışıyor: {0}", "Claude is working: {0}"), c); } else { renk = "YYesil"; yazi = Soz.S("Claude Code açık, süren iş yok", "Claude Code is open, nothing running"); }
        var t = Bul<TextBlock>("Durum"); if (t.Text != yazi) t.Text = yazi; Bul<System.Windows.Shapes.Ellipse>("DurumNokta").Fill = (Brush)w.FindResource(renk);
    }

    // Tanıtım ve deneme görüntüsü: pencere ekranın dışında, öne geçmeden açılır (--ekran).
    public void Resimle(string yol, int evre_, double sn, string ac = null, string[] ekle = null, int en = 920, int boy = 610) {
        Disari(); w.Width = en; w.Height = boy; w.Show(); canli.Stop(); if (ekle != null) Ekle(ekle); Goster("KaldirSor", false); Goster("Panel", ac == "ayar" || ac == "alt"); Goster("Birak", ac == "birak"); if (ac == "kaldir") KaldirSor(); if (ac == "ayar" || ac == "alt") { Durum(); w.UpdateLayout(); if (ac == "alt") Bul<ScrollViewer>("Ayarlar").ScrollToEnd(); else Bul<ScrollViewer>("Ayarlar").ScrollToTop(); } GuncelCiz(); w.UpdateLayout(); Evre(evre_); evreBas -= sn; son = 0; for (int i = 0; i < 40; i++) { son = 0; Canlandir(); }
        Yaz(yol);
    }
    void Yaz(string yol) {
        w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle); var g = (FrameworkElement)w.Content; var d = new DrawingVisual(); using (var c = d.RenderOpen()) { var y = new Rect(0, 0, g.ActualWidth, g.ActualHeight); c.DrawRectangle(w.Background, null, y); c.DrawRectangle(new VisualBrush(g) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = y }, null, y); }
        var r = new RenderTargetBitmap((int)(g.ActualWidth * 2), (int)(g.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32); r.Render(d); var k = new PngBitmapEncoder(); k.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(yol)) k.Save(f);
    }
    // Büyütme ve klavye sırası, pencere iletileriyle: fare oynamaz, pencere görünmez (DWM ile gizli).
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr wp, IntPtr lp); [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int n, ref int v, int boy);
    public void PencereDene(string yol, Action<bool, string> bak) {
        var h = new WindowInteropHelper(w).Handle; int bir = 1; DwmSetWindowAttribute(h, 13, ref bir, 4); var on = GetForegroundWindow(); w.Width = 920; w.Height = 610; w.Left = 100; w.Top = 100; Goster("Panel", false); Goster("KaldirSor", false); w.UpdateLayout();
        var b = Bul<Button>("Buyut"); var n = b.PointToScreen(new Point(b.ActualWidth / 2, 20)); var lp = (IntPtr)(((int)n.Y << 16) | ((int)n.X & 0xFFFF)); bak((int)SendMessage(h, 0x84, IntPtr.Zero, lp) == 9, "büyüt düğmesi Windows'a tanıtılır");
        SendMessage(h, 0xA0, (IntPtr)9, lp); bak(b.Background != Brushes.Transparent, "üstüne gelince belirir"); SendMessage(h, 0x2A2, IntPtr.Zero, IntPtr.Zero); SendMessage(h, 0xA1, (IntPtr)9, lp); SendMessage(h, 0xA2, (IntPtr)9, lp); w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        var k = Bul<Grid>("Kok"); var sol = k.PointToScreen(new Point(0, 0)); var sag = k.PointToScreen(new Point(k.ActualWidth, k.ActualHeight)); var e = System.Windows.Forms.Screen.FromHandle(h).WorkingArea; bak(w.WindowState == WindowState.Maximized && Math.Abs(sol.X - e.Left) < 3 && Math.Abs(sol.Y - e.Top) < 3 && Math.Abs(sag.X - e.Right) < 3 && Math.Abs(sag.Y - e.Bottom) < 3, "büyüyünce çalışma alanını tam kaplar: " + sol + " " + sag + " " + e); Yaz(yol);
        SendMessage(h, 0xA2, (IntPtr)9, lp); w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle); bak(w.WindowState == WindowState.Normal && w.ActualWidth == 920, "önceki boyuta döner");
        Func<string> gez = () => { var L = new List<string>(); w.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.First)); for (int i = 0; i < 40; i++) { var f = System.Windows.Input.Keyboard.FocusedElement as FrameworkElement; if (f == null) return "odak yok"; var ad = AutomationProperties.GetName(f); if (ad == "") ad = f.Name != "" ? f.Name : Convert.ToString(((f as ContentControl) ?? new ContentControl()).Content); if (L.Count > 0 && L[0] == ad) break; L.Add(ad); f.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)); } return string.Join(" > ", L); };
        bak(true, "sekme sırası: " + gez()); PanelAc(true); bak(true, "panel açıkken: " + gez()); KaldirSor(); bak((System.Windows.Input.Keyboard.FocusedElement as Button) == Bul<Button>("KaldirHayir"), "kaldırma sorusunda odak Vazgeç'te"); KaldirKapat(); bak(Acik("Panel") && !Acik("KaldirSor"), "vazgeçince panele döner"); PanelAc(false); bak(GetForegroundWindow() == on, "ön plandaki pencere değişmedi");
    }

    // --- canlı önizleme: çalışıyor, soruyor, bitti sırayla; birine basınca onda kalır ---
    static readonly double[] Uzun = { 5.5, 2.6, 2.6 };
    void Evre(int i) { evre = i; evreBas = saat.Elapsed.TotalSeconds; if (i == 0) akis = new Akis(); if (i == 2) akis.Buyur(evreBas, 900, false); Bul<RadioButton>(i == 0 ? "Calisiyor" : i == 1 ? "Soruyor" : "Bitti").IsChecked = true; }
    void Canlandir() {
        double an = saat.Elapsed.TotalSeconds, t = an - evreBas, dt = Math.Min(.1, an - son); son = an; bool h = Pencere.Hareket; if (t > Uzun[evre] && h) { Evre(sabit ? evre : (evre + 1) % 3); t = 0; }
        double sure = h ? 3 + 700 * Math.Pow(Math.Min(1, t / 5), 2) : 90; var r = akis.Adim(an, dt, evre == 0 ? sure : evre == 1 ? 240 : 0, true, evre == 1, false); if (!h) r.Buhar = false; if (evre == 2 && !akis.Mesgul) r = new Resim { Sure = 900, Dolu = 1 };
        var hedef = Bul<Image>("Buyuk"); double o = PresentationSource.FromVisual(w) == null ? 1 : PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice.M11; int en = (int)(hedef.Width * o), boy = (int)(hedef.Height * o);
        if (tuval == null || tuval.Width != en) { if (tuval != null) tuval.Dispose(); tuval = new Gdi.Bitmap(en, boy, Gdi.Imaging.PixelFormat.Format32bppPArgb); hedef.Source = ekran = new WriteableBitmap(en, boy, 96, 96, PixelFormats.Pbgra32, null); }
        using (var g = Gdi.Graphics.FromImage(tuval)) { g.Clear(Gdi.Color.Transparent); g.ScaleTransform(en / (float)Sahne.En, boy / (float)Sahne.Boy); u.Sahne.Ciz(g, r, Secili); } Aktar(tuval, ekran);
    }
}
