// 윈도우와 닿는 부분: 설치된 앱 목록, 아이콘, 열기, 화면 정보
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public class AppItem { public string Name { get; set; } public string Id { get; set; } }

[StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; public int W { get { return R - L; } } public int H { get { return B - T; } } }
[StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
public class Mon { public RECT Full, Work; public string Name; public bool Primary; public double Scale; }

public static class Win
{
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
#if TEST
    public static bool Fake; public static POINT FakeAt; // 검사할 때 사용자의 마우스를 건드리지 않으려고 쓴다
    public static POINT Cursor() { if (Fake) return FakeAt; POINT p; GetCursorPos(out p); return p; }
#else
    public static POINT Cursor() { POINT p; GetCursorPos(out p); return p; }
#endif
    delegate bool WinProc(IntPtr h, IntPtr d);
    [DllImport("user32.dll")] static extern bool EnumWindows(WinProc p, IntPtr d);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    static string Class(IntPtr h) { var s = new StringBuilder(64); GetClassName(h, s, 64); return s.ToString(); }
    static bool IsShell(string c) { return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" || c == "XamlExplorerHostIslandWindow" || c == "Windows.UI.Core.CoreWindow" || c == "ForegroundStaging" || c == "MultitaskingViewFrame"; }
    // 다른 창이 이 자리를 덮고 있는지. 투명한 덧창이나 작은 도구 창은 세지 않는다
    public static bool Covered(RECT b, params IntPtr[] mine)
    {
        bool hit = false; WinProc p = (h, d) =>
        {
            if (Array.IndexOf(mine, h) >= 0 || !IsWindowVisible(h) || IsIconic(h)) return true; RECT r; if (!GetWindowRect(h, out r)) return true;
            if (Math.Min(r.R, b.R) - Math.Max(r.L, b.L) < 12 || Math.Min(r.B, b.B) - Math.Max(r.T, b.T) < 12) return true;
            int ex = GetWindowLong(h, -20); if ((ex & (0x20 | 0x80 | 0x08000000)) != 0) return true; int ck; if (DwmGetWindowAttribute(h, 14, out ck, 4) == 0 && ck != 0) return true; if (IsShell(Class(h))) return true; hit = true; return false;
        };
        EnumWindows(p, IntPtr.Zero); GC.KeepAlive(p); return hit;
    }
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    delegate bool MonProc(IntPtr h, IntPtr dc, IntPtr r, IntPtr d);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonProc p, IntPtr d);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct MI { public int cb; public RECT m, w; public int f; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string n; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr h, ref MI i);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr h, int t, out uint x, out uint y);

    public static void Style(IntPtr h, bool through)
    {
        const int EX = -20; int s = GetWindowLong(h, EX) | 0x08000000 | 0x80; if (through) s |= 0x20; SetWindowLong(h, EX, s); // 포커스를 뺏지 않고 Alt+Tab에 나오지 않게
    }
    public static void Caption(IntPtr h, Color c) { int v = c.R | c.G << 8 | c.B << 16; DwmSetWindowAttribute(h, 35, ref v, 4); DwmSetWindowAttribute(h, 34, ref v, 4); }
    public static List<Mon> Monitors()
    {
        var l = new List<Mon>();
        MonProc p = (h, dc, r, d) => { var i = new MI(); i.cb = Marshal.SizeOf(typeof(MI)); if (GetMonitorInfo(h, ref i)) { uint x = 96, y; GetDpiForMonitor(h, 0, out x, out y); l.Add(new Mon { Full = i.m, Work = i.w, Name = i.n, Primary = (i.f & 1) != 0, Scale = x / 96.0 }); } return true; };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, p, IntPtr.Zero); GC.KeepAlive(p); return l;
    }
    // 발표나 영상처럼 화면을 꽉 채운 창이 앞에 있는지
    public static bool FullScreenOn(Mon m)
    {
        IntPtr h = GetForegroundWindow(); if (h == IntPtr.Zero) return false;
        if (IsShell(Class(h))) return false;
        RECT r; if (!GetWindowRect(h, out r)) return false;
        if (IsZoomed(h) && (GetWindowLong(h, -16) & 0xC00000) == 0xC00000) return false;
        return r.L <= m.Full.L && r.T <= m.Full.T && r.R >= m.Full.R && r.B >= m.Full.B;
    }
}

public static class Shell
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE s, int f, out IntPtr h); }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)] static extern int SHCreateItemFromParsingName(string p, IntPtr c, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out object o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] struct BMP { public int type, w, h, stride; public short planes, bpp; public IntPtr bits; }
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, out BMP b);
    [StructLayout(LayoutKind.Sequential)] struct BIH { public int size, w, h; public short planes, bpp; public int comp, img, xp, yp, used, imp; }
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr h, int s, int n, byte[] b, ref BIH i, int u);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);

    static List<AppItem> apps;
    // 시작 메뉴에 있는 모든 앱 (스토어 앱 포함)
    public static List<AppItem> Apps()
    {
        if (apps != null) return apps;
        var l = new List<AppItem>();
        try
        {
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            foreach (dynamic i in sh.NameSpace("shell:AppsFolder").Items()) { string n = i.Name, p = i.Path; if (!string.IsNullOrWhiteSpace(n) && !string.IsNullOrEmpty(p) && !Junk(n, p)) l.Add(new AppItem { Name = n, Id = p }); }
        }
        catch (Exception) { }
        return apps = l.OrderBy(a => a.Name, StringComparer.CurrentCulture).ToList();
    }
    static bool Junk(string n, string p)
    {
        string a = n.ToLowerInvariant(), b = p.ToLowerInvariant();
        return a.Contains("uninstall") || a.EndsWith("제거") || a.StartsWith("제거") || a.Contains("readme") || b.EndsWith(".txt") || b.EndsWith(".chm") || b.EndsWith(".html") || b.EndsWith(".htm") || b.EndsWith(".pdf") || b.EndsWith(".rtf") || b.StartsWith("http");
    }
    public static AppItem FindApp(params string[] names) { foreach (var n in names) { var a = Apps().FirstOrDefault(x => string.Equals(x.Name, n, StringComparison.CurrentCultureIgnoreCase)); if (a != null) return a; } return null; }

    static readonly Dictionary<string, BitmapSource> cache = new Dictionary<string, BitmapSource>();
    // 바꾸기 창을 닫으면 목록에 쓴 아이콘을 비운다
    public static void Trim() { lock (cache) cache.Clear(); }
    // 아이콘을 크게 가져와 빈 테두리를 잘라 낸다
    public static BitmapSource Icon(Target t)
    {
        if (t == null || t.kind == "url") return null;
        string p = t.kind == "app" ? "shell:AppsFolder\\" + t.value : t.value; BitmapSource b;
        lock (cache) if (cache.TryGetValue(p, out b)) return b;
        b = Load(p, 256); lock (cache) cache[p] = b; return b;
    }
    static BitmapSource Load(string p, int size)
    {
        object o = null; IntPtr h = IntPtr.Zero;
        try
        {
            Guid g = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); if (SHCreateItemFromParsingName(p, IntPtr.Zero, ref g, out o) != 0) return null;
            if (((IShellItemImageFactory)o).GetImage(new SIZE { cx = size, cy = size }, 4, out h) != 0) return null;
            BMP m; if (GetObject(h, Marshal.SizeOf(typeof(BMP)), out m) == 0) return null;
            int w = m.w, hh = Math.Abs(m.h); var px = new byte[w * hh * 4]; var i = new BIH { size = 40, w = w, h = -hh, planes = 1, bpp = 32 };
            IntPtr dc = GetDC(IntPtr.Zero); GetDIBits(dc, h, 0, hh, px, ref i, 0); ReleaseDC(IntPtr.Zero, dc);
            if (size == 256 && w == 256 && hh == 256) { Func<int, int, bool> on = (x, y) => px[(y * w + x) * 4 + 3] > 12; bool frame = true; for (int k = 20; k < 236 && frame; k += 12) frame = (on(k, 0) || on(k, 1)) && (on(0, k) || on(1, k)) && !on(k, 12) && !on(12, k) && !on(k, 243) && !on(243, k); if (frame) return Load(p, 48); }
            int l = w, r = -1, tp = hh, bt = -1; for (int y = 0; y < hh; y++) for (int x = 0; x < w; x++) if (px[(y * w + x) * 4 + 3] > 12) { if (x < l) l = x; if (x > r) r = x; if (y < tp) tp = y; if (y > bt) bt = y; }
            if (r < 0) { for (int k = 3; k < px.Length; k += 4) px[k] = 255; l = tp = 0; r = w - 1; bt = hh - 1; }
            BitmapSource s = BitmapSource.Create(w, hh, 96, 96, PixelFormats.Pbgra32, null, px, w * 4); s = new CroppedBitmap(s, new Int32Rect(l, tp, r - l + 1, bt - tp + 1)); s = new CachedBitmap(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); s.Freeze(); return s;
        }
        catch (Exception) { return null; }
        finally { if (h != IntPtr.Zero) DeleteObject(h); if (o != null) Marshal.ReleaseComObject(o); }
    }

    // 끌어다 놓거나 고른 파일을 열 것으로 바꾼다. 바로가기는 원래 프로그램을 따라간다
    public static Target FromPath(string p)
    {
        string n = Path.GetFileNameWithoutExtension(p), e = (Path.GetExtension(p) ?? "").ToLowerInvariant(); if (string.IsNullOrEmpty(n) || Directory.Exists(p)) n = new DirectoryInfo(p).Name;
        if (e == ".url") { var u = File.ReadAllLines(p).FirstOrDefault(x => x.StartsWith("URL=", StringComparison.OrdinalIgnoreCase)); if (u != null && u.Substring(4).Trim().StartsWith("http", StringComparison.OrdinalIgnoreCase)) return new Target { kind = "url", value = u.Substring(4).Trim(), name = n }; }
        if (e == ".lnk")
        {
            try
            {
                dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = s.CreateShortcut(p); string t = k.TargetPath, a = k.Arguments;
                if (!string.IsNullOrEmpty(t) && t.IndexOf("\\Installer\\{", StringComparison.OrdinalIgnoreCase) < 0 && (File.Exists(t) || Directory.Exists(t))) return new Target { kind = "path", value = t, args = a, name = n };
            }
            catch (Exception) { }
        }
        if (e == ".exe") { try { string d = FileVersionInfo.GetVersionInfo(p).FileDescription; if (!string.IsNullOrWhiteSpace(d) && d.Length <= 24) n = d.Trim(); } catch (Exception) { } }
        return new Target { kind = "path", value = p, name = n };
    }
    public static Target FromUrl(string s)
    {
        s = s.Trim(); if (s.Length == 0 || s.Contains(" ") || s.Contains("\n")) return null;
        if (!s.Contains("://")) { if (s.StartsWith("ms-settings:")) return new Target { kind = "url", value = s, name = "설정" }; int d = s.IndexOf('.'); if (d <= 0 || d >= s.Length - 2) return null; s = "https://" + s; }
        Uri u; if (!Uri.TryCreate(s, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https")) return null;
        string h = u.Host; if (h.StartsWith("www.")) h = h.Substring(4); return new Target { kind = "url", value = s, name = h };
    }

    // 하나씩 연다. 실패한 것의 이름을 돌려준다
    public static string Open(Target t)
    {
        try
        {
            if (t.kind == "app") { if (!AppExists(t.value)) return t.name; Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"shell:AppsFolder\\" + t.value + "\"") { UseShellExecute = false }); return null; }
            if (t.kind == "url") { if (!(t.value.StartsWith("http://") || t.value.StartsWith("https://") || t.value.StartsWith("ms-settings:"))) return t.name; Process.Start(new ProcessStartInfo(t.value) { UseShellExecute = true }); return null; }
            if (!File.Exists(t.value) && !Directory.Exists(t.value)) return t.name;
            var i = new ProcessStartInfo(t.value) { UseShellExecute = true, Arguments = t.args ?? "" }; if (File.Exists(t.value)) i.WorkingDirectory = Path.GetDirectoryName(t.value);
            Process.Start(i); return null;
        }
        catch (System.ComponentModel.Win32Exception e) { return e.NativeErrorCode == 1223 ? null : t.name; } // 1223: 사용자가 직접 취소
        catch (Exception) { return t.name; }
    }
    static bool AppExists(string id) { object o = null; Guid g = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"); try { return SHCreateItemFromParsingName("shell:AppsFolder\\" + id, IntPtr.Zero, ref g, out o) == 0; } finally { if (o != null) Marshal.ReleaseComObject(o); } }

    // 폴더 고르기 창
    [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class FileOpenDialog { }
    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog
    {
        [PreserveSig] int Show(IntPtr p); void a1(); void a2(); void a3(); void a4(); void a5(); void SetOptions(uint o); void GetOptions(out uint o); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string s); void a15(); void a16(); void GetResult(out IShellItem i);
    }
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem { void b1(); void b2(); void GetDisplayName(uint n, [MarshalAs(UnmanagedType.LPWStr)] out string s); }
    public static string PickFolder(IntPtr owner)
    {
        var d = (IFileDialog)new FileOpenDialog(); uint o; d.GetOptions(out o); d.SetOptions(o | 0x20 | 0x40); d.SetTitle("키캡에 넣을 폴더 고르기");
        if (d.Show(owner) != 0) return null; IShellItem i; d.GetResult(out i); string s; i.GetDisplayName(0x80058000, out s); return s;
    }

    // 윈도우를 켤 때 같이 열기: 시작 프로그램 폴더의 바로가기 하나
    static string Lnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "gomi dock.lnk"); } }
    static string Me { get { return Process.GetCurrentProcess().MainModule.FileName; } }
    public static bool AutoStart
    {
        get { return File.Exists(Lnk); }
        set { try { if (!value) { File.Delete(Lnk); return; } dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = s.CreateShortcut(Lnk); k.TargetPath = Me; k.WorkingDirectory = Path.GetDirectoryName(Me); k.Save(); } catch (Exception) { } }
    }
    public static void FixAutoStart() { try { if (!AutoStart) return; dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); string t = s.CreateShortcut(Lnk).TargetPath; if (!string.Equals(t, Me, StringComparison.OrdinalIgnoreCase)) AutoStart = true; } catch (Exception) { } }
}
