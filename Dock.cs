// 바탕화면에 떠 있는 키캡 줄
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// 그림자와 이름표만 있는 층. 마우스는 그대로 통과한다
public class Layer : Window
{
    public readonly Canvas C = new Canvas(); public readonly ShadeView Shade = new ShadeView(); public readonly Border Lab = new Border(); public readonly TextBlock Text = new TextBlock();
    public Layer()
    {
        Title = "gomi dock 그림자"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -9000;
        Text.FontFamily = Art.Font; Text.FontWeight = FontWeights.SemiBold; Text.FontSize = 13.5; Text.Foreground = new SolidColorBrush(Color.FromRgb(0x2A, 0x27, 0x24)); Text.Margin = new Thickness(13, 6, 13, 7);
        Lab.Background = new SolidColorBrush(Color.FromArgb(0xF8, 0xFC, 0xFA, 0xF7)); Lab.CornerRadius = new CornerRadius(15); Lab.Child = Text; Lab.Opacity = 0; Lab.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Direction = 270, Opacity = .26, Color = Color.FromRgb(30, 24, 18) };
        C.Children.Add(Shade); C.Children.Add(Lab); Content = C;
    }
    protected override void OnSourceInitialized(EventArgs e) { base.OnSourceInitialized(e); Win.Style(new WindowInteropHelper(this).Handle, true); }
}

public class Dock : Window
{
    readonly Layer layer = new Layer(); readonly Canvas row = new Canvas(); readonly Border catcher = new Border(); readonly System.Windows.Shapes.Rectangle mark = new System.Windows.Shapes.Rectangle();
    readonly List<KeyView> views = new List<KeyView>(); readonly DispatcherTimer watch = new DispatcherTimer(), hush = new DispatcherTimer(), warm = new DispatcherTimer();
    int Z; double Sc = 1; Mon mon; RECT box; IntPtr hw, hl; int down = -1, hover = -1; bool moving, shown = true, peek; int tick, edge; DateTime hold = DateTime.Now.AddSeconds(7), left; bool cover; ContextMenu menu; POINT p0; RECT b0; string tagFor;
    static readonly double[] Sizes = { 48, 58, 74 };
    public Editor Ed;

    public Dock()
    {
        Title = "gomi dock"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -9000; AllowDrop = true; Content = row; UseLayoutRounding = true;
        catcher.Background = new SolidColorBrush(Color.FromArgb(1, 128, 128, 128)); row.Children.Add(catcher); // 키캡 사이 틈도 눌리도록 거의 안 보이는 바닥
        mark.Fill = new SolidColorBrush(Color.FromRgb(0x5E, 0x7F, 0x5B)); mark.RadiusX = mark.RadiusY = 1.5; mark.Visibility = Visibility.Collapsed; Panel.SetZIndex(mark, 9); row.Children.Add(mark);
        Store.Changed += Build; DpiChanged += (s, e) => Dispatcher.BeginInvoke(new Action(Build));
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => Dispatcher.BeginInvoke(new Action(Build), DispatcherPriority.ApplicationIdle);
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += (s, e) => Dispatcher.BeginInvoke(new Action(() => { if (down < 0) Place(); }), DispatcherPriority.ApplicationIdle);
        watch.Interval = TimeSpan.FromMilliseconds(120); watch.Tick += (s, e) => Watch(); hush.Tick += (s, e) => { hush.Stop(); Say(null, 0, 0); }; warm.Interval = TimeSpan.FromMilliseconds(300); warm.Tick += (s, e) => { warm.Stop(); Ready(0, Z); };
    }
    public void Start() { layer.Show(); hl = new WindowInteropHelper(layer).Handle; Owner = layer; Show(); hw = new WindowInteropHelper(this).Handle; Win.Style(hw, false); Build(); Order(); watch.Start(); if (Store.C.mode == 0) Hint(); }
    void Hint() { hold = DateTime.Now.AddSeconds(7); Say("창이 덮으면 비켜 있어요. 화면 맨 아래에 마우스를 대면 나와요", views.Count / 2.0, 6000); }

    // 키캡을 새로 놓는다
    public void Build()
    {
        if (hw == IntPtr.Zero) return; var ms = Win.Monitors(); if (ms.Count == 0) return;
        mon = ms.FirstOrDefault(m => m.Name == Store.C.monitor) ?? ms.FirstOrDefault(m => m.Primary) ?? ms[0]; Sc = mon.Scale;
        var ks = Store.C.keys; int n = ks.Count; Z = (int)Math.Round(Sizes[Store.C.size] * Sc); if (n * Z > mon.Work.W * .96) Z = (int)(mon.Work.W * .96 / n);
        if (down >= n) { down = -1; moving = false; ReleaseMouseCapture(); } if (hover >= n) hover = -1; // 누르는 중에 키캡이 줄어도 안전하게
        while (views.Count > n) { row.Children.Remove(views[views.Count - 1]); views.RemoveAt(views.Count - 1); }
        while (views.Count < n) { var v = new KeyView(); int i = views.Count; v.Invoke = () => { Tap(i); Launch(i); }; v.Bottom = () => Thump(i); views.Add(v); row.Children.Add(v); }
        for (int i = 0; i < n; i++) { views[i].Set(ks[i], Z, Sc, i > 0); Canvas.SetLeft(views[i], i * Z / Sc); Canvas.SetTop(views[i], 0); }
        KeyView.Tactile = Sound.Now.Tactile; warm.Stop(); warm.Start();
        catcher.Width = n * Z / Sc; Canvas.SetTop(catcher, (Art.Oy(Z) - .66 * Z) / Sc); catcher.Height = 1.15 * Z / Sc; layer.Shade.Set(n, Z, Sc); Place(); if (hover >= 0 && hover < n && !hush.IsEnabled) { int q = hover; hover = -1; Hover(q); }
    }
    // 눌리는 그림을 한가할 때 미리 만들어, 처음 누를 때도 끊기지 않게 한다
    void Ready(int k, int z)
    {
        if (z != Z) return; if (k >= views.Count * Art.Steps) { if (Ed == null) Art.Rest(); return; } int i = k / Art.Steps; Art.Key(Store.C.keys[i].color, i > 0, k % Art.Steps, Z); Dispatcher.BeginInvoke(new Action(() => Ready(k + 1, z)), DispatcherPriority.ApplicationIdle);
    }
    double Pan(int i) { return ((i + .5) / views.Count * 2 - 1) * .35; }
    void Thump(int i) { if (!SystemParameters.ClientAreaAnimation) return; for (int k = 0; k < views.Count; k++) if (k != i) views[k].Nudge(.024 * Math.Pow(.62, Math.Abs(k - i) - 1)); }
    // 손 없이 한 번 눌렀다 떼기
    void Tap(int i) { if (i >= views.Count) return; var v = views[i]; v.Press(true); Sound.Down(i, Pan(i)); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; t.Tick += (s, e) => { t.Stop(); v.Press(false); if (i < views.Count) Sound.Up(i, Pan(i)); }; t.Start(); }
    // 저장된 자리(화면 비율)를 실제 픽셀로 바꾼다
    void Place()
    {
        if (mon == null) return; var ms = Win.Monitors(); mon = ms.FirstOrDefault(m => m.Name == mon.Name) ?? mon; int n = views.Count, w = n * Z, h = Art.H(Z);
        double x = mon.Work.L + Store.C.cx * mon.Work.W - w / 2.0, base_ = mon.Work.B - Store.C.by * Sc; int oy = (int)Math.Round(base_ - .5 * Z); Put((int)Math.Round(x), oy - Art.Oy(Z));
    }
    void Put(int x, int y)
    {
        int w = views.Count * Z, h = Art.H(Z); x = Math.Max(mon.Work.L, Math.Min(mon.Work.R - w, x)); y = Math.Max(mon.Work.T, Math.Min(mon.Full.B - h, y)); box = new RECT { L = x, T = y, R = x + w, B = y + h };
        int up = Room(), lx = x - ShadeView.Left(Z), ly = y + Art.Oy(Z) - ShadeView.Top(Z) - up; Canvas.SetTop(layer.Shade, up / Sc);
        Win.SetWindowPos(hl, IntPtr.Zero, lx, ly, ShadeView.Left(Z) + w + ShadeView.Right(Z), ShadeView.High(Z) + up, 0x14); Win.SetWindowPos(hw, IntPtr.Zero, x, y, w, h, 0x14);
    }
    int Room() { return (int)Math.Round(40 * Sc); }
    public void Order()
    {
        bool top = Store.C.mode != 2; Topmost = layer.Topmost = top; IntPtr z = top ? new IntPtr(-1) : new IntPtr(1);
        if (top) { Win.SetWindowPos(hl, z, 0, 0, 0, 0, 0x13); Win.SetWindowPos(hw, z, 0, 0, 0, 0, 0x13); } else { Win.SetWindowPos(hw, new IntPtr(-2), 0, 0, 0, 0, 0x13); Win.SetWindowPos(hl, new IntPtr(-2), 0, 0, 0, 0, 0x13); Win.SetWindowPos(hw, z, 0, 0, 0, 0, 0x13); Win.SetWindowPos(hl, z, 0, 0, 0, 0, 0x13); }
    }
    // 보일지 숨을지 정한다. 발표처럼 화면을 꽉 채운 창 앞에는 나오지 않는다
    void Watch()
    {
        if (mon == null || down >= 0 || menu != null && menu.IsOpen || dropWhat != null) return; tick++; var now = DateTime.Now; bool want; int mode = Store.C.mode;
        if (mode == 2) want = true;
        else if (Win.FullScreenOn(mon)) { want = false; peek = false; }
        else if (mode == 1 || Ed != null || now < hold) want = true;
        else
        {
            if (tick % 3 == 0 || !shown && edge > 0) cover = Win.Covered(box, hw, hl); var c = Win.Cursor(); bool low = (box.T + box.B) / 2 > (mon.Full.T + mon.Full.B) / 2; int pad = (int)(24 * Sc);
            bool side = c.X > box.L - pad && c.X < box.R + pad, near = side && (low ? c.Y > box.T - pad / 2 && c.Y <= mon.Full.B : c.Y < box.B + pad / 2 && c.Y >= mon.Full.T);
            if (!cover) { want = true; peek = false; }
            else if (shown) { if (near) { peek = true; left = now; } want = peek && (now - left).TotalMilliseconds < 650; if (!want) peek = false; }
            else { edge = side && (low ? c.Y >= mon.Full.B - 2 : c.Y <= mon.Full.T + 1) ? edge + 1 : 0; want = edge >= 2; if (want) { peek = true; left = now; } }
        }
        if (want != shown) Appear(want);
    }
    void Appear(bool on)
    {
        shown = on; edge = 0; bool low = (box.T + box.B) / 2 > (mon.Full.T + mon.Full.B) / 2; double far = low ? 14 : -14; if (on) { if (!layer.IsVisible) layer.Show(); if (!IsVisible) Show(); Place(); Order(); } else { hush.Stop(); hover = -1; Say(null, 0, 0); }
        var ease = new CubicEase { EasingMode = on ? EasingMode.EaseOut : EasingMode.EaseIn }; var t = TimeSpan.FromMilliseconds(on ? 180 : 130);
        foreach (var c in new[] { row, layer.C })
        {
            var m = c.RenderTransform as TranslateTransform; if (m == null || m.IsFrozen) c.RenderTransform = m = new TranslateTransform(0, on ? far : 0); m.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(on ? 0 : far, t) { EasingFunction = ease });
            var f = new DoubleAnimation(on ? 1 : 0, t); if (c == row) f.Completed += (s, e) => { if (!shown) { Hide(); layer.Hide(); } }; c.BeginAnimation(OpacityProperty, f);
        }
    }
    public bool Shown { get { return shown; } }
    // 이미 켜져 있을 때 다시 실행하면 앞으로 나온다
    public void Bring() { Build(); if (!shown) Appear(true); Order(); if (Store.C.mode == 2) { Win.SetWindowPos(hl, new IntPtr(-1), 0, 0, 0, 0, 0x13); Win.SetWindowPos(hw, new IntPtr(-1), 0, 0, 0, 0, 0x13); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) }; t.Tick += (s, e) => { t.Stop(); Order(); }; t.Start(); } else if (Store.C.mode == 0) Hint(); }

    // 이름표
    void Say(string s, double cx, int hold)
    {
        if (s == null) { tagFor = null; layer.Lab.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(110))); return; }
        layer.Text.Text = s; layer.Text.InvalidateMeasure(); layer.Lab.InvalidateMeasure(); layer.C.InvalidateArrange(); layer.Lab.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); double w = layer.Lab.DesiredSize.Width, h = layer.Lab.DesiredSize.Height, all = (ShadeView.Left(Z) + views.Count * Z + ShadeView.Right(Z)) / Sc;
        double x = (ShadeView.Left(Z) + cx * Z) / Sc - w / 2, o = (Room() + ShadeView.Top(Z)) / Sc, y = o - .70 * Z / Sc - h - 5; if (box.T + Art.Oy(Z) - .70 * Z - (h + 8) * Sc < mon.Work.T) y = o + .5 * Z / Sc + 7;
        Canvas.SetLeft(layer.Lab, Math.Max(2, Math.Min(all - w - 2, x))); Canvas.SetTop(layer.Lab, y); if (tagFor != s) layer.Lab.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(130))); tagFor = s;
        hush.Stop(); if (hold > 0) { hush.Interval = TimeSpan.FromMilliseconds(hold); hush.Start(); }
    }
    int Hit(Point p) { int i = (int)Math.Floor(p.X * Sc / Z); return i < 0 || i >= views.Count || p.Y < 0 || p.Y > ActualHeight ? -1 : i; }
    void Hover(int i) { if (i >= 0) Sound.Warm(); if (i == hover) return; hover = i; if (hush.IsEnabled) return; if (i < 0) Say(null, 0, 0); else Say(Store.C.keys[i].name == "" ? "이름 없음" : Store.C.keys[i].name, i + .5, 0); }

    protected override void OnMouseLeave(MouseEventArgs e) { if (down < 0) Hover(-1); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        down = Hit(e.GetPosition(this)); if (down < 0) return; p0 = Win.Cursor(); b0 = box; moving = false; CaptureMouse(); views[down].Press(true); Sound.Down(down, Pan(down));
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = Hit(e.GetPosition(this)); if (down < 0 || down >= views.Count) { Hover(h); return; }
        var c = Win.Cursor();
        if (!moving) { if (Math.Abs(c.X - p0.X) + Math.Abs(c.Y - p0.Y) < 10 * Sc) { views[down].Press(h == down); return; } moving = true; views[down].Press(false); Say(null, 0, 0); hover = -1; }
        // 옮기기: 다른 화면으로 넘어가면 그 화면 기준으로 다시 놓는다
        var m = Win.Monitors().FirstOrDefault(q => c.X >= q.Full.L && c.X < q.Full.R && c.Y >= q.Full.T && c.Y < q.Full.B); int w = box.W;
        if (m != null && m.Name != mon.Name) { mon = m; Keep(c.X - (p0.X - b0.L), c.Y - (p0.Y - b0.T)); Build(); b0 = box; p0 = c; return; }
        int x = b0.L + c.X - p0.X, y = b0.T + c.Y - p0.Y, mid = mon.Work.L + mon.Work.W / 2; if (Math.Abs(x + w / 2 - mid) < 16 * Sc) x = mid - w / 2; int rest = (int)Math.Round(mon.Work.B - 10 * Sc - .5 * Z) - Art.Oy(Z); if (Math.Abs(y - rest) < 14 * Sc) y = rest; Put(x, y);
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (down < 0) return; int d = down; down = -1; ReleaseMouseCapture(); views[d].Press(false); if (moving) { Keep(box.L, box.T); Store.Save(); return; } Sound.Up(d, Pan(d)); if (Hit(e.GetPosition(this)) == d) Launch(d);
    }
    protected override void OnLostMouseCapture(MouseEventArgs e) { if (down >= 0) { views[down].Press(false); if (moving) { Keep(box.L, box.T); Store.Save(); } down = -1; } }
    void Keep(int x, int y) { Store.C.monitor = mon.Name; Store.C.cx = Math.Max(0, Math.Min(1, (x + box.W / 2.0 - mon.Work.L) / mon.Work.W)); Store.C.by = (mon.Work.B - (y + Art.Oy(Z) + .5 * Z)) / mon.Scale; }

    void Launch(int i)
    {
        if (i >= Store.C.keys.Count) return; var k = Store.C.keys[i]; if (k.open.Count == 0) { Edit(i); return; }
        var list = k.open.ToList(); var t = new Thread(() =>
        {
            for (int j = 0; j < list.Count; j++) { if (j > 0) Thread.Sleep(350); string bad = Shell.Open(list[j]); if (bad != null) Dispatcher.BeginInvoke(new Action(() => { Say("열 수 없어요: " + bad, i + .5, 3200); hover = -2; })); }
        }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }
    public void Edit(int i) { if (Ed == null) { Ed = new Editor(); Ed.Closed += (s, e) => { Ed = null; Shell.Trim(); Dispatcher.BeginInvoke(new Action(() => { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }), DispatcherPriority.ApplicationIdle); }; Ed.Show(); } Ed.Pick(i); if (Ed.WindowState == WindowState.Minimized) Ed.WindowState = WindowState.Normal; Ed.Activate(); }

    // 오른쪽 단추 차림표
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { int i = Hit(e.GetPosition(this)); if (i >= 0) ShowMenu(i); e.Handled = true; }
    public ContextMenu ShowMenu(int i)
    {
        Say(null, 0, 0); hover = -1; var m = new ContextMenu { FontFamily = Art.Font, Style = (Style)Application.Current.Resources["Menu"] };
        Func<string, Action, bool, MenuItem> A = (t, f, on) => { var x = new MenuItem { Header = t, IsChecked = on }; x.Click += (s, e) => f(); return x; };
        m.Items.Add(A("이 키캡 바꾸기", () => Edit(i), false));
        if (Store.C.keys.Count < Store.Max) m.Items.Add(A("옆에 키캡 더하기", () => { Store.Edit(c => c.keys.Insert(i + 1, new KeyCfg())); Edit(i + 1); }, false));
        if (Store.C.keys.Count > 1) m.Items.Add(A("이 키캡 빼기", () => Store.Edit(c => c.keys.RemoveAt(i)), false));
        if (Store.CanUndo) m.Items.Add(A("방금 바꾼 것 되돌리기", Store.Undo, false));
        m.Items.Add(new Separator());
        var z = new MenuItem { Header = "크기" }; string[] nm = { "작게", "보통", "크게" }; for (int k = 0; k < 3; k++) { int q = k; z.Items.Add(A(nm[k], () => { Store.C.size = q; Store.Save(); Store.Fire(); }, Store.C.size == k)); } m.Items.Add(z);
var v = new MenuItem { Header = "보이기" }; string[] vm = { "창이 덮으면 비켜 있기", "늘 맨 위에 두기", "바탕화면에만 두기" }; for (int k = 0; k < 3; k++) { int q = k; v.Items.Add(A(vm[k], () => { Store.C.mode = q; Store.Save(); Order(); if (q == 0) Hint(); }, Store.C.mode == k)); } m.Items.Add(v);
        // 소리는 메뉴를 닫지 않고 하나씩 눌러 들어 본다
        var so = new MenuItem { Header = "누르는 소리" }; var all = new List<MenuItem>(); Action<string> P = id => { Store.C.sound = id != ""; if (id != "") Store.C.voice = id; Store.Save(); KeyView.Tactile = Sound.Now.Tactile; foreach (var q in all) q.IsChecked = (string)q.Tag == id; if (id != "") Tap(i); };
        Action<string, string> S = (t, id) => { var x = A(t, () => P(id), id == (Store.C.sound ? Store.C.voice : "")); x.Tag = id; x.StaysOpenOnClick = true; all.Add(x); so.Items.Add(x); };
        S("끄기", ""); so.Items.Add(new Separator()); foreach (var q in Sound.All.Where(q => q.Switch)) S(q.Name, q.Id); so.Items.Add(new Separator()); foreach (var q in Sound.All.Where(q => !q.Switch)) S(q.Name, q.Id); so.Items.Add(new Separator());
        var vo = new MenuItem { Header = "소리 크기" }; var lv = new List<MenuItem>(); string[] ln = { "작게", "보통", "크게" }; for (int k = 0; k < 3; k++) { int q = k; var x = A(ln[k], () => { Store.C.volume = q; Store.Save(); for (int j = 0; j < 3; j++) lv[j].IsChecked = j == q; Tap(i); }, Store.C.volume == k); x.StaysOpenOnClick = true; lv.Add(x); vo.Items.Add(x); } so.Items.Add(vo); m.Items.Add(so);
        m.Items.Add(A("윈도우를 켤 때 같이 열기", () => Shell.AutoStart = !Shell.AutoStart, Shell.AutoStart));
        m.Items.Add(new Separator()); m.Items.Add(A("gomi dock 끄기", () => Application.Current.Shutdown(), false));
        Win.SetForegroundWindow(hw); m.PlacementTarget = this; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Top; m.HorizontalOffset = i * Z / Sc; m.VerticalOffset = 2; menu = m; m.IsOpen = true; return m;
    }

    // 프로그램이나 파일을 끌어다 놓기: 키캡 위면 바꾸고, 틈이면 새 키캡으로 넣는다
    int dropAt = -1; bool dropNew; Target dropWhat;
    protected override void OnDragEnter(DragEventArgs e) { dropWhat = Drops.Read(e.Data); OnDragOver(e); }
    protected override void OnDragOver(DragEventArgs e)
    {
        e.Handled = true; if (dropWhat == null) { e.Effects = DragDropEffects.None; return; } e.Effects = (e.AllowedEffects & DragDropEffects.Link) != 0 ? DragDropEffects.Link : DragDropEffects.Copy;
        double x = e.GetPosition(this).X * Sc / Z; int i = Math.Max(0, Math.Min(views.Count - 1, (int)Math.Floor(x))); double f = x - i; dropNew = (f < .16 || f > .84) && views.Count < Store.Max; dropAt = dropNew && f > .5 ? i + 1 : i;
        mark.Visibility = dropNew ? Visibility.Visible : Visibility.Collapsed; if (dropNew) { mark.Width = 3; mark.Height = .95 * Z / Sc; Canvas.SetTop(mark, .24 * Z / Sc); Canvas.SetLeft(mark, Math.Max(0, Math.Min(views.Count * Z / Sc - 3, dropAt * Z / Sc - 1.5))); }
        for (int k = 0; k < views.Count; k++) views[k].Press(!dropNew && k == dropAt); Say(dropNew ? "새 키캡으로 넣기: " + dropWhat.name : Store.C.keys[dropAt].name + "  →  " + dropWhat.name, dropNew ? dropAt : dropAt + .5, 0);
    }
    protected override void OnDragLeave(DragEventArgs e) { EndDrop(); }
    void EndDrop() { dropWhat = null; mark.Visibility = Visibility.Collapsed; foreach (var v in views) v.Press(false); Say(null, 0, 0); hover = -1; }
    protected override void OnDrop(DragEventArgs e) { e.Handled = true; var t = dropWhat; int i = dropAt; bool n = dropNew; EndDrop(); if (t != null && i >= 0) DropTo(t, i, n); }
    public void DropTo(Target t, int i, bool add) { Store.Edit(c => Drops.Apply(c, t, i, add)); if (Ed != null) Ed.Pick(i); Say(t.name, i + .5, 1600); }
}

public static class Drops
{
    public static Target Read(IDataObject d)
    {
        try
        {
            if (d.GetDataPresent(DataFormats.FileDrop)) { var f = d.GetData(DataFormats.FileDrop) as string[]; if (f != null && f.Length > 0) return Shell.FromPath(f[0]); }
            // 시작 메뉴나 앱 목록에서 끌어온 앱
            if (d.GetDataPresent("Shell IDList Array")) { var a = Pidl.App(d.GetData("Shell IDList Array") as MemoryStream); if (a != null) return a; }
            foreach (var n in new[] { "UniformResourceLocatorW", DataFormats.UnicodeText }) if (d.GetDataPresent(n)) { object o = d.GetData(n); var m = o as MemoryStream; string s = m != null ? System.Text.Encoding.Unicode.GetString(m.ToArray()).TrimEnd('\0') : o as string; if (s != null) { var t = Shell.FromUrl(s); if (t != null) return t; } }
        }
        catch (Exception) { }
        return null;
    }
    public static void Apply(Cfg c, Target t, int i, bool add)
    {
        if (add) { var k = new KeyCfg(); k.open.Add(t); Store.Fit(k, t); c.keys.Insert(Math.Min(i, c.keys.Count), k); return; }
        var q = c.keys[i]; q.open = new List<Target> { t }; Store.Fit(q, t);
    }
}

public static class Pidl
{
    [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern int SHGetNameFromIDList(IntPtr p, uint n, out IntPtr s);
    [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern IntPtr ILCombine(IntPtr a, IntPtr b);
    [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern void ILFree(IntPtr p);
    static string Name(IntPtr p, uint n) { IntPtr s; if (SHGetNameFromIDList(p, n, out s) != 0) return null; string r = System.Runtime.InteropServices.Marshal.PtrToStringUni(s); System.Runtime.InteropServices.Marshal.FreeCoTaskMem(s); return r; }
    public static Target App(MemoryStream m)
    {
        if (m == null) return null; var b = m.ToArray(); if (b.Length < 12 || BitConverter.ToInt32(b, 0) < 1) return null; var h = System.Runtime.InteropServices.GCHandle.Alloc(b, System.Runtime.InteropServices.GCHandleType.Pinned); IntPtr full = IntPtr.Zero;
        try
        {
            IntPtr z = h.AddrOfPinnedObject(); full = ILCombine(IntPtr.Add(z, BitConverter.ToInt32(b, 4)), IntPtr.Add(z, BitConverter.ToInt32(b, 8))); string id = Name(full, 0x80018001), n = Name(full, 0); if (string.IsNullOrEmpty(id) || n == null) return null;
            var a = Shell.Apps().FirstOrDefault(x => x.Id == id); return a == null ? null : new Target { kind = "app", value = a.Id, name = a.Name };
        }
        finally { if (full != IntPtr.Zero) ILFree(full); h.Free(); }
    }
}
