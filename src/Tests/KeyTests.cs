using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>L1: the keyboard hook of the open search gets made-up key presses directly. Nothing is typed on the real computer; the state of Ctrl, Alt and Shift is made up too</summary>
sealed unsafe partial class Win
{
    internal static void KeyChecks(Action<bool, string> check)
    {
        var w = new Win(); w.IsolateTests(); var pal = new View { Kind = "pal", Id = "pal" }; Held = new HashSet<int>();
        const uint ENTER = 0x0D, BACK = 0x08, CTRL = 0x11, ALT = 0x12, SHIFT = 0x10;
        bool Send(uint vk, bool down, uint flags = 0, uint scan = 0) { var k = new KB { Vk = vk, Scan = scan, Flags = flags }; return w.Key(down ? 0x100 : 0x101, &k); }
        string Took() { lock (w.queue) { string s = ""; while (w.queue.Count > 0) { var q = w.queue.Dequeue(); s += (s == "" ? "" : " ") + q.e + q.n; } return s; } }
        try
        {
            check(!Send('A', true) && !Send('A', false) && Took() == "", "Keys: with no list open every key goes to the program in front");

            w.Keys(pal);
            check(Send(ENTER, true) && Send(ENTER, false) && Took() == "Char13" && Send(0x28, true) && Send(0x28, false) && Took() == "Key8", "Keys: the open search takes Enter and the arrows, press and release");
            check(Send('1', true) && Send('1', false) && Took() is "Char49", "Keys: a digit is typed into the search");
            check(!Send(0x20, false) && Took() == "", "Keys: the release of a key pressed before the search opened still reaches the program (no stuck Space after Alt+Space)");

            Held.Add((int)CTRL);
            check(Send('X', true) && Send('X', false) && Send('W', true) && Send('W', false) && Took() == "", "Keys: Ctrl+X and Ctrl+W do nothing to the program behind the search");
            check(Send('V', true) && Send('C', true) && Send('A', true) && Send(BACK, true) && Send(ENTER, true) && Took() == "Char22 Char3 Char1 Char127 Char10", "Keys: Ctrl+V, C, A, Backspace and Enter belong to the search");
            foreach (uint vk in new uint[] { 'V', 'C', 'A', BACK, ENTER }) Send(vk, false);
            Held.Add((int)SHIFT); check(!Send(0x1B, true) && Took() == "", "Keys: Ctrl+Shift+Esc still opens Task Manager"); check(!Send('Y', true) && Took() == "", "Keys: Ctrl+Shift+letter stays a global shortcut"); Held.Clear();

            Held.Add((int)ALT); w.Keys(pal);
            check(!Send(0x09, true) && !Send(0x20, true) && Took() == "", "Keys: Alt+Tab and Alt+Space are left to Windows");
            check(Send('5', true) && Send('5', false) && Took() == "Char53", "Keys: the first letter counts even while Alt of Alt+Space is still down");
            w.keysAt -= 5000; w.keysFront = W32.GetForegroundWindow(); check(!Send('5', true) && Took() == "", "Keys: later Alt+letter belongs to the program again");
            check(Send(0x73, true) && Send(0x73, false) && Took() == "Leave2", "Keys: Alt+F4 closes the search and not the program behind it"); Held.Clear();

            check(Send(0xE7, true, 0x10, 'ї') && Send(0xE7, false, 0x10, 'ї') && Took() == "Char" + (int)'ї', "Keys: the touch keyboard and remote control type into the search");
            check(!Send(0xE8, true, 0x10) && !Send(0xFC, true, 0x10) && !Send(0x5B, false, 0x10) && Took() == "", "Keys: our own mask keys are not typed");

            Send(ENTER, true); Took(); w.Keys(null);
            check(Send(ENTER, true) && Send(ENTER, true) && Took() == "" && Send(ENTER, false) && !Send(ENTER, true) && !Send(ENTER, false), "Keys: a held Enter does not run on into the program that was started");

            var qp = new View { Kind = "qp" }; w.Keys(qp);
            check(!Send('Q', true) && !Send(0x1B, true, 0x10) && Send(0x1B, true) && Send(0x1B, false) && Took() == "Key6", "Keys: Quick Panel takes only a real Esc"); w.Keys(null);

            // the list of windows before a start: every window that is open now has to be in it, or a wrong one would come to the front
            var t = new WinTasks(w); check(t.KnowsOpenWindows(out int n), $"Tasks: the {n} windows open now do not count as the window of a program just started");
        }
        finally { Held = null; w.keysV = null; }
    }
    static HashSet<int> Held;   // which of Ctrl, Alt, Shift are down in the test; null = ask Windows
}

sealed unsafe partial class WinTasks
{
    internal bool KnowsOpenWindows(out int n) { Expect(); raising = false; Scan(); n = Wins.Count; return Wins.TrueForAll(x => before.Contains(x.H)); }
}
