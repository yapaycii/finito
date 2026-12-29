// Saydam, tıklamayı alta geçiren, odak almayan, görev çubuğunda ve Alt+Tab'da görünmeyen pencere.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Pencere : NativeWindow, IDisposable {
    [StructLayout(LayoutKind.Sequential)] struct P { public int X, Y; public P(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Karisim { public byte Op, Bayrak, Alfa, Bicim; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct Girdi { public uint Boy, Zaman; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr ekran, ref P yer, ref P boy, IntPtr kaynak, ref P kyer, int renk, ref Karisim k, int bayrak);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr ust, int x, int y, int w, int b, uint f);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(P p, int f);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int n);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int tur, out uint x, out uint y);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int d);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Girdi g);
    const int Tur = 0x80000 | 0x20 | 0x8 | 0x80 | 0x8000000;   // LAYERED, TRANSPARENT, TOPMOST, TOOLWINDOW, NOACTIVATE
    bool acik;

    public Pencere() { CreateHandle(new CreateParams { Caption = Kimlik.Ad, Style = unchecked((int)0x80000000), ExStyle = Tur, Width = 1, Height = 1 }); }
    public void Koy(Bitmap b, Point yer, float alfa) {
        IntPtr ekran = GetDC(IntPtr.Zero), dc = CreateCompatibleDC(ekran), bmp = b.GetHbitmap(Color.FromArgb(0)), eski = SelectObject(dc, bmp);
        try { var y = new P(yer.X, yer.Y); var n = new P(b.Width, b.Height); var s = new P(0, 0); var k = new Karisim { Alfa = (byte)(255 * alfa), Bicim = 1 }; UpdateLayeredWindow(Handle, ekran, ref y, ref n, dc, ref s, 0, ref k, 2); }
        finally { SelectObject(dc, eski); DeleteObject(bmp); DeleteDC(dc); ReleaseDC(IntPtr.Zero, ekran); }
        if (!acik) { acik = true; ShowWindow(Handle, 8); SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }   // odak almadan göster, en üste al
    }
    public void Gizle() { if (!acik) return; acik = false; ShowWindow(Handle, 0); }
    public void Dispose() { DestroyHandle(); }

    public static float Olcek(Screen e) { uint x = 96, y; try { GetDpiForMonitor(MonitorFromPoint(new P(e.Bounds.X + e.Bounds.Width / 2, e.Bounds.Y + e.Bounds.Height / 2), 2), 0, out x, out y); } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { } return x / 96f; }
    // Oyun, sunum ya da o ekranı kaplayan film, tarayıcı: program görünmez ve ses çıkarmaz.
    public static bool TamEkran(Screen e) {
        int d; if (SHQueryUserNotificationState(out d) == 0 && (d == 3 || d == 4)) return true; return Kaplar(GetForegroundWindow(), e);
    }
    public static bool Kaplar(IntPtr h, Screen e) {
        RECT r; if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return false; var s = new System.Text.StringBuilder(64); GetClassName(h, s, 64); var c = s.ToString();
        if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "XamlExplorerHostIslandWindow" || c == "MultitaskingViewFrame") return false;
        // Görev çubuğu gizliyse ekranı kaplamış sıradan pencere de her yeri örter; kenarı duruyorsa tam ekran değildir.
        return (GetWindowLong(h, -16) & 0x40000) == 0 && r.L <= e.Bounds.Left && r.T <= e.Bounds.Top && r.R >= e.Bounds.Right && r.B >= e.Bounds.Bottom;
    }
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(int n, int a, out bool y, int b);
    public static bool Hareket { get { bool v; return !SystemParametersInfo(0x1042, 0, out v, 0) || v; } }   // Windows'ta "animasyon efektleri" kapalıysa buhar tütmez
    public static double Bosta() { var g = new Girdi { Boy = 8 }; return GetLastInputInfo(ref g) ? unchecked((uint)Environment.TickCount - g.Zaman) / 1000.0 : 0; }
}
