using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Yamato;

/// <summary>an open window the dock shows</summary>
sealed class TWin { public nint H; public string Title = "", G = ""; public bool Min, Act; }
/// <summary>a program with open windows: Pins = the programs of the list that start it</summary>
sealed class TGroup { public string Id = "", Name = "", Exe = "", Aum = ""; public string[] Pins = Array.Empty<string>(); public string Path => Aum.Contains('!') ? @"shell:AppsFolder\" + Aum : Exe; }
/// <summary>a program that can be started: a shortcut of the Start menu or the desktop, a Store program, a file the user added</summary>
sealed class TApp { public string Id = "", Name = "", Path = "", Kind = ""; }
/// <summary>where the sound plays: Kind 0 speakers, 1 headphones, 2 a screen</summary>
sealed class TOut { public string Id = "", Name = ""; public bool Def; public int Kind; }
sealed class TLang { public nint Hkl; public string Code = "", Name = ""; }
/// <summary>a program that makes sound (one line of the volume mixer): Id = the process ids it is set by (a browser has several), Sys = the sounds of Windows itself</summary>
sealed class TMix { public string Id = "", Name = ""; public float Vol = 1; public bool Mute, Sys, Active; }
/// <summary>a Wi-Fi network around: Sig 0..100, Cur = connected now, Known = Windows has its password (one click connects)</summary>
sealed class TNet { public string Name = ""; public int Sig; public bool Cur, Known; }

/// <summary>What the dock and the top bar show of the system. One quiet thread asks, only for what is on the screen. Windows: WinTasks.cs</summary>
abstract class TaskSys
{
    public volatile List<TWin> Wins = new(); public volatile Dictionary<string, TGroup> Groups = new(); public volatile List<TApp> Apps = new();
    public volatile List<TOut> Outs = new(); public volatile float Vol = -1; public volatile bool Mute;
    public volatile List<TLang> Langs = new(); public volatile int Lang = -1;
    public volatile int Net = -1;                       // 0 nothing, 1 cable, 2 Wi-Fi
    public volatile int Bat = -1; public volatile bool BatAc = true;   // the laptop battery in percent (-1 = none), on the charger
    public volatile bool Fresh;                         // something changed: draw again
    public volatile bool Live, Sound;                   // wanted now: the windows (the dock is seen), the sound and the rest (the bar is seen)
    public volatile (string id, string path)[] Pins = Array.Empty<(string, string)>();   // the pinned programs: they are matched with the open windows too

    public abstract void Start();
    public abstract void Ask(string what);              // "apps", "snd", "net", "wins": at once
    public abstract void Do(string a, nint h);          // "show", "min", "close"; "desk" (h = 0) = hide / show all windows (Win + D)
    public abstract void Launch(string path);
    public virtual void Tool(string file, string args) { }   // a Windows tool (Task Manager, Settings page, power command): starts it directly
    public abstract void Want(string key, string path); // an icon: comes later through Take
    public abstract bool Take(out string key, out Pix p);
    public abstract void SetVol(float v);
    public abstract void SetMute(bool m);
    public abstract void UseOut(string id);
    public abstract void UseLang(int i);
    public abstract void Open(string what);             // "sound", "net", "nets", "bt", "notif", "power", "lang", "tray" (the hidden icons of the Windows taskbar for a few seconds)
    public volatile List<TMix> Mix = new();             // the volume mixer: every program that makes sound (ScanMix fills it, at most once a second)
    public virtual void ScanMix() { }
    public virtual void SetMix(string id, float vol, bool mute) { }   // the volume of one program (id of TMix)
    public volatile List<TNet> Nets = new(); public volatile bool NetsBusy;   // the Wi-Fi networks around (ScanNets fills them), a scan is running
    public virtual void ScanNets() { }                  // asks for the list: it comes in Nets, then Fresh
    public virtual void Connect(string name) { }        // connects to a network Windows knows
    public abstract string AddPath(string path, string name);   // a file the user picked joins the list: its id
    public abstract bool Hidden(string what);           // "bar" = the Windows taskbar, "icons" = the desktop icons
    public abstract void Hide(string what, bool on);
    public abstract void Restore();                     // the program ends: what it hid comes back

    /// <summary>the id of a program: the same numbers the web version gives (its pins can be read)</summary>
    public static string Hash(string s) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(s.ToLowerInvariant())), 0, 6).ToLowerInvariant();
}
