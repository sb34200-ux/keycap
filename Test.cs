// 검사용. 완성본에는 들어가지 않는다
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public static class Test
{
    static string dir; static StreamWriter log; static Dock D { get { return Program.D; } }
    static void Say(string s) { log.WriteLine(s); log.Flush(); }
    static void Check(string n, bool ok, object v) { Say((ok ? "통과  " : "실패  ") + n + "  " + v); }
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int op);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr d, int w, int h); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr o);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    static void Png(BitmapSource b, string n) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var f = File.Create(Path.Combine(dir, n))) e.Save(f); }
    // 독이 있는 자리만 찍는다
    static RECT Box(Window w) { RECT r; GetWindowRect(new WindowInteropHelper(w).Handle, out r); return r; }
    static void Snap(string n) { var r = Box(D); int x = r.L - 110, y = r.T - 110, w = r.W + 330, h = r.H + 190; IntPtr s = GetDC(IntPtr.Zero), d = CreateCompatibleDC(s), b = CreateCompatibleBitmap(s, w, h), o = SelectObject(d, b); BitBlt(d, 0, 0, w, h, s, x, y, 0x40CC0020); SelectObject(d, o); Png(Imaging.CreateBitmapSourceFromHBitmap(b, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), n); DeleteObject(b); DeleteDC(d); ReleaseDC(IntPtr.Zero, s); }
    static void Shot(Window w, string n) { var c = (FrameworkElement)w.Content; w.UpdateLayout(); double k = 1.75; var t = new RenderTargetBitmap((int)(c.ActualWidth * k), (int)(c.ActualHeight * k), 96 * k, 96 * k, PixelFormats.Pbgra32); t.Render(c); Png(t, n); }
    static void Mouse(int m, int i, double fy) { var r = Box(D); int z = r.W / Store.C.keys.Count, x = i * z + z / 2, y = (int)(r.H * fy); PostMessage(new WindowInteropHelper(D).Handle, m, (IntPtr)(m == 0x201 ? 1 : 0), (IntPtr)(y << 16 | x)); }
    static Target Mark(string n) { string f = Path.Combine(dir, n + ".cmd"); File.WriteAllText(f, "@echo off\r\necho ok> \"" + Path.Combine(dir, n + ".txt") + "\"\r\n"); return new Target { kind = "path", value = f, name = n }; }
    // 검사 도중 사용자가 움직인 진짜 마우스는 무시한다
    [StructLayout(LayoutKind.Sequential)] struct SRC { public int device, origin; } [DllImport("user32.dll")] static extern bool GetCurrentInputMessageSource(out SRC s); static int skipped, left;
    static IntPtr OnlyMine(IntPtr h, int m, IntPtr w, IntPtr l, ref bool done) { if (m == 0x2A3) { left++; done = true; return IntPtr.Zero; } SRC s; if (m >= 0x200 && m <= 0x20E && GetCurrentInputMessageSource(out s) && s.origin != 0) { skipped++; done = true; } return IntPtr.Zero; }
    // WPF는 진짜 마우스가 창 위에 있을 때만 누름을 받는다. 그래서 독을 지금 마우스 자리로 옮긴다
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    static bool Under(int i) { POINT p; GetCursorPos(out p); var m = Win.Monitors().First(x => x.Primary); var r = Box(D); int z = r.W / Store.C.keys.Count; double x0 = p.X - (i + .5) * z, y0 = p.Y - .4 * r.H; Store.C.cx = (x0 + r.W / 2.0 - m.Work.L) / m.Work.W; Store.C.by = (m.Work.B - (y0 + Art.Oy(z) + .5 * z)) / m.Scale; Store.Fire(); bool ok = WindowFromPoint(p) == new WindowInteropHelper(D).Handle; Say("     마우스 " + p.X + "," + p.Y + " 아래로 독을 옮김 " + ok); return ok; }
    static void Home() { Store.C.cx = .5; Store.C.by = 10; Store.Fire(); }
    static bool Ran(string n) { return File.Exists(Path.Combine(dir, n + ".txt")); }

    // 윈도우가 창에 끌어다 놓기를 알려 줄 때 쓰는 통로를 그대로 부른다
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h, string n);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string n, IntPtr b, out IntPtr p, uint f, out uint o);
    [DllImport("shell32.dll")] static extern IntPtr ILFindLastID(IntPtr p); [DllImport("shell32.dll")] static extern IntPtr ILClone(IntPtr p); [DllImport("shell32.dll")] static extern bool ILRemoveLastID(IntPtr p);
    [DllImport("shell32.dll")] static extern int SHCreateDataObject(IntPtr dir, uint n, IntPtr[] c, IntPtr inner, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out object o);
    static object FromShell(string name) { IntPtr p; uint o; if (SHParseDisplayName(name, IntPtr.Zero, out p, 0, out o) != 0) return null; IntPtr dir = ILClone(p); ILRemoveLastID(dir); Guid g = new Guid("0000010e-0000-0000-C000-000000000046"); object d; return SHCreateDataObject(dir, 1, new[] { ILFindLastID(p) }, IntPtr.Zero, ref g, out d) == 0 ? d : null; }
    static async Task Drag(Window w, object data, int x, int y, string pic)
    {
        object t = Marshal.GetObjectForIUnknown(GetProp(new WindowInteropHelper(w).Handle, "OleDropTargetInterface")); var it = t.GetType().GetInterfaces().First(q => q.Name == "IOleDropTarget"); long pt = ((long)y << 32) | (uint)x;
        Action<string, object[]> Do = (n, a) => it.GetMethod(n).Invoke(t, a); Do("OleDragEnter", new object[] { data, 1, pt, 7 }); for (int i = 0; i < 3; i++) { Do("OleDragOver", new object[] { 1, pt, 7 }); await Task.Delay(90); } if (pic != null) Snap(pic); Do("OleDrop", new object[] { data, 1, pt, 7 }); await Task.Delay(120);
    }
    public static async void Start(string[] a)
    {
        int qi = Array.IndexOf(a, "--quit"); if (qi >= 0)
        {
            string how = a[qi + 1]; int more = 0; if (how.Contains("-")) { more = int.Parse(how.Split('-')[1]); how = how.Split('-')[0]; } Sound.Trim = .02; Store.C.sound = how != "off"; await Task.Delay(1500); if (how != "bare") for (int k = 0; k < 3; k++) { Sound.Down(k, 0); await Task.Delay(150); } if (how.StartsWith("edit")) { D.Edit(0); await Task.Delay(500); if (how != "edit1") { D.Ed.OpenPicker(); await Task.Delay(300); if (how == "edit2") { ((System.Windows.Controls.Primitives.Popup)typeof(Editor).GetField("pop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(D.Ed)).IsOpen = false; await Task.Delay(300); } } if (how != "edit4") D.Ed.Close(); await Task.Delay(300); } if (how == "rest") await Task.Delay(7000);
            await Task.Delay(more); var me = System.Diagnostics.Process.GetCurrentProcess(); if (how == "rest") { await Task.Delay(1000); var x0 = me.TotalProcessorTime; await Task.Delay(10000); me.Refresh(); File.WriteAllText(a[qi + 2] + ".cpu", "쉬는 CPU " + ((me.TotalProcessorTime - x0).TotalMilliseconds / 100).ToString("0.00") + "% (코어 하나 기준)"); }
            var main = System.Threading.Thread.CurrentThread; var spy = new System.Threading.Thread(() => { System.Threading.Thread.Sleep(3000); string st;
#pragma warning disable 618
                try { main.Suspend(); try { st = new System.Diagnostics.StackTrace(main, false).ToString(); } finally { main.Resume(); } } catch (Exception e) { st = main.ThreadState + " " + e.Message; }
#pragma warning restore 618
                File.WriteAllText(a[qi + 2] + ".stack", st); }); spy.IsBackground = true; spy.Start();
            File.WriteAllText(a[qi + 2], System.Diagnostics.Stopwatch.GetTimestamp().ToString()); Application.Current.Shutdown(); return;
        }
        int i = Array.IndexOf(a, "--test"); if (i < 0) return; Store.C.mode = 1; Sound.Trim = .02; dir = Path.GetFullPath(a[i + 1]); Directory.CreateDirectory(dir); log = new StreamWriter(Path.Combine(dir, "result.txt"), false, new System.Text.UTF8Encoding(false));
        try { wavOnly = a.Contains("--wav"); if (a.Contains("--sound") || wavOnly) await Sounds(); else if (a.Contains("--look")) await Looks(); else await Runs(); } catch (Exception e) { Say("실패  예외 " + e); }
        Say("끝"); log.Close(); Application.Current.Shutdown();
    }
    // 소개용 그림: 독이 실제로 그리는 내용을 배경 그림 위에 얹는다
    static BitmapSource Rend(FrameworkElement c, RECT b) { var t = new RenderTargetBitmap(b.W, b.H, 168, 168, PixelFormats.Pbgra32); t.Render(c); return t; }
    static void Pose(string bg, string n) { var l = (Layer)D.Owner; RECT a = Box(l), b = Box(D); var i = File.Exists(bg) ? new BitmapImage(new Uri(bg)) : null; int W = 1720, H = File.Exists(bg) ? 720 : 420, ox = (W - b.W) / 2 - b.L, oy = H - 150 - b.B; var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); using (var d = v.RenderOpen()) { if (i != null) { double k = (double)W / i.PixelWidth, ih = i.PixelHeight * k; d.DrawImage(i, new Rect(0, (H - ih) / 2, W, ih)); } else d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0xEF, 0xE6, 0xDA), Color.FromRgb(0xCF, 0xBD, 0xAA), 35), null, new Rect(0, 0, W, H)); d.DrawImage(Rend(l.C, a), new Rect(a.L + ox, a.T + oy, a.W, a.H)); d.DrawImage(Rend((FrameworkElement)D.Content, b), new Rect(b.L + ox, b.T + oy, b.W, b.H)); } var t = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32); t.Render(v); Png(t, n); }
    static void Wav(string n, float[] d) { using (var b = new BinaryWriter(File.Create(Path.Combine(dir, n)))) { b.Write("RIFF".ToCharArray()); b.Write(36 + d.Length * 2); b.Write("WAVEfmt ".ToCharArray()); b.Write(16); b.Write((short)1); b.Write((short)2); b.Write(Synth.R); b.Write(Synth.R * 4); b.Write((short)4); b.Write((short)16); b.Write("data".ToCharArray()); b.Write(d.Length * 2); foreach (var v in d) b.Write((short)(Math.Max(-1, Math.Min(1, v)) * 32700)); } }
    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICap { [PreserveSig] int GetBuffer(out IntPtr p, out uint n, out uint f, out long pos, out long qpc); [PreserveSig] int ReleaseBuffer(uint n); [PreserveSig] int GetNextPacketSize(out uint n); }
    // 스피커로 나가는 소리를 그대로 받아, 누른 순간부터 실제로 소리가 나가기까지 걸린 시간을 잰다
    class Ear
    {
        public readonly List<KeyValuePair<long, float[]>> Got = new List<KeyValuePair<long, float[]>>(); volatile bool stop; System.Threading.Thread t; public string Err;
        public void Start() { t = new System.Threading.Thread(Run) { IsBackground = true }; t.Start(); } public void Stop() { stop = true; t.Join(); }
        void Run() { try { IMMDevice d; ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 0, out d); object o; Guid g = typeof(IAudioClient).GUID; d.Activate(ref g, 23, IntPtr.Zero, out o); var ac = (IAudioClient)o; int hr = ac.Initialize(0, 0x00020000u | 0x80000000u | 0x08000000u, 10000000, 0, Sound.Format(), IntPtr.Zero); if (hr < 0) { Err = hr.ToString("X"); return; } g = typeof(ICap).GUID; ac.GetService(ref g, out o); var c = (ICap)o; ac.Start(); while (!stop) { uint n; while (c.GetNextPacketSize(out n) == 0 && n > 0) { IntPtr p; uint fl; long a, q; c.GetBuffer(out p, out n, out fl, out a, out q); var f = new float[n * 2]; if ((fl & 2) == 0) Marshal.Copy(p, f, 0, f.Length); c.ReleaseBuffer(n); lock (Got) Got.Add(new KeyValuePair<long, float[]>(q, f)); } System.Threading.Thread.Sleep(3); } ac.Stop(); } catch (Exception e) { Err = e.Message; } }
    }
    static bool wavOnly;
    static async Task Sounds()
    {
        D.Hide(); D.Owner.Hide(); foreach (var v in Sound.All)
        {
            var w = System.Diagnostics.Stopwatch.StartNew(); var t = Synth.Make(v); double ms = w.Elapsed.TotalMilliseconds; int same = 0; for (int i = 1; i < t.Down.Length; i++) if (t.Down[i].SequenceEqual(t.Down[i - 1])) same++;
            Func<float[], double> Pk = f => f.Max(x => Math.Abs(x)); Say(v.Id.PadRight(8) + " 만드는 시간 " + ms.ToString("0") + "ms  누름 " + t.Down.Length + "가지 뗌 " + t.Up.Length + "가지  크기 " + t.Down.Average(f => Synth.Loud(f.Select(x => (double)x).ToArray())).ToString("0.000") + " / " + (t.Up.Length == 0 ? 0 : t.Up.Average(f => Synth.Loud(f.Select(x => (double)x).ToArray()))).ToString("0.000") + "  최고 " + t.Down.Max(Pk).ToString("0.00"));
            Check("소리가 매번 조금씩 다름 " + v.Id, same == 0, ""); Check("소리 값이 정상 " + v.Id, t.Down.Concat(t.Up).All(f => f.All(x => !float.IsNaN(x) && Math.Abs(x) <= .93)), "");
            var o = new float[Synth.R * 2 * 3]; int[] at = { 100, 420, 700, 900, 1080, 1500 }; for (int k = 0; k < at.Length; k++) { Action<float[], int> Put = (f, m) => { int s0 = m * Synth.R / 1000 * 2; for (int i = 0; i < f.Length && s0 + i < o.Length; i++) o[s0 + i] += f[i]; }; Put(t.Down[k % t.Down.Length], at[k]); if (t.Up.Length > 0) Put(t.Up[k % t.Up.Length], at[k] + 95); } Wav(v.Id + ".wav", o);
        }
        if (wavOnly) return; var ear = new Ear(); ear.Start(); await Task.Delay(700); for (int way = 0; way < 4; way++)
        {
            string id = way < 3 ? "clicky" : "mallet"; Sound.Keep = new[] { 9999, 720, 560, 720 }[way]; int gl = Sound.Glitch;
            Store.C.sound = true; Store.C.voice = id; Sound.Warm(); await Task.Delay(400); var l = new List<double>(); for (int k = 0; k < 5; k++) { await Task.Delay(37 * k); long q = System.Diagnostics.Stopwatch.GetTimestamp(); Sound.Down(k, 0); await Task.Delay(600); KeyValuePair<long, float[]>[] g; lock (ear.Got) g = ear.Got.ToArray(); double lat = -1; float floor = 0; foreach (var b in g) if (b.Key < q && b.Key > q - 1000000) floor = Math.Max(floor, b.Value.Max(x => Math.Abs(x))); foreach (var b in g) { if (lat >= 0 || b.Key + 200000 < q) continue; for (int i = 0; i < b.Value.Length; i += 2) if (Math.Abs(b.Value[i]) > floor * 1.5 + 2e-5) { double tt = (b.Key + i / 2 * 10000000.0 / Synth.R - q) / 10000.0; if (tt > 0) { lat = tt; break; } } } l.Add(lat); }
            Say("소리가 나가기까지 " + id + " [" + Sound.Path + "]" + "  " + string.Join(" ", l.Select(x => x.ToString("0"))) + " ms"); Say("     쌓아 두는 양 " + Sound.Keep + ", 끊김 " + (Sound.Glitch - gl)); Check("실제로 소리가 나감 " + id, l.Count(x => x > 0 && x < 60) >= 4, ear.Err ?? Sound.Problem ?? "");
        }
        Say("낸 소리 " + Sound.Played + "번, 장치 연 횟수 " + Sound.Opened + ", 끊김 " + Sound.Glitch); await Task.Delay(6500); int was = Sound.Opened; Sound.Down(0, 0); await Task.Delay(500); Check("쉬는 동안 장치를 닫고 다시 엶", Sound.Opened == was + 1, Sound.Opened); int pl = Sound.Played; Store.C.sound = false; Sound.Down(0, 0); await Task.Delay(200); Check("끄면 소리가 안 남", Sound.Played == pl, ""); ear.Stop(); Store.C.sound = true;
    }
    static async Task Feel(string name)
    {
        var v = ((Canvas)D.Content).Children.OfType<KeyView>().ElementAt(3); var n = ((Canvas)D.Content).Children.OfType<KeyView>().ElementAt(4); var l = new List<string>(); var w = System.Diagnostics.Stopwatch.StartNew(); double last = 0, worst = 0, bottom = -1, back = -1; int frames = 0, shook = 0; TimeSpan rt = TimeSpan.Zero;
        EventHandler h = (s, e) => { var r = ((RenderingEventArgs)e).RenderingTime; if (r == rt) return; rt = r; double t = w.Elapsed.TotalMilliseconds; if (frames++ > 0) worst = Math.Max(worst, t - last); last = t; if (bottom < 0 && v.Pressed >= Art.Depth - 1e-6) bottom = t; if (bottom > 0 && back < 0 && t > 100 && v.Pressed == 0) back = t; if (n.Shift != 0) shook++; if (l.Count < 46) l.Add(t.ToString("0") + ":" + (v.Pressed / Art.Depth * 100).ToString("0")); };
        CompositionTarget.Rendering += h; w.Restart(); v.Press(true); await Task.Delay(90); double up = w.Elapsed.TotalMilliseconds; v.Press(false); await Task.Delay(250); CompositionTarget.Rendering -= h;
        Say("누름 " + name + "  바닥까지 " + bottom.ToString("0") + "ms, 뗀 뒤 올라오기 " + (back - up).ToString("0") + "ms, 화면 " + frames + "번, 가장 긴 틈 " + worst.ToString("0.0") + "ms, 옆 키캡 떨림 " + shook + "번"); Say("     " + string.Join(" ", l)); Check("누름 " + name, bottom > 15 && bottom < 75 && shook > 0, "");
    }
    static async Task Looks()
    {
        Say("글꼴 " + string.Join(", ", Fonts.GetFontFamilies(new Uri("pack://application:,,,/"), "./res/").Select(f => f.Source))); Say("배율 " + VisualTreeHelper.GetDpi(D).DpiScaleX + "  창 " + Box(D).L + "," + Box(D).T + " " + Box(D).W + "x" + Box(D).H);
        await Task.Delay(900); Snap("dock1.png"); string bgs = Path.GetFullPath("assets") + "\\"; await Task.Delay(6200); Store.C.size = 2; Store.Fire(); await Task.Delay(300); Pose(bgs + "bg4.jpg", "pose1.png"); Store.C.size = 1; Store.Fire(); await Task.Delay(1500); KeyView.Tactile = true; await Feel("걸림 있음"); await Feel("걸림 있음 다시"); KeyView.Tactile = false; await Feel("걸림 없음"); var fv = ((Canvas)D.Content).Children.OfType<KeyView>().ElementAt(3); fv.Press(true); await Task.Delay(200); Snap("hold.png"); fv.Press(false); D.Edit(3); await Task.Delay(500); Shot(D.Ed, "edit1.png");
        D.Ed.Choose(0); await Task.Delay(6000); Shot(D.Ed, "choose1.png"); ((TextBox)((Grid)D.Ed.Content).FindName("Find")).Text = "naver.com"; await Task.Delay(100); Shot(D.Ed, "choose2.png"); D.Ed.Choose(-2);
        string[] names = { "Microsoft Edge", "메모장", "계산기", "그림판", "사진" }; int k = 0; foreach (var n in names) { var f = Shell.FindApp(n); if (f != null && k < Store.C.keys.Count) { var t = new Target { kind = "app", value = f.Id, name = f.Name }; int q = k; Store.Edit(c => Drops.Apply(c, t, q, false)); } k++; }
        Store.Edit(c => { c.keys[1].color = "sky"; c.keys[5].look = "text"; c.keys[5].text = "수업"; c.keys[5].color = "apricot"; c.keys[6].color = "charcoal"; c.keys[2].color = "butter"; c.keys[5].open.Add(new Target { kind = "url", value = "https://www.google.com", name = "google.com" }); }); D.Ed.Pick(5); await Task.Delay(600); Snap("dock2.png"); Shot(D.Ed, "edit2.png");
        Store.Edit(c => { while (c.keys.Count < 14) c.keys.Add(new KeyCfg()); for (int z = 0; z < 14; z++) { c.keys[z].color = Store.Colors[z < 13 ? z : 14]; } c.keys[13].color = "#2F6F73"; string[] ics = { "camera", "coffee", "heart", "star", "book-open", "headphones", "moon" }; for (int z = 7; z < 14; z++) c.keys[z].icon = ics[z - 7]; }); await Task.Delay(200); Pose(bgs + "bg4.jpg", "pose3.png"); for (int z = 0; z < 7; z++) { Store.C.keys[z].look = "line"; Store.C.keys[z].icon = new[] { "folder", "globe", "file-text", "music", "calendar", "pencil", "settings" }[z]; } Store.Fire(); await Task.Delay(200); Pose("", "readme.png"); D.Ed.Pick(13); await Task.Delay(300); Shot(D.Ed, "edit3.png"); D.Ed.OpenPicker(); await Task.Delay(300); { var pp = (System.Windows.Controls.Primitives.Popup)typeof(Editor).GetField("pop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(D.Ed); Check("색 고르는 창이 열림", pp.IsOpen, ""); var pc = (FrameworkElement)pp.Child; var pb = new RenderTargetBitmap((int)((pc.ActualWidth + 28) * 1.75), (int)((pc.ActualHeight + 28) * 1.75), 168, 168, PixelFormats.Pbgra32); pb.Render((Visual)VisualTreeHelper.GetParent(pc)); Png(pb, "picker.png"); pp.IsOpen = false; } Snap("dock3.png");
        D.Ed.Close(); Store.Undo(); Store.C.size = 2; Store.Fire(); await Task.Delay(300); Snap("dock4.png"); Pose(bgs + "bg1.jpg", "pose2.png"); var m = D.ShowMenu(2); await Task.Delay(500); var r = (FrameworkElement)VisualTreeHelper.GetChild(m, 0); var b = new RenderTargetBitmap((int)(m.ActualWidth * 1.75), (int)(m.ActualHeight * 1.75), 168, 168, PixelFormats.Pbgra32); b.Render(r); Png(b, "menu.png"); var ms = m.Items.OfType<MenuItem>().First(x => (string)x.Header == "누르는 소리"); ms.IsSubmenuOpen = true; await Task.Delay(400); { var pp = (System.Windows.Controls.Primitives.Popup)ms.Template.FindName("PART_Popup", ms); var pc = (FrameworkElement)pp.Child; var pb = new RenderTargetBitmap((int)((pc.ActualWidth + 20) * 1.75), (int)((pc.ActualHeight + 20) * 1.75), 168, 168, PixelFormats.Pbgra32); pb.Render((Visual)VisualTreeHelper.GetParent(pc)); Png(pb, "menu2.png"); var p0 = pc.PointToScreen(new Point(0, 0)); var p1 = pc.PointToScreen(new Point(pc.ActualWidth, pc.ActualHeight)); var wa = Win.Monitors().First(x => x.Primary).Full; Check("소리 차림표가 화면 안", p0.X >= wa.L && p0.Y >= wa.T && p1.X <= wa.R && p1.Y <= wa.B, p0 + " " + p1); int pl = Sound.Played; ((MenuItem)ms.Items[5]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); await Task.Delay(500); Check("소리를 고르면 바로 들려줌", Sound.Played >= pl + 2 && Store.C.voice == "clicky" && ((MenuItem)ms.Items[5]).IsChecked && !((MenuItem)ms.Items[2]).IsChecked, Store.C.voice + " " + (Sound.Played - pl)); } m.IsOpen = false;
    }
    static async Task Runs()
    {
        HwndSource.FromHwnd(new WindowInteropHelper(D).Handle).AddHook(OnlyMine); Win.Fake = true; Win.FakeAt = new POINT { X = 200, Y = 200 };
        await Task.Delay(600); int n0 = Store.C.keys.Count; Check("처음 배열 7개", n0 == 7, n0); Check("선 그림을 모두 읽음", Art.Icons.Count == 63, Art.Icons.Count); Check("설치된 앱 목록", Shell.Apps().Count > 50, Shell.Apps().Count);
        int ic = Shell.Apps().Count(x => Shell.Icon(new Target { kind = "app", value = x.Id }) != null); Check("앱 아이콘", ic == Shell.Apps().Count, ic + "/" + Shell.Apps().Count);
        foreach (var k in Store.C.keys) { var t = k.open[0]; Check("처음 넣어 둔 것이 실제로 있음: " + k.name, t.kind != "path" || File.Exists(t.value) || Directory.Exists(t.value), t.value); }
        // 파일을 끌어다 놓은 것과 같은 자료로 바꾸기, 새로 넣기
        var d = new DataObject(); d.SetData(DataFormats.FileDrop, new[] { Mark("one").value }); var one = Drops.Read(d); Check("끌어온 파일 읽기", one != null && one.name == "one", one == null ? "" : one.value); D.DropTo(one, 0, false); Check("키캡 바꾸기", Store.C.keys[0].name == "one" && Store.C.keys.Count == 7, Store.C.keys[0].name);
        var u = Drops.Read(new DataObject(DataFormats.UnicodeText, "https://www.naver.com/")); Check("끌어온 주소 읽기", u != null && u.kind == "url", u == null ? "" : u.name); D.DropTo(u, 2, true); Check("틈에 새 키캡", Store.C.keys.Count == 8 && Store.C.keys[2].name == "naver.com", Store.C.keys.Count); Store.Undo(); Check("되돌리기", Store.C.keys.Count == 7, Store.C.keys.Count);
        Store.Edit(c => { c.keys[0].open.Add(Mark("two")); c.keys[0].open.Add(Mark("three")); }); await Task.Delay(200);
        // 진짜 마우스 신호를 창에 보내 눌러 본다
        Under(0); await Task.Delay(150);
        Mouse(0x200, 0, .4); Mouse(0x201, 0, .4); await Task.Delay(180); double p = ((Canvas)D.Content).Children.OfType<KeyView>().First().Pressed; Check("누르는 동안 내려감", p > .16, p.ToString("0.000")); Snap("press.png"); Mouse(0x202, 0, .4); await Task.Delay(2600);
        Check("눌러서 열기, 여러 개 같이 열기", Ran("one") && Ran("two") && Ran("three"), Ran("one") + " " + Ran("two") + " " + Ran("three")); p = ((Canvas)D.Content).Children.OfType<KeyView>().First().Pressed; Check("떼면 올라옴", p == 0, p);
        File.Delete(Path.Combine(dir, "one.txt")); Mouse(0x201, 0, .4); await Task.Delay(60); Mouse(0x200, 3, .4); Mouse(0x202, 3, .4); await Task.Delay(900); Check("다른 키캡에서 떼면 안 열림", !Ran("one"), "");
        // 누르는 중에 키캡이 줄어드는 경우
        Store.Edit(c => c.keys.Add(new KeyCfg())); Mouse(0x201, 7, .4); await Task.Delay(80); Store.Undo(); Mouse(0x200, 6, .4); Mouse(0x202, 6, .4); await Task.Delay(200); Check("누르는 중에 키캡이 줄어도 괜찮음", Directory.GetFiles(dir, "*오류*").Length == 0, "");
        Home(); await Task.Delay(100);
        // 바로가기
        string lnk = Path.Combine(dir, "가기.lnk"); dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic s = sh.CreateShortcut(lnk); s.TargetPath = Mark("four").value; s.Save(); var l = Shell.FromPath(lnk); Check("바로가기는 원래 프로그램을 따라감", l.value.EndsWith("four.cmd") && l.name == "가기", l.value);
        Check("없는 파일은 알려 줌", Shell.Open(new Target { kind = "path", value = dir + "\\없음.exe", name = "없음" }) == "없음", ""); Check("없는 앱은 알려 줌", Shell.Open(new Target { kind = "app", value = "No.Such.App", name = "없는 앱" }) == "없는 앱", ""); Check("모르는 주소는 막음", Shell.Open(new Target { kind = "url", value = "javascript:1", name = "x" }) == "x", ""); Check("주소 아닌 글", Shell.FromUrl("한글 2020") == null && Shell.FromUrl("abc") == null && Shell.FromUrl("naver.com").value == "https://naver.com", "");
        // 자리
        var r = Box(D); var m = Win.Monitors().First(x => x.Primary); Check("가운데 아래", Math.Abs((r.L + r.R) / 2 - (m.Work.L + m.Work.R) / 2) <= 1 && r.B <= m.Full.B && r.B > m.Work.B - 60, r.L + "," + r.T + " / 작업 영역 아래 " + m.Work.B);
        var q0 = new POINT { X = r.L + r.W + 30, Y = r.B - 20 }; Check("그림자는 마우스가 통과", WindowFromPoint(q0) != new WindowInteropHelper(D).Handle && WindowFromPoint(q0) != new WindowInteropHelper(D.Owner).Handle, ""); q0 = new POINT { X = r.L + r.W / 2, Y = r.T + r.H / 2 }; Check("키캡은 마우스를 받음", WindowFromPoint(q0) == new WindowInteropHelper(D).Handle, "");
        for (int z = 0; z < 3; z++) { Store.C.size = z; Store.Fire(); await Task.Delay(150); r = Box(D); Check("크기 " + z, r.R <= m.Work.R && r.L >= m.Work.L, r.W + "x" + r.H); } Store.C.size = 1; Store.Fire();
        // 끌어다 놓기
        Store.Undo(); r = Box(D); int cell = r.W / Store.C.keys.Count, yy = r.T + r.H / 2, cnt = Store.C.keys.Count; string file = Mark("drag").value;
        await Drag(D, FromShell(file), r.L + cell * 1 + cell / 2, yy, "drag1.png"); Check("탐색기 파일을 키캡에 놓기", Store.C.keys[1].name == "drag" && Store.C.keys[1].open[0].value == file && Store.C.keys.Count == cnt, Store.C.keys[1].name);
        await Drag(D, FromShell("shell:AppsFolder\\Chrome"), r.L + cell * 3, yy, "drag2.png"); Check("시작 메뉴 앱을 틈에 놓기", Store.C.keys.Count == cnt + 1 && Store.C.keys[3].open[0].kind == "app" && Store.C.keys[3].open[0].value == "Chrome", Store.C.keys[3].name + " " + Store.C.keys[3].open[0].kind); Store.Undo(); Store.Undo();
        D.Edit(0); await Task.Delay(400); var sg = (Grid)((Grid)D.Ed.Content).FindName("Stage"); var kv = ((Canvas)((Grid)D.Ed.Content).FindName("Keys")).Children.OfType<KeyView>().ElementAt(2); var sp = kv.PointToScreen(new Point(kv.ActualWidth / 2, kv.ActualHeight / 2)); await Drag(D.Ed, FromShell(Path.GetDirectoryName(file)), (int)sp.X, (int)sp.Y, null); Check("바꾸기 창의 키캡에 폴더 놓기", Store.C.keys[2].icon == "folder" && Store.C.keys[2].open[0].value == Path.GetDirectoryName(file), Store.C.keys[2].name); Store.Undo(); D.Ed.Close();
        // 옮기기
        Under(0); await Task.Delay(150); r = Box(D); int ddx = r.L > 400 ? -337 : 337, ddy = r.T > 500 ? -411 : 411; Win.FakeAt = new POINT { X = r.L + 30, Y = r.T + 60 }; Mouse(0x201, 0, .4); await Task.Delay(60); Win.FakeAt = new POINT { X = r.L + 30 + ddx, Y = r.T + 60 + ddy }; Mouse(0x200, 0, .47); await Task.Delay(40); Mouse(0x200, 0, .52); await Task.Delay(60); Mouse(0x202, 0, .4); await Task.Delay(200); var r2 = Box(D); Check("끌어서 옮기기", r2.L == r.L + ddx && r2.T == r.T + ddy, (r2.L - r.L) + "," + (r2.T - r.T)); D.Build(); var r3 = Box(D); Check("옮긴 자리를 기억", Math.Abs(r3.L - r2.L) <= 1 && Math.Abs(r3.T - r2.T) <= 1, (r3.L - r2.L) + "," + (r3.T - r2.T)); Store.C.cx = .5; Store.C.by = 10; Store.Fire();
        // 창이 덮으면 비켜 있기
        r = Box(D); Win.FakeAt = new POINT { X = 200, Y = 200 }; var cw = new Window { Title = "가리는 창", Width = 700, Height = 200, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual }; cw.Show(); double k0 = VisualTreeHelper.GetDpi(cw).DpiScaleX; cw.Left = (r.L - 40) / k0; cw.Top = (r.T - 60) / k0; Store.C.mode = 0; await Task.Delay(7500); Check("창이 덮으면 비켜 있음", !D.Shown && !D.IsVisible, D.Shown);
        Win.FakeAt = new POINT { X = m.Full.W / 2, Y = m.Full.B - 1 }; await Task.Delay(700); Check("맨 아래에 대면 나옴", D.Shown && D.IsVisible, D.Shown); Snap("peek.png"); Win.FakeAt = new POINT { X = r.L + 60, Y = r.T + 50 }; await Task.Delay(1200); Check("독 위에 있는 동안 유지", D.Shown, D.Shown); Win.FakeAt = new POINT { X = 200, Y = 200 }; await Task.Delay(1500); Check("마우스가 떠나면 다시 비킴", !D.Shown, D.Shown);
        cw.WindowState = WindowState.Minimized; await Task.Delay(900); Say("참고  덮는 창을 내린 뒤 보임 " + D.Shown + " (다른 창이 덮고 있으면 False가 맞음, 덮임 " + Win.Covered(r, new WindowInteropHelper(D).Handle, new WindowInteropHelper(D.Owner).Handle) + ")"); cw.Close(); D.Bring(); await Task.Delay(400); Check("다시 실행하면 나옴", D.Shown && D.IsVisible, ""); Store.C.mode = 1;
        // 바꾸기 창
        D.Edit(4); await Task.Delay(300); D.Ed.Choose(-1); D.Ed.Take(Mark("five")); Check("같이 열 것 더하기", Store.C.keys[4].open.Count == 2 && Store.C.keys[4].name == "일정", Store.C.keys[4].open.Count); D.Ed.Choose(0); D.Ed.Take(new Target { kind = "url", value = "https://naver.com", name = "naver.com" }); Check("첫째를 바꾸면 이름도 바뀜", Store.C.keys[4].name == "naver.com" && Store.C.keys[4].open.Count == 2, Store.C.keys[4].name);
        var root = (Grid)D.Ed.Content; var nb = (TextBox)root.FindName("NameBox"); nb.Text = "네이"; nb.Text = "네이버"; Check("이름 고치기", Store.C.keys[4].name == "네이버", ""); Store.Undo(); Check("이름은 한 번에 되돌아감", Store.C.keys[4].name == "naver.com", Store.C.keys[4].name);
        ((RadioButton)((WrapPanel)root.FindName("Colors")).Children[3]).IsChecked = true; Check("색 바꾸기", Store.C.keys[4].color == "apricot", Store.C.keys[4].color); ((RadioButton)((WrapPanel)root.FindName("Icons")).Children[5]).IsChecked = true; Check("선 그림 바꾸기", Store.C.keys[4].icon == Art.Icons[5].Id, Store.C.keys[4].icon);
        ((RadioButton)root.FindName("LookText")).IsChecked = true; ((TextBox)root.FindName("TextBox")).Text = "수업"; Check("글자 새기기", Store.C.keys[4].look == "text" && Store.C.keys[4].text == "수업", ""); D.Ed.SetImage(Path.Combine(dir, "press.png")); Check("사진 새기기", Store.C.keys[4].look == "image" && File.Exists(Store.C.keys[4].image), Store.C.keys[4].image); await Task.Delay(200); Shot(D.Ed, "edit4.png"); D.Ed.Close();
        // 색 직접 고르기, 예전 설정 이어받기
        D.Edit(2); await Task.Delay(200); string c1 = Store.C.keys[2].color; D.Ed.OpenPicker(); var cb = (TextBox)typeof(Editor).GetField("code", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(D.Ed); cb.Text = "#33"; Check("덜 적은 색 번호는 무시", Store.C.keys[2].color == c1, ""); cb.Text = "#336699"; cb.Text = "884422"; Check("색 번호로 고르기", Store.C.keys[2].color == "#884422", Store.C.keys[2].color); Store.Undo(); Check("직접 고른 색은 한 번에 되돌아감", Store.C.keys[2].color == c1, Store.C.keys[2].color); cb.Text = "#2F6F73"; D.Ed.Close();
        string old = Path.Combine(dir, "예전 설정.json"), keep = Store.FilePath; if (File.Exists(old)) { Store.Load(old); Check("예전 설정을 그대로 이어받음", Store.C.keys.Count > 0 && Store.C.keys.All(x => File.ReadAllText(old).Contains("\"" + x.name + "\"")) && Store.C.sound && Store.C.voice == "thock" && Store.C.volume == 1, string.Join(",", Store.C.keys.Select(x => x.name)) + " / " + Store.C.voice); Store.Load(keep); }
        string i1 = Path.Combine(dir, "옛것1.json"), i2 = Path.Combine(dir, "옛것2.json"), to = Path.Combine(dir, "새것.json"); File.Delete(to); File.WriteAllText(i1, "1"); File.WriteAllText(i2, "2"); File.SetLastWriteTimeUtc(i1, DateTime.UtcNow.AddHours(-1)); Store.Inherit(to, i1, i2, dir + "\\없음.json"); bool first = File.ReadAllText(to) == "2" && File.Exists(i2); File.WriteAllText(to, "3"); Store.Inherit(to, i1, i2); Check("예전 이름의 설정은 최근 것을 이어받고, 새 설정이 있으면 건드리지 않음", first && File.ReadAllText(to) == "3", "");
        Check("글자색은 바탕에 맞춤", Store.Colors.All(x => { var a = Art.Of(x); var b = Art.Ink(x); Func<Color, double> L = q => .2126 * Math.Pow(q.R / 255.0, 2.2) + .7152 * Math.Pow(q.G / 255.0, 2.2) + .0722 * Math.Pow(q.B / 255.0, 2.2); double p1 = L(a) + .05, p2 = L(b) + .05; return Math.Max(p1, p2) / Math.Min(p1, p2) >= 4.0; }), "");
        // 저장
        string before = string.Join("|", Store.C.keys.Select(x => x.name + x.color + x.look + x.open.Count)); Store.Load(Store.FilePath); Check("껐다 켜도 그대로", before == string.Join("|", Store.C.keys.Select(x => x.name + x.color + x.look + x.open.Count)), before);
        File.WriteAllText(Store.FilePath, "{망가진"); Store.C = null; Store.Load(Store.FilePath); Check("설정이 망가져도 켜짐, 원본은 남김", Store.C.keys.Count == 7 && Directory.GetFiles(Path.GetDirectoryName(Store.FilePath), "*읽을 수 없던*").Length == 1, "");
        Check("오류 기록 없음", Directory.GetFiles(dir, "*오류*").Length == 0, ""); Say("걸러 낸 진짜 마우스 신호 " + skipped + ", 떠남 신호 " + left); Say("메모리 " + System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576 + "MB"); var c0 = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime; await Task.Delay(5000); Say("가만히 있을 때 CPU " + ((System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime - c0).TotalMilliseconds / 50).ToString("0.0") + "%");
    }
}
