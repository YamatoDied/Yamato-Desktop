using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using Microsoft.Win32;

namespace Yamato;

/// <summary>Windows: the desktop passes between the web version (YamatoDesktop.exe) and this program. Only one of them may live behind the icons.</summary>
sealed partial class Win
{
    const string WEB = "YamatoDesktop";

    /// <summary>the web version runs: ask it to quit (it puts the icons and the taskbar back itself), remember its exe; it no longer starts with Windows</summary>
    public override void TakeOver(Config c)
    {
        Process[] l = Process.GetProcessesByName(WEB);
        try
        {
            if (l.Length > 0)
            {
                try { string exe = l[0].MainModule?.FileName; if (!string.IsNullOrEmpty(exe)) c.Html = exe; } catch (Exception) { }
                bool asked = false; for (int port = 38417; port < 38437 && !asked; port++) asked = Post(port, "/__quit");
                var t = Stopwatch.StartNew(); foreach (Process p in l) { try { if (!p.WaitForExit(Math.Max(0, 10000 - (int)t.ElapsedMilliseconds))) { Log.Add("the web version did not quit in 10 s: stopped"); p.Kill(); p.WaitForExit(3000); } } catch (Exception) { } }
                Log.Add($"took the desktop over from the web version ({(asked ? "it quit by itself" : "no answer")}, {t.ElapsedMilliseconds} ms)");
                System.Threading.Thread.Sleep(400);   // Explorer redraws the desktop without its windows
            }
        }
        finally { foreach (Process p in l) p.Dispose(); }
        using var k = Registry.CurrentUser.CreateSubKey(RUN);
        if (k.GetValue(WEB) is string s) { c.HtmlAuto = true; if (c.Html == "") c.Html = s.Trim('"'); k.DeleteValue(WEB, false); Log.Add("the web version no longer starts with Windows"); }
    }
    /// <summary>back to the web version: it starts again (and with Windows, if it did before), this program leaves</summary>
    public override bool GiveBack(Config c)
    {
        if (c.Html == "" || !File.Exists(c.Html)) { Log.Add("the web version was not found: " + c.Html); return false; }
        using (var k = Registry.CurrentUser.CreateSubKey(RUN)) { if (c.HtmlAuto) k.SetValue(WEB, "\"" + c.Html + "\""); k.DeleteValue("YamatoCore", false); }
        Dispose();   // tray icon and mouse hook away before the web version makes its own
        try { using var p = Process.Start(new ProcessStartInfo("explorer.exe", "\"" + c.Html + "\"") { UseShellExecute = false }); } catch (Exception e) { Log.Add("the web version did not start: " + e.Message); return false; }
        return true;
    }

    static bool Post(int port, string path)
    {
        try
        {
            using var s = new TcpClient(); if (!s.ConnectAsync("127.0.0.1", port).Wait(250)) return false; s.ReceiveTimeout = 1500; s.SendTimeout = 1500;
            NetworkStream n = s.GetStream(); byte[] q = Encoding.ASCII.GetBytes($"POST {path} HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\nX-YD: 1\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"); n.Write(q);
            byte[] b = new byte[64]; int got = n.Read(b, 0, b.Length); return got > 12 && Encoding.ASCII.GetString(b, 0, got).Contains(" 200 ");
        }
        catch (Exception) { return false; }
    }
}
