using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Settings page "Sound & visuals": the spectrum on the screen.</summary>
sealed partial class Panel
{
    float VizPage()
    {
        float y = 70 - scroll; AppearanceTabs(ref y);
        (string, bool, Action)[] P(string[] ua, string[] en, Func<int> cur, Action<int> set) { string[] n = C.En ? en : ua; var l = new (string, bool, Action)[n.Length]; for (int i = 0; i < n.Length; i++) { int q = i; l[i] = (n[i], cur() == q, () => { set(q); app.Save(); }); } return l; }
        Switch("wmus", T("Шпалери реагують на музику", "Wallpapers react to music"), T("вимкнено: шпалери спокійні. «Крапки» й «Еквалайзер» грають завжди", "off: wallpapers stay calm. “Dots” and “Equalizer” always play"), C.WallMusic, () => { C.WallMusic = !C.WallMusic; app.Save(); }, ref y);
        Pick("viz", T("Спектр на екрані", "Spectrum on the screen"), P(Viz.Ua, Viz.En, () => C.VizStyle, q => C.VizStyle = q), ref y);
        if (C.VizStyle > 0 && More("viz", ref y))
        {
            Pick("vizp", T("Де", "Where"), P(Viz.PosUa, Viz.PosEn, () => C.VizPos, q => C.VizPos = q), ref y);
            Pick("vizc", T("Кольори", "Colours"), P(Viz.ColUa, Viz.ColEn, () => C.VizCol, q => C.VizCol = q), ref y);
            Switch("vizm", T("Бас посередині", "Bass in the middle"), T("вимкнено: зліва направо від низьких до високих", "off: left to right, low to high"), C.VizMirror, () => { C.VizMirror = !C.VizMirror; app.Save(); }, ref y);
            Num("vizh", T("Висота", "Height"), C.VizH, 8, 60, "%", v => C.VizH = (int)v, ref y);
            Num("vizn", T("Кількість смужок", "Number of bars"), C.VizCount, 16, 160, "", v => C.VizCount = (int)v, ref y);
            Num("vizg", T("Чутливість", "Sensitivity"), C.VizGain, 30, 250, "%", v => C.VizGain = (int)v, ref y);
            Num("viza", T("Прозорість", "Opacity"), C.VizAlpha, 20, 100, "%", v => C.VizAlpha = (int)v, ref y);
        }
        return y;
    }
}
