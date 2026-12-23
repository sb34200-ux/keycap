// 키캡 바꾸기 창
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

public class Editor : Window
{
    readonly Grid root; readonly List<KeyView> views = new List<KeyView>(); readonly ShadeView shade = new ShadeView(); readonly Button plus = new Button(); readonly Ellipse dot = new Ellipse();
    int at; int Z = 100; double x0, y0, Sc = 1; bool filling; int replace = -1; string typed; bool closed;
    T F<T>(string n) where T : class { return root.FindName(n) as T; }
    KeyCfg K { get { return Store.C.keys[at]; } }

    public Editor()
    {
        Title = "키캡 바꾸기"; Width = 900; Height = 700; MinWidth = 800; MinHeight = 660; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = Art.Font; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        Icon = BitmapFrame.Create(Art.Res("app.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        using (var s = Art.Res("editor.xaml")) root = (Grid)XamlReader.Load(s); Content = root; Foreground = (Brush)FindResource("Ink");
        var c = F<Canvas>("Keys"); c.Children.Add(shade);
        dot.Width = dot.Height = 7; dot.Fill = (Brush)FindResource("Sage"); c.Children.Add(dot);
        plus.Style = (Style)FindResource("Btn"); plus.Content = new TextBlock { Text = "+", FontSize = 24, FontWeight = FontWeights.Medium, Margin = new Thickness(0, -4, 0, 0) }; plus.Padding = new Thickness(0); plus.Background = new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)); plus.BorderBrush = new SolidColorBrush(Color.FromRgb(0xA8, 0x99, 0x87)); plus.ToolTip = "키캡 더하기"; AutomationProperties.SetName(plus, "키캡 더하기"); c.Children.Add(plus);
        plus.Click += (s, e) => { Store.Edit(q => q.keys.Add(new KeyCfg())); Pick(Store.C.keys.Count - 1); Choose(0); };

        for (int i = 0; i < Store.Colors.Length; i++) { string id = Store.Colors[i]; var r = new RadioButton { Style = (Style)FindResource("Swatch"), Background = (Brush)new BrushConverter().ConvertFromString(Store.ColorHex[i]), ToolTip = Store.ColorNames[i], Tag = id, GroupName = "color", Margin = new Thickness(0, 0, 4, 0) }; AutomationProperties.SetName(r, Store.ColorNames[i]); r.Checked += (s, e) => { if (!filling) Store.Edit(q => q.keys[at].color = id); }; F<WrapPanel>("Colors").Children.Add(r); }
        mine = new RadioButton { Style = (Style)FindResource("SwatchMine"), ToolTip = "직접 고르기", Tag = "", GroupName = "color" }; AutomationProperties.SetName(mine, "색 직접 고르기"); mine.Click += (s, e) => OpenPicker(); F<WrapPanel>("Colors").Children.Add(mine);
        foreach (var ic in Art.Icons) { string id = ic.Id; var p = new System.Windows.Shapes.Path { Data = ic.Shape, Stroke = Foreground, StrokeThickness = 1.75, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Width = 24, Height = 24 }; var r = new RadioButton { Style = (Style)FindResource("Tile"), Content = p, ToolTip = ic.Name, Tag = id, GroupName = "icon" }; AutomationProperties.SetName(r, ic.Name); r.Checked += (s, e) => { if (!filling) Store.Edit(q => { q.keys[at].look = "line"; q.keys[at].icon = id; }); }; F<WrapPanel>("Icons").Children.Add(r); }
        Look("LookApp", "app"); Look("LookLine", "line"); Look("LookText", "text"); Look("LookImage", "image");
        Typing(F<TextBox>("NameBox"), "name", (k, s) => k.name = s); Typing(F<TextBox>("TextBox"), "text", (k, s) => { k.text = s; k.look = "text"; });
        F<Button>("PickImage").Click += (s, e) => PickImage(); F<Button>("More").Click += (s, e) => Choose(-1); F<Button>("Done").Click += (s, e) => Close(); F<Button>("UndoBtn").Click += (s, e) => { typed = null; Store.Undo(); };
        F<Button>("Remove").Click += (s, e) => { if (Store.C.keys.Count > 1) { int i = at; at = Math.Max(0, at - 1); Store.Edit(q => q.keys.RemoveAt(i)); } };
        F<Button>("Back").Click += (s, e) => Choose(-2); F<TextBox>("Find").TextChanged += (s, e) => Filter();
        F<TextBox>("Find").KeyDown += (s, e) => { if (e.Key == Key.Enter) { var site = F<Button>("Site"); if (site.Visibility == Visibility.Visible) { Take((Target)site.Tag); return; } var b = F<System.Windows.Controls.Primitives.UniformGrid>("Apps").Children.OfType<Button>().FirstOrDefault(q => q.Visibility == Visibility.Visible); if (b != null) Take((Target)b.Tag); } };
        F<Button>("Site").Click += (s, e) => Take((Target)F<Button>("Site").Tag);
        F<Button>("PickFile").Click += (s, e) => { var d = new Microsoft.Win32.OpenFileDialog { Title = "키캡에 넣을 파일 고르기", Filter = "모든 파일|*.*", DereferenceLinks = false }; if (d.ShowDialog(this) == true) Take(Shell.FromPath(d.FileName)); };
        F<Button>("PickDir").Click += (s, e) => { string d = Shell.PickFolder(new WindowInteropHelper(this).Handle); if (d != null) Take(Shell.FromPath(d)); };
        KeyDown += (s, e) => { if (e.Key == Key.Escape) { if (F<Grid>("Chooser").Visibility == Visibility.Visible) Choose(-2); else Close(); e.Handled = true; } else if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control && !(Keyboard.FocusedElement is TextBox)) { Store.Undo(); e.Handled = true; } };
        var st = F<Grid>("Stage"); st.SizeChanged += (s, e) => Arrange(false); st.MouseLeftButtonDown += StageDown; st.MouseMove += StageMove; st.MouseLeftButtonUp += StageUp; st.LostMouseCapture += (s, e) => { if (drag >= 0) { drag = -1; Arrange(true); } };
        st.DragOver += (s, e) => { e.Handled = true; int i = Hit(e.GetPosition(st)); e.Effects = Drops.Read(e.Data) == null ? DragDropEffects.None : (e.AllowedEffects & DragDropEffects.Link) != 0 ? DragDropEffects.Link : DragDropEffects.Copy; for (int k = 0; k < views.Count; k++) views[k].Press(k == i); };
        st.DragLeave += (s, e) => { foreach (var v in views) v.Press(false); };
        st.Drop += (s, e) => { e.Handled = true; foreach (var v in views) v.Press(false); var t = Drops.Read(e.Data); if (t == null) return; int i = Hit(e.GetPosition(st)); bool add = i < 0; if (add && Store.C.keys.Count >= Store.Max) return; if (add) i = Store.C.keys.Count; Store.Edit(q => Drops.Apply(q, t, i, add)); Pick(i); };
        Store.Changed += Refresh; Closing += (s, e) => { if (pop != null) pop.IsOpen = false; }; Closed += (s, e) => { closed = true; Store.Changed -= Refresh; };
        SourceInitialized += (s, e) => { Win.Caption(new WindowInteropHelper(this).Handle, Color.FromRgb(0xEC, 0xE1, 0xD2)); Sc = VisualTreeHelper.GetDpi(this).DpiScaleX; };
        DpiChanged += (s, e) => { Sc = e.NewDpi.DpiScaleX; Arrange(false); };
    }

    // 색 직접 고르기: 네모에서 진하기와 밝기, 아래 띠에서 색을 고른다
    RadioButton mine; System.Windows.Controls.Primitives.Popup pop; Border field; Canvas fieldC, barC; Ellipse fieldT, barT; TextBox code; double cH = 180, cS = .3, cV = .8; const double FW = 236, FH = 132;
    static Color Hsv(double h, double s, double v) { Func<double, byte> F = n => { double k = (n + h / 60) % 6; return (byte)Math.Round(255 * (v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)))); }; return Color.FromRgb(F(5), F(3), F(1)); }
    static void ToHsv(Color c, ref double h, ref double s, ref double v) { double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, x = Math.Max(r, Math.Max(g, b)), n = Math.Min(r, Math.Min(g, b)), d = x - n; v = x; s = x == 0 ? 0 : d / x; if (d > 0) h = 60 * (x == r ? ((g - b) / d + 6) % 6 : x == g ? (b - r) / d + 2 : (r - g) / d + 4); }
    static Ellipse Knob() { return new Ellipse { Width = 18, Height = 18, Stroke = Brushes.White, StrokeThickness = 3, IsHitTestVisible = false, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = .45 } }; }
    public void OpenPicker()
    {
        if (pop == null)
        {
            fieldC = new Canvas { Width = FW, Height = FH, Cursor = Cursors.Cross }; field = new Border { CornerRadius = new CornerRadius(8), Child = new Border { CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0), Child = new Border { CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90), Child = fieldC } } }; fieldC.Background = Brushes.Transparent; fieldT = Knob(); fieldC.Children.Add(fieldT);
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; for (int i = 0; i <= 12; i++) g.GradientStops.Add(new GradientStop(Hsv(i * 30 % 360, .72, .92), i / 12.0)); barC = new Canvas { Width = FW, Height = 18, Background = Brushes.Transparent, Cursor = Cursors.Hand }; barT = Knob(); barC.Children.Add(barT); var bar = new Border { CornerRadius = new CornerRadius(9), Background = g, Child = barC, Margin = new Thickness(0, 14, 0, 14) };
            code = new TextBox { Style = (Style)FindResource("Box"), MaxLength = 7, Tag = "#A9D3C8", Height = 36, FontSize = 14 }; AutomationProperties.SetName(code, "색 번호"); code.TextChanged += (s, e) => { string t = code.Text.Trim(); if (t.Length == 6 && t[0] != '#') t = "#" + t; if (filling || !Store.Mine(t)) return; ToHsv(Art.Of(t), ref cH, ref cS, ref cV); Knobs(); Paint(t.ToUpperInvariant()); Store.Save(); };
            Slide(fieldC, p => { cS = Math.Max(0, Math.Min(1, p.X / FW)); cV = 1 - Math.Max(0, Math.Min(1, p.Y / FH)); }); Slide(barC, p => cH = Math.Max(0, Math.Min(359.9, p.X / FW * 360)));
            var box = new StackPanel { Width = FW }; box.Children.Add(field); box.Children.Add(bar); box.Children.Add(code);
            pop = new System.Windows.Controls.Primitives.Popup { AllowsTransparency = true, StaysOpen = false, Placement = System.Windows.Controls.Primitives.PlacementMode.Top, PlacementTarget = mine, HorizontalOffset = -FW + 12, Child = new Border { Margin = new Thickness(14), Padding = new Thickness(14), CornerRadius = new CornerRadius(12), Background = (Brush)FindResource("Card"), BorderBrush = (Brush)FindResource("Line"), BorderThickness = new Thickness(1), Child = box, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Direction = 270, Opacity = .22, Color = Color.FromRgb(0x1E, 0x18, 0x12) } } };
            System.Windows.Documents.TextElement.SetFontFamily(box, Art.Font); pop.Closed += (s, e) => { typed = null; if (!closed) Refresh(); };
        }
        ToHsv(Art.Of(K.color), ref cH, ref cS, ref cV); Knobs(); filling = true; code.Text = Store.Hex(K.color); filling = false; pop.IsOpen = true;
    }
    void Slide(Canvas c, Action<Point> f)
    {
        Action<Point> G = p => { f(p); Knobs(); var q = Hsv(cH, cS, cV); string h = "#" + q.R.ToString("X2") + q.G.ToString("X2") + q.B.ToString("X2"); filling = true; code.Text = h; filling = false; Paint(h); };
        c.MouseLeftButtonDown += (s, e) => { c.CaptureMouse(); G(e.GetPosition(c)); e.Handled = true; }; c.MouseMove += (s, e) => { if (c.IsMouseCaptured) G(e.GetPosition(c)); }; c.MouseLeftButtonUp += (s, e) => { c.ReleaseMouseCapture(); Store.Save(); };
    }
    void Knobs() { field.Background = new SolidColorBrush(Hsv(cH, 1, 1)); fieldT.Fill = new SolidColorBrush(Hsv(cH, cS, cV)); barT.Fill = new SolidColorBrush(Hsv(cH, .72, .92)); Canvas.SetLeft(fieldT, cS * FW - 9); Canvas.SetTop(fieldT, (1 - cV) * FH - 9); Canvas.SetLeft(barT, Math.Max(-1, Math.Min(FW - 17, cH / 360 * FW - 9))); Canvas.SetTop(barT, 0); }
    // 끄는 동안의 색은 되돌리기 한 번으로 묶는다
    void Paint(string h) { if (typed != "color" + at) { typed = "color" + at; Store.Edit(q => q.keys[at].color = h); } else { K.color = h; Store.Fire(); } }

    void Look(string n, string id) { var r = F<RadioButton>(n); r.GroupName = "look"; r.Checked += (s, e) => { if (filling) return; if (id == "image" && K.image == "") { Panes("image"); return; } if (id == "text" && K.text == "") { Panes("text"); F<TextBox>("TextBox").Focus(); return; } if (id == "line" && K.icon == "") { Panes("line"); return; } Store.Edit(q => q.keys[at].look = id); }; }
    // 글자를 치는 동안은 되돌리기 한 번으로 묶는다
    void Typing(TextBox b, string id, Action<KeyCfg, string> f) { b.TextChanged += (s, e) => { if (filling) return; if (typed != id + at) { typed = id + at; Store.Edit(q => f(q.keys[at], b.Text)); } else { f(K, b.Text); Store.Save(); Store.Fire(); } }; b.LostFocus += (s, e) => typed = null; }

    public void Pick(int i) { if (closed) return; at = Math.Max(0, Math.Min(Store.C.keys.Count - 1, i)); typed = null; Choose(-2); Refresh(); }
    void Refresh()
    {
        at = Math.Max(0, Math.Min(Store.C.keys.Count - 1, at)); filling = true; var k = K;
        var nb = F<TextBox>("NameBox"); if (nb.Text != k.name) nb.Text = k.name; var tb = F<TextBox>("TextBox"); if (tb.Text != k.text) tb.Text = k.text;
        foreach (RadioButton r in F<WrapPanel>("Colors").Children) if (r != mine) r.IsChecked = (string)r.Tag == k.color; bool my = Store.Mine(k.color); mine.IsChecked = my; mine.Background = my ? new SolidColorBrush(Art.Of(k.color)) : (Brush)FindResource("Card"); var dr = Line("palette", 17); ((System.Windows.Shapes.Path)((Viewbox)dr).Child).Stroke = my ? new SolidColorBrush(Art.Ink(k.color)) : Foreground; mine.Content = dr; foreach (RadioButton r in F<WrapPanel>("Icons").Children) r.IsChecked = k.look == "line" && (string)r.Tag == k.icon;
        F<TextBlock>("ImageName").Text = k.image == "" ? "네모난 사진이 가장 잘 어울려요" : System.IO.Path.GetFileName(k.image);
        F<TextBlock>("PaneApp").Text = k.open.Count == 0 ? "먼저 왼쪽에서 열 것을 골라 주세요." : k.open[0].kind == "url" ? "사이트는 가져올 아이콘이 없어서 선 그림이나 글자가 잘 어울려요." : "프로그램이나 파일이 원래 쓰는 아이콘을 그대로 새깁니다.";
        Panes(k.look); FillOpens(); F<Button>("UndoBtn").IsEnabled = Store.CanUndo; F<Button>("Remove").IsEnabled = Store.C.keys.Count > 1; filling = false; if (drag < 0) Arrange(false);
    }
    void Panes(string l)
    {
        bool was = filling; filling = true; F<RadioButton>("LookApp").IsChecked = l == "app"; F<RadioButton>("LookLine").IsChecked = l == "line"; F<RadioButton>("LookText").IsChecked = l == "text"; F<RadioButton>("LookImage").IsChecked = l == "image"; filling = was;
        Func<bool, Visibility> V = b => b ? Visibility.Visible : Visibility.Collapsed; F<TextBlock>("PaneApp").Visibility = V(l == "app"); F<ScrollViewer>("PaneLine").Visibility = V(l == "line"); F<StackPanel>("PaneText").Visibility = V(l == "text"); F<StackPanel>("PaneImage").Visibility = V(l == "image");
    }
    static FrameworkElement Mini(Target t, double size)
    {
        var i = Shell.Icon(t); if (i != null) { var m = new Image { Source = i, Width = size, Height = size, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(m, BitmapScalingMode.HighQuality); return m; }
        return Line("globe", size);
    }
    static FrameworkElement Line(string id, double size) { return new Viewbox { Width = size, Height = size, Child = new System.Windows.Shapes.Path { Data = Art.Icons.First(q => q.Id == id).Shape, Stroke = (Brush)Application.Current.Resources["Ink"], StrokeThickness = 1.75, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Width = 24, Height = 24 } }; }
    static string Where(Target t) { if (t.kind == "app") return "설치된 프로그램"; if (t.kind == "url") return t.value.StartsWith("ms-settings") ? "윈도우 설정" : t.value; return t.value; }

    void FillOpens()
    {
        var p = F<StackPanel>("Opens"); p.Children.Clear(); var k = K; F<Button>("More").Visibility = k.open.Count > 0 && k.open.Count < 6 ? Visibility.Visible : Visibility.Collapsed;
        if (k.open.Count == 0) { var b = new Button { Style = (Style)FindResource("Main"), Content = "열 것 고르기", HorizontalAlignment = HorizontalAlignment.Left, Height = 42 }; b.Click += (s, e) => Choose(0); p.Children.Add(b); p.Children.Add(new TextBlock { Text = "바탕화면이나 폴더에서 끌어다 키캡 위에 놓아도 돼요.", FontSize = 13.5, Foreground = (Brush)FindResource("Soft"), Margin = new Thickness(2, 12, 0, 0), TextWrapping = TextWrapping.Wrap }); return; }
        for (int i = 0; i < k.open.Count; i++)
        {
            int q = i; var t = k.open[i]; var d = new DockPanel { Margin = new Thickness(0, 0, 0, 8), Height = 46 };
            var ch = new Button { Style = (Style)FindResource("Btn"), Content = "바꾸기" }; AutomationProperties.SetName(ch, t.name + " 바꾸기"); ch.Click += (s, e) => Choose(q); DockPanel.SetDock(ch, Dock2.Right);
            if (k.open.Count > 1) { var x = new Button { Style = (Style)FindResource("Quiet"), Content = "빼기", Margin = new Thickness(2, 0, -10, 0) }; AutomationProperties.SetName(x, t.name + " 빼기"); x.Click += (s, e) => Store.Edit(c => c.keys[at].open.RemoveAt(q)); DockPanel.SetDock(x, Dock2.Right); d.Children.Add(x); }
            d.Children.Add(ch); var ic = Mini(t, 30); ic.Margin = new Thickness(0, 0, 13, 0); ic.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(ic);
            var s2 = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) }; s2.Children.Add(new TextBlock { Text = t.name, FontSize = 15.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis }); s2.Children.Add(new TextBlock { Text = Where(t), FontSize = 12.5, Foreground = (Brush)FindResource("Soft"), TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = Where(t), Margin = new Thickness(0, 2, 0, 0) }); d.Children.Add(s2); p.Children.Add(d);
        }
    }
    static class Dock2 { public const System.Windows.Controls.Dock Right = System.Windows.Controls.Dock.Right; }

    // 열 것 고르기: i>=0 그 자리를 바꾸기, -1 더하기, -2 닫기
    bool listed;
    public void Choose(int i)
    {
        var c = F<Grid>("Chooser"); if (i == -2) { c.Visibility = Visibility.Collapsed; return; }
        replace = i; c.Visibility = Visibility.Visible; var f = F<TextBox>("Find"); f.Text = ""; if (!listed) { listed = true; F<TextBlock>("None").Text = "프로그램을 찾고 있어요"; LoadApps(); } else Filter(); F<ScrollViewer>("ListScroll").ScrollToTop(); Dispatcher.BeginInvoke(new Action(() => f.Focus()), DispatcherPriority.Input);
    }
    void LoadApps()
    {
        var t = new Thread(() =>
        {
            var l = Shell.Apps(); Dispatcher.BeginInvoke(new Action(() =>
            {
                var g = F<System.Windows.Controls.Primitives.UniformGrid>("Apps"); foreach (var a in l)
                {
                    var tg = new Target { kind = "app", value = a.Id, name = a.Name }; var s = new DockPanel(); s.Children.Add(new Border { Width = 28, Height = 28, Margin = new Thickness(0, 0, 11, 0) }); s.Children.Add(new TextBlock { Text = a.Name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
                    var b = new Button { Style = (Style)FindResource("Quiet"), Foreground = (Brush)FindResource("Ink"), Height = 46, HorizontalContentAlignment = HorizontalAlignment.Left, Content = s, Tag = tg, ToolTip = a.Name.Length > 18 ? a.Name : null }; AutomationProperties.SetName(b, a.Name); b.Click += (o, e) => Take((Target)b.Tag); g.Children.Add(b);
                }
                Filter(); var n = new Thread(() => { for (int i = 0; i < l.Count && !closed; i++) { var im = Shell.Icon(new Target { kind = "app", value = l[i].Id }); int q = i; if (im != null) Dispatcher.BeginInvoke(new Action(() => { var m = new Image { Source = im, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(m, BitmapScalingMode.HighQuality); ((Border)((DockPanel)((Button)g.Children[q]).Content).Children[0]).Child = m; }), DispatcherPriority.Background); } }); n.SetApartmentState(ApartmentState.STA); n.IsBackground = true; n.Start();
            }));
        }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }
    void Filter()
    {
        string s = F<TextBox>("Find").Text.Trim(); var site = F<Button>("Site"); var u = Shell.FromUrl(s); site.Visibility = u != null ? Visibility.Visible : Visibility.Collapsed; if (u != null) { site.Tag = u; var d = new DockPanel(); var g = Line("globe", 26); g.Margin = new Thickness(1, 0, 12, 0); d.Children.Add(g); d.Children.Add(new TextBlock { Text = "사이트 넣기: " + u.value, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }); site.Content = d; AutomationProperties.SetName(site, "사이트 넣기: " + u.value); }
        int n = 0, all = 0; string bare = s.Replace(" ", ""); foreach (Button b in F<System.Windows.Controls.Primitives.UniformGrid>("Apps").Children) { all++; bool ok = bare == "" || ((Target)b.Tag).name.Replace(" ", "").IndexOf(bare, StringComparison.CurrentCultureIgnoreCase) >= 0; b.Visibility = ok ? Visibility.Visible : Visibility.Collapsed; if (ok) n++; }
        var no = F<TextBlock>("None"); no.Visibility = n == 0 && u == null ? Visibility.Visible : Visibility.Collapsed; if (all > 0) no.Text = "‘" + s + "’ 이름의 프로그램이 없어요. 파일 고르기로 직접 찾거나, 사이트라면 naver.com처럼 주소를 적어 주세요.";
    }
    public void Take(Target t)
    {
        if (t == null) return; int r = replace; Choose(-2); Store.Edit(c => { var k = c.keys[at]; if (r < 0) { k.open.Add(t); return; } if (r < k.open.Count) k.open[r] = t; else k.open.Add(t); if (r == 0) Store.Fit(k, t); });
    }
    void PickImage() { var d = new Microsoft.Win32.OpenFileDialog { Title = "키캡에 새길 사진 고르기", Filter = "사진|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.tif;*.tiff" }; if (d.ShowDialog(this) == true) SetImage(d.FileName); }
    // 원본이 옮겨져도 그대로 보이도록 설정 옆에 복사해 둔다
    public void SetImage(string f)
    {
        string to = f; try { string dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Store.FilePath), "키캡 사진"); Directory.CreateDirectory(dir); to = System.IO.Path.Combine(dir, System.IO.Path.GetFileNameWithoutExtension(f) + " " + DateTime.Now.ToString("MMdd HHmmss") + System.IO.Path.GetExtension(f)); File.Copy(f, to); } catch (Exception) { to = f; }
        Store.Edit(c => { c.keys[at].image = to; c.keys[at].look = "image"; });
    }

    // 위쪽 키캡 줄
    int drag = -1; double grab, dx; bool moved; Point from;
    void Arrange(bool ease)
    {
        var st = F<Grid>("Stage"); if (st.ActualWidth < 10) return; var c = F<Canvas>("Keys"); int n = Store.C.keys.Count; double room = st.ActualWidth - 70; bool more = n < Store.Max;
        Z = (int)Math.Round(Math.Min(88, room / (n + (more ? .95 : 0))) * Sc); double w = (n * Z) / Sc, tot = w + (more ? .82 * Z / Sc : 0); x0 = Math.Round((st.ActualWidth - tot) / 2 * Sc) / Sc; y0 = Math.Round((112 - .74 * Z / Sc + .10 * Z / Sc) * Sc) / Sc;
        while (views.Count > n) { c.Children.Remove(views[views.Count - 1]); views.RemoveAt(views.Count - 1); }
        while (views.Count < n) { var v = new KeyView { Cursor = Cursors.Hand, Focusable = true, FocusVisualStyle = (Style)FindResource("Ring") }; int i = views.Count; v.Invoke = () => Pick(i); v.KeyDown += (s, e) => { int me = views.IndexOf((KeyView)s); if (e.Key == Key.Enter || e.Key == Key.Space) { Pick(me); e.Handled = true; } else if (e.Key == Key.Left && me > 0) { views[me - 1].Focus(); e.Handled = true; } else if (e.Key == Key.Right && me < views.Count - 1) { views[me + 1].Focus(); e.Handled = true; } }; views.Add(v); c.Children.Add(v); }
        shade.Set(n, Z, Sc); Canvas.SetLeft(shade, x0 - ShadeView.Left(Z) / Sc); Canvas.SetTop(shade, y0 + (Art.Oy(Z) - ShadeView.Top(Z)) / Sc);
        for (int i = 0; i < n; i++) { views[i].Set(Store.C.keys[i], Z, Sc, i > 0); if (i != drag) Slide(views[i], x0 + i * Z / Sc, ease); Canvas.SetTop(views[i], y0); Panel.SetZIndex(views[i], i == drag ? 5 : 1); }
        plus.Visibility = more ? Visibility.Visible : Visibility.Collapsed; double ps = Math.Min(46, .6 * Z / Sc); plus.Width = plus.Height = ps; Canvas.SetLeft(plus, x0 + w + .22 * Z / Sc); Canvas.SetTop(plus, y0 + (Art.Oy(Z) - .10 * Z) / Sc - ps / 2);
        Canvas.SetTop(dot, y0 + (Art.Oy(Z) + .5 * Z) / Sc + 10); Slide(dot, x0 + (at + .5) * Z / Sc - 3.5, ease); Panel.SetZIndex(dot, 6);
    }
    static void Slide(UIElement e, double x, bool ease)
    {
        double o = Canvas.GetLeft(e); if (!ease || double.IsNaN(o) || Math.Abs(o - x) < .5) { e.BeginAnimation(Canvas.LeftProperty, null); Canvas.SetLeft(e, x); return; }
        var a = new DoubleAnimation(o, x, TimeSpan.FromMilliseconds(170)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop }; Canvas.SetLeft(e, x); e.BeginAnimation(Canvas.LeftProperty, a);
    }
    int Hit(Point p) { int i = (int)Math.Floor((p.X - x0) * Sc / Z); double y = (p.Y - y0) * Sc; return i < 0 || i >= views.Count || y < 0 || y > Art.H(Z) ? -1 : i; }
    void StageDown(object s, MouseButtonEventArgs e) { var p = e.GetPosition((IInputElement)s); int i = Hit(p); if (i < 0 || e.OriginalSource is Button) return; Pick(i); drag = i; from = p; moved = false; grab = p.X - (x0 + i * Z / Sc); views[i].Press(true); views[i].Focus(); ((UIElement)s).CaptureMouse(); }
    void StageMove(object s, MouseEventArgs e)
    {
        if (drag < 0) return; var p = e.GetPosition((IInputElement)s); if (!moved) { if (Math.Abs(p.X - from.X) < 6) return; moved = true; views[drag].Press(false); }
        dx = Math.Max(x0 - 20, Math.Min(x0 + (views.Count - 1) * Z / Sc + 20, p.X - grab)); views[drag].BeginAnimation(Canvas.LeftProperty, null); Canvas.SetLeft(views[drag], dx); int to = Math.Max(0, Math.Min(views.Count - 1, (int)Math.Round((dx - x0) * Sc / Z)));
        if (to != drag) MoveKey(to);
    }
    int home = -1;
    void MoveKey(int to)
    {
        int f = drag; if (home < 0) home = f; var v = views[f]; views.RemoveAt(f); views.Insert(to, v); drag = to; at = to; Action<Cfg> m = c => { var k = c.keys[f]; c.keys.RemoveAt(f); c.keys.Insert(to, k); };
        for (int i = 0; i < views.Count; i++) { int q = i; views[i].Invoke = () => Pick(q); }
        if (!shifting) { shifting = true; Store.Edit(m); } else { m(Store.C); Store.Save(); Store.Fire(); } Arrange(true);
    }
    bool shifting;
    void StageUp(object s, MouseButtonEventArgs e) { if (drag < 0) return; views[drag].Press(false); drag = -1; shifting = false; home = -1; ((UIElement)s).ReleaseMouseCapture(); Arrange(true); }
}
