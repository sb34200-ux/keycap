// 키캡 하나와 바닥 그림자를 그린다
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public class LineIcon { public string Id { get; set; } public string Name { get; set; } public Geometry Shape { get; set; } }

public static class Art
{
    public const double Up = .74, Cell = 1.25, Tilt = .36, Depth = .20; // 그림을 뽑을 때 쓴 비율과 같아야 한다
    const int U = 160, Frames = 11;
    public static readonly FontFamily Font = new FontFamily(new Uri("pack://application:,,,/"), "./res/#Pretendard, Malgun Gothic");
    static readonly Dictionary<string, BitmapSource> raw = new Dictionary<string, BitmapSource>(), made = new Dictionary<string, BitmapSource>();
    static List<LineIcon> icons;

    public static Stream Res(string n) { return Application.GetResourceStream(new Uri("res/" + n, UriKind.Relative)).Stream; }
    static BitmapSource Raw(string n) { BitmapSource b; if (raw.TryGetValue(n, out b)) return b; b = BitmapFrame.Create(Res(n + ".png"), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad); b.Freeze(); return raw[n] = b; }
    public static int H(int z) { return (int)Math.Round(Cell * z); }
    public static int Oy(int z) { return (int)Math.Round(Up * z); }

    // 원본의 한 부분을 화면 픽셀에 딱 맞는 크기로 줄인다
    public static BitmapSource Fit(BitmapSource s, Int32Rect r, int w, int h)
    {
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
        using (var d = v.RenderOpen()) d.DrawImage(new CroppedBitmap(s, r), new Rect(0, 0, w, h));
        var t = new RenderTargetBitmap(Math.Max(1, w), Math.Max(1, h), 96, 96, PixelFormats.Pbgra32); t.Render(v); t.Freeze(); return t;
    }
    // 밝기 3장(검정, 중간, 밝음)을 섞어 어떤 색이든 같은 빛으로 만든다
    static readonly Dictionary<string, byte[][]> base3 = new Dictionary<string, byte[][]>(); static readonly double[] Lin = Enumerable.Range(0, 256).Select(i => Math.Pow(i / 255.0, 2.2)).ToArray(); static readonly byte[] Out = Enumerable.Range(0, 4097).Select(i => (byte)Math.Round(Math.Pow(i / 4096.0, 1 / 2.2) * 255)).ToArray();
    static byte[][] Base(int f, bool left, int z)
    {
        string id = f + (left ? "a" : "b") + z; byte[][] b; if (base3.TryGetValue(id, out b)) return b; if (base3.Count > 90) base3.Clear(); b = new byte[3][];
        for (int i = 0; i < 3; i++) { b[i] = new byte[z * H(z) * 4]; Fit(Raw("key_m" + i), new Int32Rect(f * U, left ? 200 : 0, U, 200), z, H(z)).CopyPixels(b[i], z * 4, 0); } return base3[id] = b;
    }
    public static Color Of(string color) { return (Color)ColorConverter.ConvertFromString(Store.Hex(color)); }
    static BitmapSource Dye(byte[][] b, Color c, int z)
    {
        double[] at = { 0, Lin[0x9E], Lin[0xE0] }; var ch = new[] { c.B, c.G, c.R }; var w = new double[3, 3];
        for (int k = 0; k < 3; k++) for (int i = 0; i < 3; i++) { double q = 1, x = Lin[ch[k]]; for (int j = 0; j < 3; j++) if (j != i) q *= (x - at[j]) / (at[i] - at[j]); w[k, i] = q; }
        var o = new byte[b[0].Length]; for (int i = 0; i < o.Length; i += 4)
        {
            int a = b[0][i + 3]; if (a == 0) continue; o[i + 3] = (byte)a;
            for (int k = 0; k < 3; k++) { double v = 0; for (int j = 0; j < 3; j++) v += w[k, j] * Lin[Math.Min(255, b[j][i + k] * 255 / Math.Max(1, (int)b[j][i + 3]))]; o[i + k] = (byte)(Out[(int)(Math.Max(0, Math.Min(1, v)) * 4096)] * a / 255); }
        }
        var s = BitmapSource.Create(z, H(z), 96, 96, PixelFormats.Pbgra32, null, o, z * 4); s.Freeze(); return s;
    }
    // 눌리는 그림을 다 만들었으면 밑그림은 비운다. 색을 바꾸면 다시 읽는다
    public static void Rest() { raw.Remove("key_m0"); raw.Remove("key_m1"); raw.Remove("key_m2"); base3.Clear(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
    public static int Frame(double press) { return Math.Max(0, Math.Min(Frames - 1, (int)Math.Round(press / Depth * (Frames - 1)))); }
    public const int Steps = Frames;
    public static BitmapSource Key(string color, bool left, double press, int z)
    {
        return Key(color, left, Frame(press), z);
    }
    public static BitmapSource Key(string color, bool left, int f, int z)
    {
        string id = color + (left ? 1 : 0) + "_" + f + "_" + z; BitmapSource b; if (made.TryGetValue(id, out b)) return b;
        if (made.Count > 400) made.Clear();
        return made[id] = Dye(Base(f, left, z), Of(color), z);
    }
    public static BitmapSource Shade(int part, int z, int w, int h)
    {
        string id = "s" + part + "_" + z; BitmapSource b; if (made.TryGetValue(id, out b)) return b; int m = (int)(.7 * U), hh = (int)(2.6 * U), r = (int)(1.5 * U);
        Int32Rect c = part == 0 ? new Int32Rect(0, 0, m + U, hh) : part == 1 ? new Int32Rect(m + 2 * U, 0, U, hh) : new Int32Rect(m + 4 * U, 0, U + r, hh);
        if (part == 3) return made[id] = Fit(Raw("shadow1"), new Int32Rect(0, 0, m + U + r, hh), w, h);
        return made[id] = Fit(Raw("shadow5"), c, w, h);
    }
    public static List<LineIcon> Icons
    {
        get
        {
            if (icons != null) return icons; icons = new List<LineIcon>();
            using (var s = new StreamReader(Res("icons.txt"), Encoding.UTF8)) foreach (var l in s.ReadToEnd().Split('\n')) { var p = l.Trim().Split('|'); if (p.Length < 3) continue; var g = Geometry.Parse(p[2]); g.Freeze(); icons.Add(new LineIcon { Id = p[0], Name = p[1], Shape = g }); }
            return icons;
        }
    }
    // 새긴 글자는 바탕과 더 뚜렷하게 구분되는 쪽을 쓴다
    public static Color Ink(string color) { var c = Of(color); double l = .2126 * Lin[c.R] + .7152 * Lin[c.G] + .0722 * Lin[c.B]; return .835 / (l + .05) > (l + .05) / .0705 ? Color.FromRgb(0xF0, 0xEA, 0xE1) : Color.FromRgb(0x29, 0x26, 0x23); }
}

// 바닥 그림자: 왼쪽 끝, 가운데 반복, 오른쪽 끝
public class ShadeView : FrameworkElement
{
    public int N, Z; public double Sc = 1;
    public static int Left(int z) { return (int)Math.Round(.7 * z); }
    public static int Right(int z) { return (int)Math.Round(1.5 * z); }
    public static int Top(int z) { return (int)Math.Round(.95 * z); }
    public static int High(int z) { return (int)Math.Round(2.6 * z); }
    public void Set(int n, int z, double sc) { N = n; Z = z; Sc = sc; Width = (Left(z) + n * z + Right(z)) / sc; Height = High(z) / sc; InvalidateVisual(); }
    protected override void OnRender(DrawingContext d)
    {
        if (Z == 0) return; int l = Left(Z), r = Right(Z), h = High(Z); Action<int, int, int> P = (k, x, w) => d.DrawImage(Art.Shade(k, Z, w, h), new Rect(x / Sc, 0, w / Sc, h / Sc));
        if (N == 1) { P(3, 0, l + Z + r); return; }
        P(0, 0, l + Z); for (int i = 1; i < N - 1; i++) P(1, l + i * Z, Z); P(2, l + (N - 1) * Z, Z + r);
    }
}

public class KeyView : FrameworkElement
{
    public KeyCfg K; public int Z; public double Sc = 1; public bool HasLeft; public Action Invoke;
    double p, v, jolt, jv, stay; bool down, want, hit, live; TimeSpan last; BitmapSource pic; string picId; Pen pen; LineIcon line; double fade = 1;

    public KeyView() { RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); UseLayoutRounding = true; SnapsToDevicePixels = true; }
    public void Set(KeyCfg k, int z, double sc, bool left)
    {
        K = k; Z = z; Sc = sc; HasLeft = left; Width = z / sc; Height = Art.H(z) / sc; pic = null; picId = null; pen = null; line = null;
        System.Windows.Automation.AutomationProperties.SetName(this, k.name); Prepare(); InvalidateVisual();
    }
    public double Fade { get { return fade; } set { fade = value; Opacity = value; } }

    void Prepare()
    {
        BitmapSource s = null; double size = .47;
        if (K.look == "app") s = K.open.Count > 0 ? Shell.Icon(K.open[0]) : null;
        else if (K.look == "image" && K.image != "") { s = Picture(K.image); size = .60; }
        if (s != null) { double m = Math.Max(s.PixelWidth, s.PixelHeight), f = size * Z / m; pic = Art.Fit(s, new Int32Rect(0, 0, s.PixelWidth, s.PixelHeight), Math.Max(1, (int)Math.Round(s.PixelWidth * f)), Math.Max(1, (int)Math.Round(s.PixelHeight * f))); picId = K.look; }
        if (pic == null && !(K.look == "text" && K.text != "")) { line = Art.Icons.FirstOrDefault(i => i.Id == K.icon); if (line == null && (K.open.Count > 0 || K.look == "app" && K.open.Count > 0)) line = Art.Icons.First(i => i.Id == "sparkles"); }
        var b = new SolidColorBrush(Art.Ink(K.color)); b.Freeze(); pen = new Pen(b, 1.75) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; pen.Freeze();
    }
    // 내 사진: 가운데를 정사각형으로 잘라 쓴다
    static BitmapSource Picture(string f)
    {
        try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 512; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); int n = Math.Min(b.PixelWidth, b.PixelHeight); var c = new CroppedBitmap(b, new Int32Rect((b.PixelWidth - n) / 2, (b.PixelHeight - n) / 2, n, n)); c.Freeze(); return c; }
        catch (Exception) { return null; }
    }

    protected override void OnRender(DrawingContext d)
    {
        if (Z == 0) return; double w = Z / Sc, h = Art.H(Z) / Sc, q = Math.Max(0, p); int sh = Shift; if (sh != 0) d.PushTransform(new TranslateTransform(0, sh / Sc)); Paint(d, w, h, q); if (sh != 0) d.Pop();
    }
    void Paint(DrawingContext d, double w, double h, double q)
    {
        d.DrawImage(Art.Key(K.color, HasLeft, q, Z), new Rect(0, 0, w, h));
        double cx = Z / 2.0, cy = Art.Oy(Z) - .218 * Z + Art.Tilt * q * Z; // 픽셀 기준 윗면 가운데
        if (pic != null)
        {
            var r = new Rect(Math.Round(cx - pic.PixelWidth / 2.0) / Sc, Math.Round(cy - pic.PixelHeight / 2.0) / Sc, pic.PixelWidth / Sc, pic.PixelHeight / Sc);
            if (picId == "image") d.PushClip(new RectangleGeometry(r, .09 * w, .09 * w)); d.DrawImage(pic, r); if (picId == "image") d.Pop(); return;
        }
        if (K.look == "text" && K.text != "")
        {
            int n = new StringInfo(K.text).LengthInTextElements; double fs = (n > 3 ? .185 : n > 2 ? .215 : .25) * w;
            var t = new FormattedText(K.text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Art.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), fs, pen.Brush, Sc);
            if (t.Width > .70 * w) { t.SetFontSize(fs * .70 * w / t.Width); } d.DrawText(t, new Point(cx / Sc - t.Width / 2, cy / Sc - t.Height / 2)); return;
        }
        if (line == null) return; double s = .40 * w / 24;
        d.PushTransform(new MatrixTransform(s, 0, 0, s, cx / Sc - 12 * s, cy / Sc - 12 * s)); d.DrawGeometry(line.Id == "play" ? pen.Brush : null, pen, line.Shape); d.Pop();
    }

    // 키보드처럼: 빠르게 내려가다 한 번 걸리고, 바닥에 탁 닿아 살짝 튀고, 떼면 스프링 힘으로 튀어 오른다
    public static bool Tactile = true; public Action Bottom;
    const double Fall = 444, Rise = 205;
    public void Press(bool on)
    {
        if (on == want) return; want = on; if (on) { down = true; hit = false; stay = 0; } Wake();
    }
    // 옆 키캡이 바닥에 닿을 때 판을 타고 오는 떨림
    public void Nudge(double u) { jv += u * 250; Wake(); }
    void Wake() { if (!live) { live = true; last = TimeSpan.Zero; CompositionTarget.Rendering += Tick; } }
    void Tick(object o, EventArgs a)
    {
        var t = ((RenderingEventArgs)a).RenderingTime; if (t == last) return; double dt = last == TimeSpan.Zero ? .006 : Math.Min(.05, (t - last).TotalSeconds); last = t; const double D = Art.Depth; int n = Math.Max(1, (int)(dt * 2400)); double h = dt / n; bool landed = false;
        for (int i = 0; i < n; i++)
        {
            if (down)
            {
                double q = p / D, f = !Tactile ? Fall : q < .28 ? Fall : q < .50 ? (v > 3 ? -2.2 * Fall : .25 * Fall) : 1.8 * Fall; v += f * h; p += v * h;
                if (p >= D) { p = D; if (!hit) { hit = true; landed = true; } v = v > .9 ? -v * .28 : 0; }
                if (hit) { stay += h; if (!want && stay > .02) down = false; } // 아무리 짧게 눌러도 바닥까지는 갔다 온다
            }
            else { v -= Rise * h; p += v * h; if (p <= 0) { p = 0; v = v < -.9 ? -v * .34 : 0; } }
            jv += (-22000 * jolt - 110 * jv) * h; jolt += jv * h;
        }
        if (Math.Abs(jolt) < .003 && Math.Abs(jv) < .4) jolt = jv = 0;
        bool rest = down ? hit && p >= D - 1e-9 && v == 0 && want && stay > .02 : p == 0 && v == 0; if (rest && jolt == 0 && jv == 0) { live = false; CompositionTarget.Rendering -= Tick; }
        InvalidateVisual(); if (landed && Bottom != null) Bottom();
    }
    public double Pressed { get { return p; } }
    public int Shift { get { return (int)Math.Round(jolt * Z); } }

    protected override AutomationPeer OnCreateAutomationPeer() { return new Peer(this); }
    class Peer : FrameworkElementAutomationPeer, IInvokeProvider
    {
        public Peer(KeyView k) : base(k) { }
        protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.Button; }
        protected override string GetClassNameCore() { return "Keycap"; }
        protected override bool IsControlElementCore() { return true; }
        protected override bool IsContentElementCore() { return true; }
        public override object GetPattern(PatternInterface i) { return i == PatternInterface.Invoke ? this : base.GetPattern(i); }
        public void Invoke() { var k = (KeyView)Owner; k.Dispatcher.BeginInvoke(new Action(() => { if (k.Invoke != null) k.Invoke(); })); }
    }
}
