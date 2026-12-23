// 시작점
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;

[assembly: AssemblyTitle("gomi dock")]
[assembly: AssemblyProduct("gomi dock")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

public static class Program
{
    public static Dock D;
    [STAThread]
    public static void Main(string[] a)
    {
        AppContext.SetSwitch("Switch.System.Windows.Input.Stylus.DisableStylusAndTouchSupport", true); // 끌 때 펜 장치를 기다리다 멈추는 일을 막는다. 터치는 마우스처럼 그대로 된다
        int s = Array.IndexOf(a, "--settings"); string file = s >= 0 && s + 1 < a.Length ? Path.GetFullPath(a[s + 1]) : null, id = file == null ? "GomiDock" : "GomiDock-" + Math.Abs(file.ToLowerInvariant().GetHashCode());
        bool first; using (var mx = new Mutex(true, "Local\\" + id, out first)) using (var ev = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\" + id + "-show"))
        {
            if (!first) { ev.Set(); return; } // 이미 켜져 있으면 그것을 앞으로 부른다
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += (o, e) => { Log(e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (o, e) => Log(e.ExceptionObject as Exception);
            using (var t = Art.Res("theme.xaml")) app.Resources = (ResourceDictionary)XamlReader.Load(t);
            app.Startup += (o, e) =>
            {
                Store.Load(file); D = new Dock(); D.Start(); if (file == null) Shell.FixAutoStart();
                var w = new Thread(() => { while (true) { ev.WaitOne(); app.Dispatcher.BeginInvoke(new Action(() => D.Bring())); } }); w.IsBackground = true; w.Start();
#if TEST
                Test.Start(a);
#endif
            };
            app.Exit += (o, e) => Sound.Stop();
            app.Run(); GC.KeepAlive(mx);
        }
    }
    static void Log(Exception e)
    {
        try { File.AppendAllText(Path.Combine(Path.GetDirectoryName(Store.FilePath ?? Path.GetTempPath()), "gomi dock 오류 기록.txt"), DateTime.Now + "\r\n" + e + "\r\n\r\n"); } catch (Exception) { }
    }
}
