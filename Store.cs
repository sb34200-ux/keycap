// 설정: 키캡마다 무엇을 열고 어떻게 보일지. 프로그램 옆 파일 하나에 저장한다
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

public class Target
{
    public string kind { get; set; }   // app(설치된 앱) | path(파일, 폴더, 실행 파일) | url(사이트, 윈도우 주소)
    public string value { get; set; }
    public string name { get; set; }
    public string args { get; set; }
}

public class KeyCfg
{
    public string name { get; set; }
    public string color { get; set; }  // 준비된 색 이름 또는 #RRGGBB
    public string look { get; set; }   // app | line | text | image
    public string icon { get; set; }
    public string text { get; set; }
    public string image { get; set; }
    public List<Target> open { get; set; }
    public KeyCfg() { name = "빈 키캡"; color = "cream"; look = "line"; icon = ""; text = ""; image = ""; open = new List<Target>(); }
}

public class Cfg
{
    public List<KeyCfg> keys { get; set; }
    public double cx { get; set; }     // 화면 너비에서 가운데 위치 0~1
    public double by { get; set; }     // 작업 표시줄 위로 띄운 거리
    public string monitor { get; set; }
    public int size { get; set; }      // 0 작게 1 보통 2 크게
    public int mode { get; set; }      // 0 창이 가리면 비켜 있기 1 늘 맨 위 2 바탕화면에만
    public bool sound { get; set; }
    public string voice { get; set; }  // 소리 종류
    public int volume { get; set; }    // 0 작게 1 보통 2 크게
    public Cfg() { keys = new List<KeyCfg>(); cx = .5; by = 10; monitor = ""; size = 1; mode = 0; sound = true; voice = "thock"; volume = 1; }
}

public static class Store
{
    public const int Max = 14;
    public static readonly string[] Colors = { "white", "cream", "butter", "apricot", "rose", "lavender", "sky", "mint", "sage", "moss", "coral", "wine", "blue", "navy", "charcoal" };
    public static readonly string[] ColorNames = { "백자", "크림", "버터", "살구", "분홍", "라벤더", "하늘", "민트", "세이지", "이끼", "산호", "와인", "파랑", "남색", "차콜" };
    public static readonly string[] ColorHex = { "#F3EFE7", "#E8DECE", "#ECD894", "#E5B295", "#E8BFC0", "#C6BFDC", "#B5CBD8", "#A9D3C8", "#B3CAAE", "#8B9A6B", "#DC8672", "#7D4A50", "#5F86AB", "#3F4E68", "#4D4745" };
    public static bool Mine(string c) { return c != null && System.Text.RegularExpressions.Regex.IsMatch(c, "^#[0-9A-Fa-f]{6}$"); }
    public static string Hex(string c) { int i = Array.IndexOf(Colors, c); return i >= 0 ? ColorHex[i] : Mine(c) ? c : ColorHex[1]; }
    public static Cfg C;
    public static string FilePath;
    public static event Action Changed;
    static readonly Stack<string> undo = new Stack<string>();
    static readonly JavaScriptSerializer J = new JavaScriptSerializer();

    public static void Load(string custom)
    {
        FilePath = custom ?? Pick();
        try { if (File.Exists(FilePath)) C = Clean(J.Deserialize<Cfg>(File.ReadAllText(FilePath, Encoding.UTF8))); }
        catch (Exception)
        {
            // 읽을 수 없는 설정은 지우지 않고 옆에 남겨 둔다
            try { File.Copy(FilePath, Path.Combine(Path.GetDirectoryName(FilePath), "gomi dock 설정 (읽을 수 없던 파일).json"), true); } catch (Exception) { }
        }
        if (C == null) { C = First(); Save(); }
    }

    static string Pick()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory, here = Path.Combine(dir, "gomi dock 설정.json");
        try { Inherit(here, Path.Combine(dir, "키캡 독 설정.json"), Path.Combine(dir, "..", "키캡 독", "키캡 독 설정.json")); using (new FileStream(here, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite)) { } if (new FileInfo(here).Length == 0) File.Delete(here); return here; }
        catch (Exception) { }
        string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GomiDock");
        Directory.CreateDirectory(d); return Path.Combine(d, "gomi dock 설정.json");
    }
    // 예전 이름(키캡 독)으로 쓰던 설정이 있으면 가장 최근 것을 이어받는다. 예전 파일은 그대로 둔다
    public static void Inherit(string here, params string[] old)
    {
        if (File.Exists(here)) return; var f = old.Where(File.Exists).OrderByDescending(x => File.GetLastWriteTimeUtc(x)).FirstOrDefault(); if (f != null) File.Copy(f, here);
    }

    static Cfg Clean(Cfg c)
    {
        if (c == null || c.keys == null) return null;
        c.keys = c.keys.Where(k => k != null).Take(Max).ToList();
        foreach (var k in c.keys)
        {
            k.open = (k.open ?? new List<Target>()).Where(t => t != null && !string.IsNullOrEmpty(t.value)).ToList();
            if (!Colors.Contains(k.color) && !Mine(k.color)) k.color = "cream";
            if (k.name == null) k.name = ""; if (k.icon == null) k.icon = ""; if (k.text == null) k.text = ""; if (k.image == null) k.image = "";
        }
        if (c.keys.Count == 0) c.keys.Add(new KeyCfg());
        if (!(c.cx >= 0 && c.cx <= 1)) c.cx = .5; if (!(c.by >= -40 && c.by < 6000)) c.by = 10; c.size = Math.Max(0, Math.Min(2, c.size)); c.mode = Math.Max(0, Math.Min(2, c.mode)); c.volume = Math.Max(0, Math.Min(2, c.volume)); if (!Sound.All.Any(v => v.Id == c.voice)) c.voice = Sound.All[0].Id;
        return c;
    }

    // 처음 켰을 때: 견본 1번과 같은 배열. 모두 이 PC에 있는 것으로 채운다
    static Cfg First()
    {
        var c = new Cfg();
        Func<string, string, string, string, string, string, KeyCfg> K = (n, ic, col, kind, val, real) => { var k = new KeyCfg { name = n, icon = ic, color = col }; k.open.Add(new Target { kind = kind, value = val, name = real }); return k; };
        c.keys.Add(K("파일", "folder", "cream", "path", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "파일 탐색기"));
        var web = Shell.FindApp("Google Chrome", "Microsoft Edge", "Whale", "네이버 웨일", "Firefox");
        c.keys.Add(web != null ? K("인터넷", "globe", "cream", "app", web.Id, web.Name) : K("인터넷", "globe", "cream", "url", "https://www.google.com", "구글"));
        c.keys.Add(K("문서", "file-text", "cream", "path", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "문서 폴더"));
        var mus = Shell.FindApp("미디어 플레이어", "Media Player");
        c.keys.Add(mus != null ? K("음악", "music", "sage", "app", mus.Id, mus.Name) : K("음악", "music", "sage", "path", Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "음악 폴더"));
        c.keys.Add(K("일정", "calendar", "cream", "url", "https://calendar.google.com", "구글 캘린더"));
        var memo = Shell.FindApp("메모장", "Notepad"); c.keys.Add(memo != null ? K("메모", "pencil", "cream", "app", memo.Id, memo.Name) : K("메모", "pencil", "cream", "path", Path.Combine(Environment.SystemDirectory, "notepad.exe"), "메모장"));
        c.keys.Add(K("설정", "settings", "cream", "url", "ms-settings:", "윈도우 설정"));
        return c;
    }

    public static bool CanUndo { get { return undo.Count > 0; } }
    // 바꾸기 직전의 모습을 기억해 두고 바꾼다
    public static void Edit(Action<Cfg> f)
    {
        undo.Push(J.Serialize(C.keys)); f(C); Save(); Fire();
    }
    public static void Undo()
    {
        if (undo.Count == 0) return;
        C.keys = J.Deserialize<List<KeyCfg>>(undo.Pop()); Save(); Fire();
    }
    public static void Fire() { if (Changed != null) Changed(); }
    public static void Save()
    {
        try
        {
            string tmp = FilePath + ".tmp"; File.WriteAllText(tmp, Pretty(J.Serialize(C)), new UTF8Encoding(false));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
        }
        catch (Exception) { }
    }
    static string Pretty(string s)
    {
        var b = new StringBuilder(); int d = 0; bool q = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i]; if (c == '"' && (i == 0 || s[i - 1] != '\\' || (i > 1 && s[i - 2] == '\\'))) q = !q;
            if (!q && (c == '{' || c == '[')) { b.Append(c); if (s[i + 1] == '}' || s[i + 1] == ']') { b.Append(s[++i]); continue; } b.Append('\n').Append(' ', ++d * 2); }
            else if (!q && (c == '}' || c == ']')) b.Append('\n').Append(' ', --d * 2).Append(c);
            else if (!q && c == ',') b.Append(c).Append('\n').Append(' ', d * 2);
            else b.Append(c);
        }
        return b.ToString();
    }

    // 새로 넣은 것에 맞춰 이름과 그림을 정한다
    public static void Fit(KeyCfg k, Target t)
    {
        k.name = t.name; k.text = ""; k.image = "";
        if (t.kind == "url") { k.look = "line"; k.icon = t.value.StartsWith("ms-settings") ? "settings" : "globe"; }
        else if (t.kind == "path" && Directory.Exists(t.value)) { k.look = "line"; k.icon = "folder"; }
        else { k.look = "app"; k.icon = ""; }
    }
}
