using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Settings page "Clock": designs and options of the big clock.</summary>
sealed partial class Panel
{
    float ClockPage()
    {
        float y = 70 - scroll; AppearanceTabs(ref y); var (a0, b0) = desk.Colors(app.Views[0]); Widget clk = Widget.Get("clock"); int[] order = global::Yamato.Clock.LookOrder;
        c.Text(T("Великий годинник над віджетами. Вигляд не залежить від стилю віджетів, крім першого.", "The big clock over the widgets. Its look does not follow the widget style, but the first one."), X0 + 2, y + 14, 13, Theme.InkSecondary, 1, 0, WW); y += 34;
        float tw = (WW - 12) / 2, th = 116;
        for (int k = 0; k < order.Length; k++)
        {
            int n = order[k]; float x = X0 + k % 2 * (tw + 12), ty = y + k / 2 * (th + 42); bool on = C.ClockLook == n;
            float h = ui.Button(c, "ck" + n, x, ty, tw, th + 32, () => { C.ClockLook = n; app.Save(); app.Animate(.5); });
            c.Rect(x, ty, tw, th, Theme.RadiusPanel, Theme.BgElevated); global::Yamato.Clock.Force = n; try { Mini(clk, x + 10, ty + 8, tw - 20, th - 16, 4, 1, a0, b0); } finally { global::Yamato.Clock.Force = -1; }
            if (on) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusPanel + 2, 2f, Theme.AccentCyan); else if (h > 0) c.Line(x, ty, tw, th, Theme.RadiusPanel, 1.2f, Col.A(Theme.BorderHairline, .6f + h));
            c.Text(C.En ? global::Yamato.Clock.LookEn[n] : global::Yamato.Clock.LookUa[n], x + tw / 2, ty + th + 23, 13.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, tw);
        }
        y += (order.Length + 1) / 2 * (th + 42) + 6; Head(T("Час", "Time"), ref y);
        Pick("h12", T("Формат", "Format"), new (string, bool, Action)[] { ("24", !C.H12, () => { C.H12 = false; app.Save(); }), ("12", C.H12, () => { C.H12 = true; app.Save(); }) }, ref y); Switch("sec", T("Секунди", "Seconds"), "", C.Sec, () => { C.Sec = !C.Sec; app.Save(); }, ref y); return y;
    }
}
