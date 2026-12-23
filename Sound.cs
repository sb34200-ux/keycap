// 누르는 소리. 녹음 파일 없이 부딪히는 물건의 울림을 계산해 만들고, 늦지 않게 바로 내보낸다
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

public class Voice
{
    public string Id, Name; public bool Tactile, Notes, Switch; // 걸리는 느낌, 키캡마다 다른 음, 키보드 스위치
    public Voice(string id, string name, bool sw, bool tactile, bool notes) { Id = id; Name = name; Switch = sw; Tactile = tactile; Notes = notes; }
}

public class Take { public float[][] Down, Up; }

public static class Synth
{
    public const int R = 48000;
    static double[] Buf(double ms) { return new double[(int)(ms * R / 1000)]; }

    // 부딪히는 순간의 힘: 닿는 시간이 길수록 낮고 둥근 소리가 난다
    static double[] Hit(Random r, double contact, double noise, double noiseMs)
    {
        int n = Math.Max(3, (int)(contact * R / 1000)), m = (int)(Math.Max(contact, noiseMs * 5) * R / 1000) + 2; var e = new double[m]; double sum = 0;
        for (int i = 0; i < n; i++) { double s = Math.Sin(Math.PI * (i + .5) / n); e[i] = s * s; sum += e[i]; }
        for (int i = 0; i < n; i++) e[i] /= sum;
        if (noise > 0) for (int i = 0; i < m; i++) e[i] += (r.NextDouble() * 2 - 1) * noise * .12 * Math.Exp(-i / (noiseMs * R / 1000));
        return e;
    }
    // 울림 여러 개를 겹친다. m 은 높이(Hz), 줄어드는 시간(ms), 크기의 반복
    static void Ring(double[] o, double[] e, double at, double gain, double pitch, Random r, params double[] m)
    {
        int s = (int)(at * R / 1000);
        for (int k = 0; k + 2 < m.Length; k += 3)
        {
            double f = m[k] * pitch * (1 + (r.NextDouble() - .5) * .03), tau = m[k + 1] * (1 + (r.NextDouble() - .5) * .16), g = m[k + 2] * gain * (1 + (r.NextDouble() - .5) * .24); if (f > R * .45) continue;
            double w = 2 * Math.PI * f / R, q = Math.Exp(-1000 / (tau * R)), a = 2 * q * Math.Cos(w), b = -q * q, y1 = 0, y2 = 0, x = Math.Sin(w) * g; int end = Math.Min(o.Length - s, (int)(tau * 9 * R / 1000) + e.Length);
            for (int i = 0; i < end; i++) { double y = (i < e.Length ? e[i] * x : 0) + a * y1 + b * y2; y2 = y1; y1 = y; o[s + i] += y; }
        }
    }
    // 스치는 소리: 가운데 높이 f 둘레의 잡음
    static void Brush(double[] o, Random r, double at, double gain, double f, double q, double rise, double fall)
    {
        int s = (int)(at * R / 1000); double w = 2 * Math.PI * f / R, al = Math.Sin(w) / (2 * q), a0 = 1 + al, a1 = -2 * Math.Cos(w), a2 = 1 - al, x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; s + i < o.Length; i++) { double t = i * 1000.0 / R, env = t < rise ? t / rise : Math.Exp(-(t - rise) / fall); if (t > rise + fall * 9) break; double x = (r.NextDouble() * 2 - 1) * env, y = (al * x - al * x2 - a1 * y1 - a2 * y2) / a0; x2 = x1; x1 = x; y2 = y1; y1 = y; o[s + i] += y * gain; }
    }
    // 물방울: 공기 방울이 닫히며 음이 올라간다
    static void Drop(double[] o, double at, double gain, double f0, double up, double tau)
    {
        int s = (int)(at * R / 1000); double ph = 0; for (int i = 0; s + i < o.Length; i++) { double t = i * 1000.0 / R; ph += 2 * Math.PI * f0 * (1 + up * (1 - Math.Exp(-t / (tau * .9)))) / R; o[s + i] += gain * Math.Sin(ph) * Math.Exp(-t / tau) * (1 - Math.Exp(-t / .9)); }
    }

    // 책상과 방의 짧은 반사를 더해 좌우로 벌리고, 들리는 크기를 맞춘다
    static readonly double[] TapL = { 1.9, .20, 4.3, .13, 7.7, .09, 12.9, .055, 19.7, .035 }, TapR = { 2.6, .20, 5.2, .13, 8.9, .09, 14.6, .055, 22.3, .035 };
    static float[] Finish(double[] m, double room, double level)
    {
        int n = m.Length; double h = Math.Exp(-2 * Math.PI * 60 / R), x1 = 0, y1 = 0; for (int i = 0; i < n; i++) { double y = m[i] - x1 + h * y1; x1 = m[i]; y1 = y; m[i] = y; }
        var o = new double[n * 2]; for (int c = 0; c < 2; c++)
        {
            var tap = c == 0 ? TapL : TapR; for (int i = 0; i < n; i++) o[i * 2 + c] = m[i];
            for (int k = 0; k < tap.Length; k += 2) { int d = (int)(tap[k] * R / 1000); double g = tap[k + 1] * room, lp = 0, a = .45 - k * .03; for (int i = d; i < n; i++) { lp += a * (m[i - d] - lp); o[i * 2 + c] += lp * g; } }
        }
        int fade = Math.Min(n / 4, R / 160); for (int i = 0; i < fade; i++) { double g = i / (double)fade; o[(n - 1 - i) * 2] *= g; o[(n - 1 - i) * 2 + 1] *= g; }
        double loud = Loud(o), peak = 1e-9; foreach (var v in o) peak = Math.Max(peak, Math.Abs(v)); double k2 = Math.Min(level / Math.Max(1e-9, loud), .92 / peak);
        var f = new float[n * 2]; for (int i = 0; i < f.Length; i++) f[i] = (float)(o[i] * k2); return f;
    }
    // 귀에 들리는 크기: 낮은 소리와 아주 높은 소리는 덜 센다. 가장 큰 30ms의 평균
    public static double Loud(double[] o)
    {
        int n = o.Length / 2, w = R * 30 / 1000; double hp = Math.Exp(-2 * Math.PI * 350 / R), x1 = 0, y1 = 0, lp = 0, sum = 0, best = 0; var e = new double[n];
        for (int i = 0; i < n; i++) { double x = (o[i * 2] + o[i * 2 + 1]) / 2, y = x - x1 + hp * y1; x1 = x; y1 = y; lp += .72 * (y + .25 * x - lp); e[i] = lp * lp; sum += e[i]; if (i >= w) sum -= e[i - w]; best = Math.Max(best, sum); }
        return Math.Sqrt(best / w);
    }

    const double Lv = .115;
    static readonly double[] Scale = { 0, 2, 4, 5, 7, 9, 11 };
    static double Note(int i, double c) { return c * Math.Pow(2, (Scale[i % 7] + 12 * (i / 7)) / 12.0); } // 도레미파솔라시

    static double[] Press(string id, Random r)
    {
        double p = 1 + (r.NextDouble() - .5) * .05; double[] o;
        switch (id)
        {
            case "thock": // 고무 돔이 꺾이고 묵직한 판에 닿는 소리
                o = Buf(210); Ring(o, Hit(r, .40, .6, .7), 0, .20, p, r, 700, 5, 1, 1500, 4, .8, 2700, 2.6, .5); Brush(o, r, 8.8, 1.15, 1750, .5, .15, 2.6); Ring(o, Hit(r, .52, 1.0, 1.3), 9, 1, p, r, 150, 17, .42, 265, 15, .75, 425, 13, 1, 660, 10.5, 1, 1040, 7.5, .85, 1680, 5, .60, 2700, 3.2, .36, 4200, 2, .18); return o;
            case "linear": // 걸림 없이 내려가 바닥에 닿는 소리
                o = Buf(190); Brush(o, r, 0, .06, 4200, .7, 5, 3); Brush(o, r, 6.9, 1.7, 3300, .5, .1, 1.7); Ring(o, Hit(r, .25, 1.1, .9), 7, 1, p, r, 210, 12, .30, 400, 11, .50, 730, 9, .80, 1200, 7, .95, 1980, 5.2, .85, 3150, 3.6, .65, 4800, 2.3, .40, 7100, 1.3, .20); return o;
            case "tactile": // 중간에 한 번 걸리고 닿는 소리
                o = Buf(190); Ring(o, Hit(r, .20, .9, .5), 0, .42, p, r, 1500, 4, .6, 2650, 3.2, 1, 4100, 2.2, .8, 6000, 1.4, .4); Brush(o, r, 10.9, 1.4, 2500, .5, .1, 2); Ring(o, Hit(r, .26, 1.1, 1), 11, 1, p, r, 190, 14, .36, 345, 12, .62, 600, 10, .95, 950, 8, .95, 1560, 5.8, .95, 2550, 3.9, .80, 4000, 2.5, .48, 6200, 1.4, .14); return o;
            case "clicky": // 딸깍 튕기는 소리 뒤에 바닥 소리
                o = Buf(190); Ring(o, Hit(r, .10, .7, .35), 0, 1, p, r, 2350, 5, .40, 3400, 4.6, .80, 4750, 3.4, 1, 6800, 2.2, .80, 9300, 1.4, .50); Ring(o, Hit(r, .10, .7, .35), 1.7 + r.NextDouble() * .5, .55, p * 1.06, r, 3400, 3.8, .8, 4750, 2.8, 1, 6800, 2, .8); Brush(o, r, 10.9, 1.1, 2900, .5, .1, 1.7); Ring(o, Hit(r, .32, 1, .9), 11, .85, p, r, 215, 12, .28, 430, 10, .45, 860, 8, .70, 1500, 6, .80, 2500, 4.2, .70, 3900, 2.8, .45, 6100, 1.6, .22); return o;
            case "silent": // 고무 완충재에 폭 닿는 소리
                o = Buf(170); Brush(o, r, 0, .05, 1900, .6, 6, 6); Brush(o, r, 6.8, .42, 950, .5, .5, 4); Ring(o, Hit(r, 1.05, .6, 1.6), 7, 1, p, r, 140, 14, .5, 238, 12, .85, 392, 9, 1, 640, 6.5, .9, 1050, 4, .6, 1750, 2.4, .25); return o;
            case "tok": // 처음 버전의 가벼운 톡
                o = Buf(70); Brush(o, r, 0, 1, 1250 * p, .9, .1, 5.9); return o;
            case "type": // 글쇠가 종이를 때리고 톱니가 한 칸 넘어가는 소리
                o = Buf(330); Ring(o, Hit(r, .3, .8, .6), 0, .28, p, r, 540, 8, .8, 1300, 7, 1, 2900, 5, .8); Brush(o, r, 15.9, 1.2, 2800, .5, .1, 3); Ring(o, Hit(r, .16, 1, 1.4), 16, 1, p, r, 168, 22, .32, 335, 17, .42, 790, 13, .60, 1610, 14, .70, 2480, 17, .75, 3720, 14, .65, 5350, 9, .45, 7400, 5, .28); Ring(o, Hit(r, .12, .8, .4), 58 + r.NextDouble() * 5, .30, p, r, 1900, 8, .5, 3300, 10, 1, 5100, 7, .9, 7900, 4, .5); return o;
            case "drop": // 맑은 물방울
                { o = Buf(420); double f = 620 + r.NextDouble() * 380; Brush(o, r, 0, .30, 4600, .7, .3, 2.2); Drop(o, 3, 1, f, .85, 42); Drop(o, 62 + r.NextDouble() * 22, .34, f * 1.42, .70, 26); Drop(o, 118 + r.NextDouble() * 30, .13, f * 1.9, .6, 18); return o; }
            default: // glass 유리잔을 손톱으로 톡 친 소리
                { o = Buf(900); double f = 1480 * (1 + (r.NextDouble() - .5) * .10); Ring(o, Hit(r, .11, .3, .3), 0, 1, 1, new Tuned(), f, 210, 1, f * 1.0035, 190, .6, f * 2.32, 130, .75, f * 2.326, 118, .40, f * 4.25, 70, .50, f * 6.63, 34, .30); return o; }
        }
    }
    static double[] Release(string id, Random r)
    {
        double p = 1 + (r.NextDouble() - .5) * .05; double[] o;
        switch (id)
        {
            case "thock": o = Buf(150); Brush(o, r, 3.9, .80, 2200, .5, .1, 2); Ring(o, Hit(r, .5, 1, 1), 4, 1, p, r, 240, 11, .32, 470, 10, .65, 790, 8, 1, 1330, 5.5, .95, 2150, 3.6, .60, 3400, 2.3, .28); return o;
            case "linear": o = Buf(150); Brush(o, r, 0, .05, 4600, .7, 4, 3); Brush(o, r, 5.9, 1.2, 4000, .5, .1, 1.4); Ring(o, Hit(r, .22, 1, .7), 6, 1, p, r, 330, 9, .25, 760, 8, .50, 1430, 6, .85, 2320, 4.6, 1, 3650, 3.2, .85, 5400, 2.1, .5, 7800, 1.2, .22); return o;
            case "tactile": o = Buf(150); Brush(o, r, 3.9, 1.0, 3200, .5, .1, 1.6); Ring(o, Hit(r, .30, 1, .8), 4, 1, p, r, 300, 10, .30, 640, 8, .65, 1130, 6.6, 1, 1900, 4.9, .90, 3050, 3.3, .65, 4700, 2.1, .32); return o;
            case "clicky": o = Buf(150); Ring(o, Hit(r, .14, .7, .35), 0, 1, p * 1.07, r, 2600, 4, .4, 3800, 3.6, .8, 5400, 2.6, 1, 7600, 1.7, .6); Ring(o, Hit(r, .6, 1, .8), 8, .8, p, r, 380, 9, .4, 880, 7, .7, 1650, 5, .8, 2700, 3.6, .55, 4100, 2.4, .3); return o;
            case "silent": o = Buf(130); Brush(o, r, 0, .06, 2100, .6, 5, 5); Brush(o, r, 4.9, .32, 1150, .5, .4, 3); Ring(o, Hit(r, .85, .6, 1.2), 5, 1, p, r, 200, 10, .5, 345, 8, .9, 580, 6, 1, 960, 4, .7, 1600, 2.4, .3); return o;
            case "type": o = Buf(170); Brush(o, r, 1.9, 1.0, 3300, .5, .1, 2); Ring(o, Hit(r, .22, .9, .8), 2, 1, p, r, 420, 10, .35, 980, 8, .7, 1900, 7, 1, 3300, 6, .85, 5200, 4, .55); return o;
            case "drop": { o = Buf(200); Drop(o, 1, 1, 1250 + r.NextDouble() * 400, .6, 20); return o; }
            default: return null;
        }
    }
    static readonly Dictionary<string, double[]> Mix = new Dictionary<string, double[]> // 누를 때 크기, 뗄 때 크기, 방 울림
    {
        { "thock", new[] { 1.0, .50, 1.0 } }, { "linear", new[] { .92, .50, .9 } }, { "tactile", new[] { .96, .50, .95 } }, { "clicky", new[] { 1.0, .62, .8 } }, { "silent", new[] { .55, .28, .7 } }, { "tok", new[] { .80, 0, .5 } }, { "type", new[] { 1.05, .45, 1.1 } }, { "drop", new[] { .90, .28, 1.9 } }, { "glass", new[] { .72, 0, 1.3 } }, { "mallet", new[] { .95, 0, 1.2 } }, { "box", new[] { .80, 0, 1.4 } }
    };
    public static Take Make(Voice v)
    {
        var k = Mix[v.Id]; var t = new Take(); if (v.Notes)
        {
            t.Down = new float[Store.Max][]; t.Up = new float[0][];
            for (int i = 0; i < Store.Max; i++)
            {
                var r = new Random(40 + i); double[] o; if (v.Id == "mallet") { double f = Note(i, 523.25), s = Math.Pow(523.25 / f, .7); o = Buf(900 * s + 80); Brush(o, r, 0, .10, 1500, .9, .3, 5); Ring(o, Hit(r, .34, .2, .5), 0, 1, 1, new Tuned(), f, 210 * s, 1, f * 4, 62 * s, .42, f * 9.9, 20 * s, .22); }
                else { double f = Note(i, 523.25), s = Math.Pow(523.25 / f, .5); o = Buf(1500 * s); Brush(o, r, 0, .035, 4200, 1, .3, 3); Ring(o, Hit(r, .10, .1, .3), 0, 1, 1, new Tuned(), f, 460 * s, 1, f * 2.002, 240 * s, .22, f * 6.27, 95 * s, .30, f * 17.55, 18 * s, .10); Ring(o, Hit(r, 1, .2, 1), 0, .5, 1, r, 310, 14, .3); }
                t.Down[i] = Finish(o, k[2], Lv * k[0]);
            }
            return t;
        }
        t.Down = Enumerable.Range(0, 6).Select(i => Finish(Press(v.Id, new Random(100 + i * 7)), k[2], Lv * k[0] * (1 + (i % 3 - 1) * .07))).ToArray();
        t.Up = k[1] == 0 ? new float[0][] : Enumerable.Range(0, 5).Select(i => Finish(Release(v.Id, new Random(500 + i * 7)), k[2], Lv * k[1] * (1 + (i % 3 - 1) * .08))).ToArray(); return t;
    }
    class Tuned : Random { public override double NextDouble() { return .5; } } // 음이 있는 소리는 높이를 흔들지 않는다
}

public static class Sound
{
    public static readonly Voice[] All =
    {
        new Voice("thock", "도각도각 (무접점)", true, true, false), new Voice("linear", "사각사각 (적축)", true, false, false), new Voice("tactile", "또각또각 (갈축)", true, true, false), new Voice("clicky", "딸깍딸깍 (청축)", true, true, false), new Voice("silent", "폭폭 (저소음)", true, false, false), new Voice("tok", "가벼운 톡 (처음 소리)", true, false, false),
        new Voice("type", "타자기", false, true, false), new Voice("drop", "물방울", false, false, false), new Voice("glass", "유리잔", false, false, false), new Voice("mallet", "실로폰 도레미", false, false, true), new Voice("box", "오르골 도레미", false, false, true)
    };
    public static readonly double[] Volumes = { .38, .75, 1.3 };
    public static double Trim = 1; // 검사할 때만 줄인다
    public static Voice Now { get { return All.FirstOrDefault(v => v.Id == Store.C.voice) ?? All[0]; } }

    class Cue { public string Id; public bool Up; public int Key; public double Pan, Vol; public long At; }
    class Live { public float[] D; public int P; public float L, R; }
    static readonly ConcurrentQueue<Cue> cues = new ConcurrentQueue<Cue>(); static readonly AutoResetEvent wake = new AutoResetEvent(false); static Thread th; static long until;
    static readonly Dictionary<string, Take> takes = new Dictionary<string, Take>(); static int lastD = -1, lastU = -1; static readonly Random rnd = new Random();
    public static int Played, Opened, Glitch; public static string Problem, Path = ""; public static int Way = 1; // 1 빠른 길, 0 어디서나 되는 길

    // 마우스가 독에 올라오면 소리 길을 미리 열어 첫 소리도 늦지 않게 한다
    public static void Warm() { if (!Store.C.sound) return; Interlocked.Exchange(ref until, Environment.TickCount + 5000L); Go(); }
    public static void Down(int key, double pan) { Add(false, key, pan); }
    public static void Up(int key, double pan) { Add(true, key, pan); }
    static void Add(bool up, int key, double pan) { if (!Store.C.sound) return; cues.Enqueue(new Cue { Id = Now.Id, Up = up, Key = key, Pan = pan, Vol = Volumes[Store.C.volume] * Trim, At = System.Diagnostics.Stopwatch.GetTimestamp() }); Warm(); }
    // 끌 때는 소리 장치를 먼저 얌전히 닫는다. 쓰는 도중에 프로그램이 끝나면 가끔 멈춘 채 남는다
    static volatile bool quit;
    public static void Stop() { quit = true; wake.Set(); if (th != null) th.Join(1500); }
    static void Go() { if (quit) return; if (th == null) { th = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "소리" }; th.SetApartmentState(ApartmentState.MTA); th.Start(); } wake.Set(); }

    static Take Get(string id) { Take t; if (takes.TryGetValue(id, out t)) return t; if (takes.Count >= 3) takes.Clear(); return takes[id] = Synth.Make(All.First(v => v.Id == id)); }
    static Live Start(Cue c)
    {
        var t = Get(c.Id); var l = c.Up ? t.Up : t.Down; if (l.Length == 0) return null; int i;
        if (All.First(v => v.Id == c.Id).Notes) i = Math.Max(0, c.Key) % l.Length; else { do i = rnd.Next(l.Length); while (l.Length > 1 && i == (c.Up ? lastU : lastD)); if (c.Up) lastU = i; else lastD = i; }
        Played++; return new Live { D = l[i], L = (float)(c.Vol * Math.Min(1, 1 - c.Pan)), R = (float)(c.Vol * Math.Min(1, 1 + c.Pan)) };
    }

    static void Loop()
    {
        while (true)
        {
            wake.WaitOne(); if (quit) return; if (Environment.TickCount - Interlocked.Read(ref until) > 0) continue;
            try { Run(); }
            catch (Exception e) { Problem = e.Message; Cue c; while (cues.TryDequeue(out c)) { } Thread.Sleep(400); } // 이어폰을 뽑는 등 장치가 바뀌면 다음에 다시 연다
        }
    }
    [DllImport("avrt.dll", CharSet = CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristics(string n, ref int i);
    public static int Keep = 720; // 미리 쌓아 두는 양(15ms). 적을수록 빠르고, 너무 적으면 끊긴다
    static bool boosted;
    static void Run()
    {
        if (!boosted) { boosted = true; try { int ix = 0; AvSetMmThreadCharacteristics("Pro Audio", ref ix); } catch (Exception) { } }
        Get(Now.Id); object o = null, ro = null; IntPtr fmt = IntPtr.Zero; IMMDevice dev = null; IMMDeviceEnumerator en = null; IAudioClient ac = null; var ev = new AutoResetEvent(false);
        try
        {
            en = (IMMDeviceEnumerator)new MMDeviceEnumerator(); Ok(en.GetDefaultAudioEndpoint(0, 0, out dev)); Guid g; int ch = 2; bool open = false; if (Way > 0) try { open = Quick(dev, out o, out ch); } catch (Exception) { } if (!open && o != null) { Marshal.ReleaseComObject(o); o = null; }
            if (!open) { g = typeof(IAudioClient).GUID; ch = 2; Ok(dev.Activate(ref g, 23, IntPtr.Zero, out o)); fmt = Format(); Ok(((IAudioClient)o).Initialize(0, 0x00040000u | 0x80000000u | 0x08000000u, 200000, 0, fmt, IntPtr.Zero)); Path = "보통 길"; } ac = (IAudioClient)o; uint size; Ok(ac.GetBufferSize(out size)); Ok(ac.SetEventHandle(ev.SafeWaitHandle.DangerousGetHandle())); g = typeof(IAudioRenderClient).GUID; Ok(ac.GetService(ref g, out ro)); var rc = (IAudioRenderClient)ro;
            IntPtr p; Ok(rc.GetBuffer(size, out p)); Ok(rc.ReleaseBuffer(size, 2)); Ok(ac.Start()); Opened++; Problem = null; var live = new List<Live>(); var mix = new float[size * 2]; var wide = ch == 2 ? null : new float[size * ch];
            while (true)
            {
                if (!ev.WaitOne(500)) throw new Exception("소리 장치가 멈춤"); uint pad; Ok(ac.GetCurrentPadding(out pad)); int n = Math.Min((int)size, Keep) - (int)pad; if (n <= 0) continue; if (pad == 0 && live.Count > 0) Glitch++;
                Cue c; while (cues.TryDequeue(out c)) { if ((System.Diagnostics.Stopwatch.GetTimestamp() - c.At) * 1000 / System.Diagnostics.Stopwatch.Frequency > 600) continue; var l = Start(c); if (l != null) live.Add(l); if (live.Count > 24) live.RemoveAt(0); }
                Array.Clear(mix, 0, n * 2);
                for (int k = live.Count - 1; k >= 0; k--) { var l = live[k]; int m = Math.Min(n, l.D.Length / 2 - l.P); for (int i = 0; i < m; i++) { mix[i * 2] += l.D[(l.P + i) * 2] * l.L; mix[i * 2 + 1] += l.D[(l.P + i) * 2 + 1] * l.R; } l.P += m; if (l.P >= l.D.Length / 2) live.RemoveAt(k); }
                for (int i = 0; i < n * 2; i++) { float x = mix[i]; if (x > .8f) mix[i] = .8f + .2f * (float)Math.Tanh((x - .8f) / .2f); else if (x < -.8f) mix[i] = -.8f + .2f * (float)Math.Tanh((x + .8f) / .2f); }
                Ok(rc.GetBuffer((uint)n, out p)); if (wide == null) Marshal.Copy(mix, 0, p, n * 2); else { Array.Clear(wide, 0, n * ch); for (int i = 0; i < n; i++) { wide[i * ch] = mix[i * 2]; wide[i * ch + 1] = mix[i * 2 + 1]; } Marshal.Copy(wide, 0, p, n * ch); } Ok(rc.ReleaseBuffer((uint)n, 0));
                if (quit) { ac.Stop(); return; } if (live.Count == 0 && cues.IsEmpty && Environment.TickCount - Interlocked.Read(ref until) > 0) { Thread.Sleep(40); ac.Stop(); return; }
            }
        }
        finally { if (fmt != IntPtr.Zero) Marshal.FreeHGlobal(fmt); foreach (var x in new[] { ro, o, dev, en }) if (x != null) Marshal.ReleaseComObject(x); ev.Dispose(); }
    }
    // 윈도우 10부터 있는 짧은 간격 길. 장치가 48kHz 실수 형식일 때만 쓴다
    static bool Quick(IMMDevice dev, out object o, out int ch)
    {
        ch = 2; Guid g = typeof(IAudioClient3).GUID; if (dev.Activate(ref g, 23, IntPtr.Zero, out o) < 0) return false; var a = (IAudioClient3)o; var pr = new AudioProps { Size = 16, Category = 5, Options = 0 }; a.SetClientProperties(ref pr);
        IntPtr f; if (a.GetMixFormat(out f) < 0) return false;
        try
        {
            int tag = Marshal.ReadInt16(f, 0) & 0xFFFF, rate = Marshal.ReadInt32(f, 4), bits = Marshal.ReadInt16(f, 14); ch = Marshal.ReadInt16(f, 2); bool real = tag == 3 || tag == 0xFFFE && Marshal.ReadInt32(f, 24) == 3; if (rate != Synth.R || bits != 32 || !real || ch < 2) return false;
            uint d, u, lo, hi; if (a.GetSharedModeEnginePeriod(f, out d, out u, out lo, out hi) < 0) return false; uint n = Math.Max(lo, 144 / Math.Max(1, u) * u); if (n < lo || n > hi) n = d; if (a.InitializeSharedAudioStream(0x00040000u, n, f, IntPtr.Zero) < 0) return false; uint bs; a.GetBufferSize(out bs); Path = "빠른 길 " + bs + " " + n + "/" + lo + "~" + d + " 채널 " + ch; return true;
        }
        finally { Marshal.FreeCoTaskMem(f); }
    }
    static void Ok(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
    public static IntPtr Format() // 48kHz, 좌우, 32비트 실수
    {
        IntPtr f = Marshal.AllocHGlobal(18); Marshal.WriteInt16(f, 0, 3); Marshal.WriteInt16(f, 2, 2); Marshal.WriteInt32(f, 4, Synth.R); Marshal.WriteInt32(f, 8, Synth.R * 8); Marshal.WriteInt16(f, 12, 8); Marshal.WriteInt16(f, 14, 32); Marshal.WriteInt16(f, 16, 0); return f;
    }
}

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] public class MMDeviceEnumerator { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr all); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMMDevice { [PreserveSig] int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAudioClient
{
    [PreserveSig] int Initialize(int share, uint flags, long buffer, long period, IntPtr format, IntPtr session); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long t); [PreserveSig] int GetCurrentPadding(out uint n); [PreserveSig] int IsFormatSupported(int share, IntPtr f, out IntPtr near); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a, out long b);
    [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAudioRenderClient { [PreserveSig] int GetBuffer(uint n, out IntPtr p); [PreserveSig] int ReleaseBuffer(uint n, uint flags); }
[StructLayout(LayoutKind.Sequential)] public struct AudioProps { public int Size, Offload, Category, Options; }
[ComImport, Guid("7ED4EE07-8E67-4CD4-8C1A-2B7A5987AD42"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAudioClient3
{
    [PreserveSig] int Initialize(int share, uint flags, long buffer, long period, IntPtr format, IntPtr session); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long t); [PreserveSig] int GetCurrentPadding(out uint n); [PreserveSig] int IsFormatSupported(int share, IntPtr f, out IntPtr near); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a, out long b);
    [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [PreserveSig] int IsOffloadCapable(int cat, out int yes); [PreserveSig] int SetClientProperties(ref AudioProps p); [PreserveSig] int GetBufferSizeLimits(IntPtr f, int ev, out long lo, out long hi);
    [PreserveSig] int GetSharedModeEnginePeriod(IntPtr f, out uint def, out uint unit, out uint lo, out uint hi); [PreserveSig] int GetCurrentSharedModeEnginePeriod(out IntPtr f, out uint n); [PreserveSig] int InitializeSharedAudioStream(uint flags, uint period, IntPtr f, IntPtr session);
}
