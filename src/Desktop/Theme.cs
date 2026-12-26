using System;

namespace Yamato;

/// <summary>Semantic colour palette for Yamato Desktop 2.0. Supports swapping to a future light theme without rewriting components.</summary>
sealed class PaletteTheme
{
    public bool IsDark = true, Clear;   // Clear: the menus and the panels over the desktop are clear glass (Look.Glass)

    // Surfaces
    public uint BgVoid = 0xFF080B10;
    public uint BgBase = 0xFF0D1118;
    public uint BgElevated = 0xFF141A24;
    public uint BgSurfaceCard = 0xD8111620;
    public uint BgSurfaceWidget = 0xB810151F;
    public uint BgSurfaceSubtle = 0x10FFFFFF;
    public uint BgSurfaceHover = 0x1CFFFFFF;
    public uint BgSurfacePressed = 0x28FFFFFF;

    // Brand & interactive accents
    public uint AccentCyan = 0xFF22D3EE;
    public uint AccentCyanSoft = 0x2922D3EE;
    public uint AccentViolet = 0xFF8B5CF6;
    public uint AccentVioletSoft = 0x248B5CF6;

    // Ink & borders
    public uint InkPrimary = 0xF4F4F7FC;
    public uint InkSecondary = 0xB8CBD5E1;
    public uint InkMuted = 0xFF9BAEC3;
    public uint InkOnAccent = 0xFF081018;
    public uint InkLightBg = 0xF210141C;
    public uint BorderHairline = 0x1EFFFFFF;
    public uint BorderSubtle = 0x12FFFFFF;
    public uint BorderFocus = 0xCC22D3EE;

    // Semantic statuses
    public uint StatusOk = 0xFF34D399;
    public uint StatusWarn = 0xFFFBBF24;
    public uint StatusError = 0xFFF87171;

    // 2.1 additions: deeper and raised graphite steps and the hairline slab (see DESIGN_SYSTEM_2.1.md)
    public uint BgAbyss = 0xFF070A0F;
    public uint BgRaised = 0xFF161D2B;
    public uint SlabFill = 0xC00D1118;
    public uint SlabHairline = 0x16FFFFFF;
    public uint SpecularTop = 0x26FFFFFF;

    // Glass tint overlays (cold graphite for L1 widgets and L2 command surfaces)
    public uint GlassTintL1 = 0x8C10151F;
    public uint GlassTintL2 = 0xBE111620;

    public static readonly PaletteTheme GraphiteDark = new();
    /// <summary>the code style: black, light grey letters, visible thin frames, one accent (Theme.CodeColours)</summary>
    public static readonly PaletteTheme CodeDark = new()
    {
        BgVoid = 0xFF000000, BgBase = 0xFF050607, BgElevated = 0xFF0D0F12, BgSurfaceCard = 0xF0060709, BgSurfaceWidget = 0xF0050607,
        BgSurfaceSubtle = 0x0FFFFFFF, BgSurfaceHover = 0x20FFFFFF, BgSurfacePressed = 0x30FFFFFF,
        InkPrimary = 0xFFF0F4F2, InkSecondary = 0xFFB2BCB7, InkMuted = 0xFF87928C, InkOnAccent = 0xFF000000,
        BorderHairline = 0x30FFFFFF, BorderSubtle = 0x22FFFFFF, BgAbyss = 0xFF000000, BgRaised = 0xFF111417, SlabFill = 0xF0060709, SlabHairline = 0x30FFFFFF, SpecularTop = 0,
        GlassTintL1 = 0xE0050607, GlassTintL2 = 0xF0050607
    };
    /// <summary>the glass style: white letters straight on clear glass</summary>
    public static readonly PaletteTheme GlassDark = new()
    {
        Clear = true, BgElevated = 0xF0232A36, BgSurfaceCard = 0x30FFFFFF, BgSurfaceWidget = 0x24FFFFFF,
        BgSurfaceSubtle = 0x24FFFFFF, BgSurfaceHover = 0x38FFFFFF, BgSurfacePressed = 0x48FFFFFF,
        InkPrimary = 0xFFFFFFFF, InkSecondary = 0xE0FFFFFF, InkMuted = 0xBEFFFFFF, InkOnAccent = 0xFF0B1220,
        BorderHairline = 0x34FFFFFF, BorderSubtle = 0x24FFFFFF, SlabFill = 0x20FFFFFF, SlabHairline = 0x2CFFFFFF, BgRaised = 0x2CFFFFFF
    };
    public static readonly PaletteTheme PanelDark = new()
    {
        BgBase = 0xFF10151F, BgVoid = 0xFF0B1019, BgElevated = 0xFF19212F,
        InkSecondary = 0xFFB4C2D6, BorderHairline = 0x17FFFFFF, AccentViolet = 0xFFAB9CFF
    };
    public static readonly PaletteTheme PanelLight = new()
    {
        IsDark = false, BgVoid = 0xFFEAF0F6, BgBase = 0xFFF6F8FC, BgElevated = 0xFFFFFFFF,
        BgSurfaceCard = 0xFFFDFEFF, BgSurfaceWidget = 0xFFFFFFFF, BgSurfaceSubtle = 0x0C193556,
        BgSurfaceHover = 0x19133458, BgSurfacePressed = 0x25133458,
        InkPrimary = 0xFF102339, InkSecondary = 0xFF405773, InkMuted = 0xFF536680,
        InkOnAccent = 0xFFFFFFFF, BorderHairline = 0x25152B48, BorderSubtle = 0x30162C45,
        AccentViolet = 0xFF6143AA, StatusOk = 0xFF00744D, StatusError = 0xFFAD2948, StatusWarn = 0xFF9C5206,
        BgAbyss = 0xFFDDE6F0, BgRaised = 0xFFFFFFFF, SlabFill = 0xFFF1F5F9
    };
}

/// <summary>Typography role in the 2.0 scale (logical dp, weight matching Font.cs, relative tracking, tabular digits flag).</summary>
readonly struct TypeRole
{
    public readonly float Size;
    public readonly int Weight;
    public readonly float Track;
    public readonly bool Tabular;

    public TypeRole(float size, int weight, float track = 0f, bool tabular = false)
    {
        Size = size;
        Weight = weight;
        Track = track;
        Tabular = tabular;
    }

    public float TrackPx => Size * Track;
}

/// <summary>Design System tokens, scale, typography roles and contrast helpers for Yamato Desktop 2.0.</summary>
static class Theme
{
    public static PaletteTheme Cur = PaletteTheme.GraphiteDark;
    /// <summary>the green of old terminals, when the accent does not come from the wallpaper</summary>
    public const uint Phosphor = 0xFF7EE787;
    /// <summary>the colours of the menus and the panels over the desktop (Config.Skin); with a style: of a widget. accent: of the wallpaper or the chosen pair</summary>
    public static PaletteTheme Desktop(Config config, uint accent) => Desktop(config, accent, config.Skin);
    public static PaletteTheme Desktop(Config config, uint accent, int style) => style switch { Look.Code => CodeColours(config, accent), Look.Glass => GlassColours(config, accent), _ => PaletteTheme.GraphiteDark };
    static PaletteTheme GlassColours(Config config, uint accent)
    {
        var p = PaletteTheme.GlassDark;
        p.AccentCyan = p.BorderFocus = Col.Mix(config.AutoAccent ? accent | 0xFF000000u : 0xFF5AC8FA, Col.White, .42f);
        p.AccentCyanSoft = Col.A(p.AccentCyan, .26f); p.AccentViolet = Col.Mix(p.AccentCyan, Col.White, .4f); p.AccentVioletSoft = Col.A(p.AccentViolet, .2f);
        return p;
    }
    static PaletteTheme CodeColours(Config config, uint accent)
    {
        var p = PaletteTheme.CodeDark;
        p.AccentCyan = p.BorderFocus = config.AutoAccent ? AdaptiveAccent(accent | 0xFF000000u, p.BgBase) : Phosphor;
        p.AccentCyanSoft = Col.A(p.AccentCyan, .18f); p.AccentViolet = Col.Mix(p.AccentCyan, Col.White, .45f); p.AccentVioletSoft = Col.A(p.AccentViolet, .15f);
        return p;
    }
    public static PaletteTheme Settings(Config config, uint accent)
    {
        if (config.Skin == Look.Code && !config.LightPanel) return CodeColours(config, accent);
        var p = config.LightPanel ? PaletteTheme.PanelLight : PaletteTheme.PanelDark;
        uint basis = config.LightPanel ? 0xFF005C76 : 0xFF5ADCEE;
        p.AccentCyan = config.AutoAccent ? Col.Mix(basis, accent | 0xFF000000u, config.LightPanel ? .18f : .38f) : basis;
        p.AccentCyanSoft = Col.A(p.AccentCyan, config.LightPanel ? .12f : .16f);
        p.BorderFocus = p.AccentCyan;
        return p;
    }

    // Surfaces
    public static uint BgVoid => Cur.BgVoid;
    public static uint BgBase => Cur.BgBase;
    public static uint BgElevated => Cur.BgElevated;
    public static uint BgSurfaceCard => Cur.BgSurfaceCard;
    public static uint BgSurfaceWidget => Cur.BgSurfaceWidget;
    public static uint BgSurfaceSubtle => Cur.BgSurfaceSubtle;
    public static uint BgSurfaceHover => Cur.BgSurfaceHover;
    public static uint BgSurfacePressed => Cur.BgSurfacePressed;

    // Accents
    public static uint AccentCyan => Cur.AccentCyan;
    public static uint AccentCyanSoft => Cur.AccentCyanSoft;
    public static uint AccentViolet => Cur.AccentViolet;
    public static uint AccentVioletSoft => Cur.AccentVioletSoft;

    // Ink & borders
    public static uint InkPrimary => Cur.InkPrimary;
    public static uint InkSecondary => Cur.InkSecondary;
    public static uint InkMuted => Cur.InkMuted;
    public static uint InkOnAccent => Cur.InkOnAccent;
    public static uint InkLightBg => Cur.InkLightBg;
    public static uint BorderHairline => Cur.BorderHairline;
    public static uint BorderSubtle => Cur.BorderSubtle;
    public static uint BorderFocus => Cur.BorderFocus;

    // Statuses
    public static uint StatusOk => Cur.StatusOk;
    public static uint StatusWarn => Cur.StatusWarn;
    public static uint StatusError => Cur.StatusError;

    // 2.1 surfaces
    public static uint BgAbyss => Cur.BgAbyss;
    public static uint BgRaised => Cur.BgRaised;
    public static uint SlabFill => Cur.SlabFill;
    public static uint SlabHairline => Cur.SlabHairline;
    public static uint SpecularTop => Cur.SpecularTop;

    // 2.1 geometry: the semantic radius steps (the renderer keeps one radius per rect, so geometry is a discipline of these values)
    public const float RadiusKey = 4f, RadiusSlab = 6f, RadiusSheet = 12f;
    public const float DatumTick = 3f;

    // 2.1 mono voice for telemetry, keycaps, timecodes: Atlas weight slots 4 / 5 (Cascadia Mono, Consolas, or Segoe UI as the last fallback)
    public const int MonoW = Atlas.Mono, MonoBoldW = Atlas.MonoBold;
    public static readonly TypeRole TypeMono = new(12f, Atlas.Mono, 0.02f, true);
    public static readonly TypeRole TypeMonoMicro = new(10.5f, Atlas.Mono, 0.06f, true);

    // Glass tints
    public static uint GlassTintL1 => Cur.GlassTintL1;
    public static uint GlassTintL2 => Cur.GlassTintL2;

    // Spacing scale (4 dp base)
    public const float Sp1 = 4f;
    public const float Sp2 = 8f;
    public const float Sp3 = 12f;
    public const float Sp4 = 16f;
    public const float Sp5 = 20f;
    public const float Sp6 = 24f;
    public const float Sp8 = 32f;

    // Shape & radii scale (dp)
    public const float RadiusWidget = 20f;
    public const float RadiusOverlay = 16f;
    public const float RadiusPanel = 12f;
    public const float RadiusRow = 10f;
    public const float RadiusCard = 8f;

    public static float WidgetRadius(float blockS) => Math.Clamp(blockS * 0.116f, 16f, 24f);

    // Typography roles
    public static readonly TypeRole TypeHero = new(96f, 3, -0.025f, true);
    public static readonly TypeRole TypeDisplay = new(44f, 2, -0.015f, true);
    public static readonly TypeRole TypeTitleLg = new(22f, 2);
    public static readonly TypeRole TypeTitleMd = new(16f, 2);
    public static readonly TypeRole TypeBody = new(14f, 1);
    public static readonly TypeRole TypeBodyStrong = new(14f, 2);
    public static readonly TypeRole TypeCaption = new(12.5f, 1, 0.01f);
    public static readonly TypeRole TypeMicro = new(11f, 2, 0.04f);

    /// <summary>Clamps an adaptive wallpaper/cover accent so it keeps readable contrast against the active theme surface.</summary>
    public static uint AdaptiveAccent(uint accent, uint? onBg = null)
    {
        uint bg = onBg ?? BgBase;
        uint opaque = 0xFF000000u | (accent & 0xFFFFFFu);
        float lum = Col.Lum(opaque);
        if (Col.Lum(bg) < 0.5f)
        {
            if (lum < 0.28f)
            {
                float t = Math.Clamp((0.28f - lum) / Math.Max(0.01f, 1f - lum), 0f, 0.72f);
                opaque = Col.Mix(opaque, Col.White, t);
            }
        }
        else if (lum > 0.48f)
        {
            float t = Math.Clamp((lum - 0.48f) / Math.Max(0.01f, lum), 0f, 0.72f);
            opaque = Col.Mix(opaque, InkLightBg, t);
        }
        return (accent & 0xFF000000u) == 0 ? opaque : (accent & 0xFF000000u) | (opaque & 0xFFFFFFu);
    }

    /// <summary>Picks high-contrast ink over a solid accent or surface fill.</summary>
    public static uint InkOn(uint fill) => Col.Lum(fill) > 0.52f ? 0xFF081018 : 0xFFFFFFFF;

    /// <summary>the card of the code style: a calm black sheet with soft corners and one thin even edge, nothing on it but the text</summary>
    public static void SurfaceCode(Canvas c, float x, float y, float w, float h, float r, float hov = 0, bool lifted = false)
    {
        bool code = c.Code; c.Code = false; r = MathF.Min(r, MathF.Min(w, h) / 2);   // its corner is its own, not the square one of the small things
        c.Shadow(x, y + 7, w, h, r, lifted ? 30 : 18, lifted ? 0x90000000u : 0x58000000u);
        c.Grad(x, y, w, h, r, Col.Mix(0xEE0B0D10u, 0xF212151Au, hov), Col.Mix(0xEE050608u, 0xF20A0C10u, hov), 90);
        c.Line(x, y, w, h, r, 1, Col.Mix(0x24FFFFFFu, Col.A(AccentCyan, .55f), hov));
        c.Code = code;
    }
    /// <summary>clear glass, like the widgets and the clock of iOS 26: the wallpaper shows through, bent and bright at the edge. lite: no blurred copy of the wallpaper is made, a plain milky sheet</summary>
    public static void SurfaceGlass(Canvas c, float x, float y, float w, float h, float r, float hov = 0, bool lifted = false, bool lite = false, float dark = 0)
    {
        c.Shadow(x, y + 9, w, h, r, lifted ? 34 : 24, lifted ? 0x50000000u : 0x30000000u);
        if (lite)
        {
            c.Grad(x, y, w, h, r, Col.Mix(0x5CB8C6DCu, 0x74C8D4E8u, hov), Col.Mix(0x6A5A6880u, 0x7E6A7890u, hov), 90); c.Rect(x, y, w, h, r, Col.A(0xFF0A0E16u, .34f + dark * .5f));
            c.Line(x, y, w, h, r, 1.2f, 0x66FFFFFF); return;
        }
        c.Lens(x, y, w, h, r, dark, (dark > 0 ? .06f : .025f) + hov * .05f);
    }

    /// <summary>L1 Matte Canvas Glass for desktop widgets (or gradient fallback in Lite Glass mode).</summary>
    public static void SurfaceL1(Canvas c, float x, float y, float w, float h, float r, float hov, bool drag, uint a, uint b, bool glow, bool liteGlass)
    {
        if (c.Code) { SurfaceCode(c, x, y, w, h, r, hov, drag); return; }
        if (Cur.Clear) { SurfaceGlass(c, x, y, w, h, r, hov, drag, liteGlass); return; }
        c.Shadow(x, y + (drag ? 12 : 8), w, h, r, drag ? 28 : 20, drag ? 0x68000000u : 0x50000000u);
        float g = glow ? 1f : 0f;
        uint ga = Col.A(a, (.09f + hov * .05f) * g), gb = Col.A(b, (.07f + hov * .05f) * g);
        if (liteGlass)
        {
            uint top = hov > 0 ? Col.Mix(0xD8111620u, 0xE2181F2Du, hov) : 0xD8111620u;
            uint bot = hov > 0 ? Col.Mix(0xCC0D121Au, 0xD8131924u, hov) : 0xCC0D121Au;
            c.Grad(x, y, w, h, r, top, bot, 90);
        }
        else
        {
            c.Glass(x, y, w, h, r, ga, gb, .52f - hov * .05f, 0, GlassTintL1);
        }
        c.Line(x, y, w, h, r, 1, hov > 0 ? Col.Mix(BorderHairline, 0x38FFFFFFu, hov) : BorderHairline);
    }

    /// <summary>L2 Command Surface for Quick Panel, Command Palette, Peek and Toast overlays.</summary>
    public static void SurfaceL2(Canvas c, float x, float y, float w, float h, float r, uint a, uint b, bool liteGlass, bool glow = true, float hov = 0)
    {
        if (c.Code) { SurfaceCode(c, x, y, w, h, MathF.Min(r, 14), hov); return; }
        if (Cur.Clear) { SurfaceGlass(c, x, y, w, h, r, hov, false, liteGlass, .34f); return; }
        c.Shadow(x, y + 10, w, h, r, 24, 0x58000000u);
        if (liteGlass)
        {
            c.Grad(x, y, w, h, r, 0xEC111620u, 0xF00C1018u, 90);
        }
        else
        {
            float g = glow ? 1f : 0f;
            c.Glass(x, y, w, h, r, Col.A(a, .09f * g), Col.A(b, .07f * g), .68f, 0, GlassTintL2);
        }
        c.Line(x, y, w, h, r, 1, hov > 0 ? Col.Mix(BorderHairline, 0x38FFFFFFu, hov) : BorderHairline);
    }

    /* ------------------------------------------------ Unified UI control primitives (7 states) ------------------------------------------------ */

    static float Interact(Canvas c, Ui ui, string id, float x, float y, float w, float h, Action onClick, bool enabled, out bool pressed)
    {
        if (!enabled) { pressed = false; return 0f; }
        float hov = ui.Button(c, id, x, y, w, h, onClick);
        pressed = ui.IsPressed(id);
        return hov;
    }

    static uint SurfaceFill(float hov, bool pressed, bool selected, bool enabled)
    {
        if (!enabled) return BgSurfaceSubtle;
        if (selected) return hov > 0 ? Col.Mix(AccentCyanSoft, Col.A(AccentCyan, .24f), hov) : AccentCyanSoft;
        if (pressed) return BgSurfacePressed;
        return hov > 0 ? Col.Mix(BgSurfaceSubtle, BgSurfaceHover, hov) : BgSurfaceSubtle;
    }

    public static void Head(Canvas c, string title, float x, ref float y)
    {
        c.Text(title, x, y + 20, TypeBodyStrong.Size, InkSecondary, TypeBodyStrong.Weight);
        y += 32;
    }

    /// <summary>the width a Button needs so its text is never cut: measured with the same font role the Button draws with</summary>
    public static float ButtonWidth(Canvas c, string text, string icon = null)
    {
        float tw = string.IsNullOrEmpty(text) ? 0 : c.Measure(text, TypeBodyStrong.Size, TypeBodyStrong.Weight);
        return icon == null ? tw + 32 : string.IsNullOrEmpty(text) ? 40 : tw + 48;
    }

    public static void Button(Canvas c, Ui ui, string id, float x, float y, float w, float h, string text, Action onClick, string icon = null, bool primary = false, bool danger = false, bool selected = false, bool focused = false, bool enabled = true)
    {
        float prevA = c.Alpha;
        if (!enabled) c.Alpha = prevA * 0.42f;
        float hov = Interact(c, ui, id, x, y, w, h, onClick, enabled, out bool pressed);
        float r = MathF.Min(RadiusRow, h / 2);

        uint fill, ink;
        if (primary)
        {
            uint baseFill = AccentCyan;
            fill = !enabled ? baseFill : pressed ? Col.Mix(baseFill, BgVoid, .18f) : hov > 0 ? Col.Mix(baseFill, Col.White, hov * .16f) : baseFill;
            ink = InkOn(fill);
        }
        else if (danger)
        {
            uint baseFill = Col.A(StatusError, .22f);
            fill = !enabled ? baseFill : pressed ? Col.A(StatusError, .38f) : hov > 0 ? Col.A(StatusError, .22f + hov * .14f) : baseFill;
            ink = InkPrimary;
        }
        else
        {
            fill = SurfaceFill(hov, pressed, selected, enabled);
            ink = selected ? InkPrimary : Col.Mix(InkSecondary, InkPrimary, hov);
        }

        c.Rect(x, y, w, h, r, fill);
        if (focused) c.Line(x, y, w, h, r, 1.5f, BorderFocus);
        else if (!primary) c.Line(x, y, w, h, r, 1, hov > 0 && enabled ? Col.Mix(BorderSubtle, 0x38FFFFFFu, hov) : BorderSubtle);

        float fs = TypeBodyStrong.Size;
        if (icon != null && string.IsNullOrEmpty(text))
        {
            c.Icon(icon, x + (w - 18) / 2, y + (h - 18) / 2, 18, ink);
        }
        else if (icon != null)
        {
            fs = Narrow(c, text, fs, w - Sp3 - 30); float tw = c.Measure(text, fs, TypeBodyStrong.Weight);
            float sx = x + MathF.Max(Sp3, (w - (tw + 24)) / 2);
            c.Icon(icon, sx, y + (h - 16) / 2, 16, ink);
            Fits(c, id, text, fs, TypeBodyStrong.Weight, MathF.Max(20, w - (sx - x) - 30));
            c.Text(text, sx + 22, y + h / 2 + 5f, fs, ink, TypeBodyStrong.Weight, 0, MathF.Max(20, w - (sx - x) - 30));
        }
        else if (!string.IsNullOrEmpty(text))
        {
            fs = Narrow(c, text, fs, w - Sp4); Fits(c, id, text, fs, TypeBodyStrong.Weight, w - Sp4);
            c.Text(text, x + w / 2, y + h / 2 + 5f, fs, ink, TypeBodyStrong.Weight, 1, w - Sp4);
        }
        c.Alpha = prevA;
    }

    /// <summary>a wider font (DejaVu on Linux) makes the words of a button a little smaller instead of cutting them</summary>
    static float Narrow(Canvas c, string text, float size, float max) { float tw = c.Measure(text, size, TypeBodyStrong.Weight); return tw <= max ? size : MathF.Max(11, size * max / tw * .99f); }

    public static void Row(Canvas c, Ui ui, string id, float x, float y, float w, float h, string title, string subtitle, string icon, Action onClick, bool selected = false, bool focused = false, bool enabled = true, string rightText = null)
    {
        float prevA = c.Alpha;
        if (!enabled) c.Alpha = prevA * 0.42f;
        float hov = Interact(c, ui, id, x, y, w, h, onClick, enabled, out bool pressed);
        c.Rect(x, y, w, h, RadiusRow, SurfaceFill(hov, pressed, selected, enabled));
        if (selected) c.Rect(x, y + (h - 20) / 2, 3, 20, 1.5f, AccentCyan);
        if (focused) c.Line(x, y, w, h, RadiusRow, 1.5f, BorderFocus);

        float tx = x + Sp4;
        if (icon != null) { c.Icon(icon, tx, y + (h - 18) / 2, 18, selected ? AccentCyan : Col.Mix(InkMuted, InkPrimary, hov)); tx += 28; }
        float rw = string.IsNullOrEmpty(rightText) ? 0 : c.Measure(rightText, TypeCaption.Size, TypeCaption.Weight) + Sp3;
        float maxW = MathF.Max(40, w - (tx - x) - Sp4 - rw);
        if (string.IsNullOrEmpty(subtitle))
        {
            c.Text(title, tx, y + h / 2 + 5f, TypeBody.Size, selected ? InkPrimary : Col.Mix(InkPrimary, Col.White, hov * .2f), selected ? 2 : 1, 0, maxW);
        }
        else
        {
            c.Text(title, tx, y + h * .44f + 2f, TypeBody.Size, InkPrimary, selected ? 2 : 1, 0, maxW);
            c.Text(subtitle, tx, y + h * .77f + 2f, TypeCaption.Size, InkSecondary, TypeCaption.Weight, 0, maxW);
        }
        if (!string.IsNullOrEmpty(rightText))
            c.Text(rightText, x + w - Sp4, y + h / 2 + 4.5f, TypeCaption.Size, InkMuted, TypeCaption.Weight, 2);
        c.Alpha = prevA;
    }

    public static float Chip(Canvas c, Ui ui, string id, float x, float y, string text, string icon, bool selected, Action onClick, bool focused = false, bool enabled = true)
    {
        float prevA = c.Alpha;
        if (!enabled) c.Alpha = prevA * 0.42f;
        float w = c.Measure(text, 13, 2) + (icon != null ? 44 : 28);
        float hov = Interact(c, ui, id, x, y, w, 32, onClick, enabled, out bool pressed);
        uint fill = selected
            ? (pressed ? Col.Mix(AccentCyan, BgVoid, .18f) : hov > 0 ? Col.Mix(AccentCyan, Col.White, hov * .15f) : AccentCyan)
            : (pressed ? BgSurfacePressed : hov > 0 ? Col.Mix(BgSurfaceSubtle, BgSurfaceHover, hov) : BgSurfaceSubtle);
        uint ink = selected ? InkOn(fill) : Col.Mix(InkSecondary, InkPrimary, hov);
        c.Rect(x, y, w, 32, 16, fill);
        if (focused) c.Line(x, y, w, 32, 16, 1.5f, BorderFocus);
        if (icon != null) c.Icon(icon, x + 12, y + 8, 16, ink);
        c.Text(text, x + (icon != null ? 32 : 14), y + 20.5f, 13, ink, 2);
        c.Alpha = prevA;
        return w;
    }

    /// <summary>the --desk check of the settings: a word of a button, switch or pick that does not fit its place is written down (Track on only there)</summary>
    public static bool Track { get; set; } public static readonly System.Collections.Generic.HashSet<string> Overflow = new();
    static void Fits(Canvas c, string id, string text, float size, int weight, float max) { if (Track && !string.IsNullOrEmpty(text) && c.Measure(text, size, weight) > max + .5f) Overflow.Add(id + ": " + text); }
    public static void Switch(Canvas c, Ui ui, string id, float x, float y, float w, string title, string note, bool on, Action onClick, ref float yNext, bool focused = false, bool enabled = true)
    {
        float prevA = c.Alpha;
        if (!enabled) c.Alpha = prevA * 0.42f;
        const float h = 54;
        float hov = Interact(c, ui, id, x, y, w, h, onClick, enabled, out bool pressed);
        c.Rect(x, y, w, h, RadiusRow, SurfaceFill(hov, pressed, false, enabled));
        if (focused) c.Line(x, y, w, h, RadiusRow, 1.5f, BorderFocus);
        Fits(c, id, title, TypeBody.Size, TypeBody.Weight, w - 88); Fits(c, id + " (note)", note, TypeCaption.Size, TypeCaption.Weight, w - 88);
        c.Text(title, x + Sp4, y + (string.IsNullOrEmpty(note) ? 32 : 24), TypeBody.Size, InkPrimary, TypeBody.Weight, 0, w - 88);
        if (!string.IsNullOrEmpty(note)) c.Text(note, x + Sp4, y + 41.5f, TypeCaption.Size, InkSecondary, TypeCaption.Weight, 0, w - 88);

        float tx = x + w - 58, ty = y + 16;
        uint track = on ? (hov > 0 && enabled ? Col.Mix(AccentCyan, Col.White, hov * .12f) : AccentCyan) : 0x36FFFFFFu;
        c.Rect(tx, ty, 42, 22, 11, track);
        c.Knob(tx + (on ? 31 : 11), ty + 11, 8.5f, on ? InkOnAccent : InkPrimary);
        c.Alpha = prevA;
        yNext = y + h + 6;
    }

    public static void Pick(Canvas c, Ui ui, string id, float x, float y, float w, string title, (string n, bool on, Action f)[] items, ref float yNext, bool enabled = true)
    {
        float prevA = c.Alpha;
        if (!enabled) c.Alpha = prevA * 0.42f;
        const float h = 52;
        c.Rect(x, y, w, h, RadiusRow, BgSurfaceSubtle);
        c.Text(title, x + Sp4, y + 31, TypeBody.Size, InkPrimary, TypeBody.Weight);
        float rx = x + w - 10;
        for (int i = items.Length - 1; i >= 0; i--)
        {
            var it = items[i];
            float cw = c.Measure(it.n, 13.5f, 2) + 24;
            rx -= cw;
            float hov = Interact(c, ui, id + i, rx, y + 10, cw, 32, it.f, enabled, out bool pressed);
            uint fill = it.on
                ? (pressed ? Col.Mix(AccentCyan, BgVoid, .18f) : hov > 0 ? Col.Mix(AccentCyan, Col.White, hov * .14f) : AccentCyan)
                : (pressed ? BgSurfacePressed : hov > 0 ? Col.Mix(BgSurfaceSubtle, BgSurfaceHover, hov) : BgSurfaceSubtle);
            uint ink = it.on ? InkOn(fill) : Col.Mix(InkSecondary, InkPrimary, hov);
            c.Rect(rx, y + 10, cw, 32, 16, fill);
            c.Text(it.n, rx + cw / 2, y + 30.5f, 13.5f, ink, 2, 1);
            rx -= 6;
        }
        Fits(c, id, title, TypeBody.Size, TypeBody.Weight, rx - x - Sp4 - 8);
        c.Alpha = prevA;
        yNext = y + h + 6;
    }

    public static void Slide(Canvas c, Ui ui, string id, float x, float y, float w, string title, float val, string text, Action<float> onSet, Action onSave, ref float yNext, uint accentA = 0, uint accentB = 0, bool enabled = true, float nudge = .05f)
    {
        float prevA = c.Alpha;
        if (!enabled) c.Alpha = prevA * 0.42f;
        const float h = 52;
        c.Rect(x, y, w, h, RadiusRow, BgSurfaceSubtle);
        Fits(c, id, title, TypeBody.Size, TypeBody.Weight, 204);
        c.Text(title, x + Sp4, y + 31, TypeBody.Size, InkPrimary, TypeBody.Weight);

        float sx = x + 230, sw = MathF.Max(80, w - 310);
        float hov = enabled ? ui.Button(c, id, sx - 8, y + 10, sw + 16, 32, null, (a, _) =>
        {
            onSet(Math.Clamp((a * (sw + 16) - 8) / sw, 0, 1));
            onSave?.Invoke();
        }, key =>
        {
            onSet(key switch { 3 => 0, 4 => 1, 1 or 8 => Math.Max(0, val - nudge), _ => Math.Min(1, val + nudge) });
            onSave?.Invoke();
        }) : 0f;

        uint a0 = accentA != 0 ? accentA : AccentCyan, b0 = accentB != 0 ? accentB : AccentViolet;
        float v = Math.Clamp(val, 0f, 1f);
        c.Rect(sx, y + 23, sw, 6, 3, BgSurfacePressed);
        c.Grad(sx, y + 23, MathF.Max(6, sw * v), 6, 3, a0, b0, 0);
        c.Knob(sx + sw * v, y + 26, c.Code ? 6 + hov * 2 : 8 + hov * 2, InkPrimary);
        c.TextT(text, x + w - Sp4, y + 31, TypeBodyStrong.Size, InkSecondary, TypeBodyStrong.Weight, 2);
        c.Alpha = prevA;
        yNext = y + h + 6;
    }

    public static void EmptyState(Canvas c, Ui ui, string id, float x, float y, float w, float h, float scale, string icon, string text, string actionLabel = null, Action onAction = null)
    {
        float s = scale;
        var lines = Note.Wrap(c, text, 13 * s, w - 30 * s);
        if (lines.Count > 2) lines.RemoveRange(2, lines.Count - 2);
        bool hasBtn = onAction != null && !string.IsNullOrEmpty(actionLabel);
        float bh = 30 * s;
        float top = y + (h - (34 + 18 * lines.Count + (hasBtn ? 14 + 30 : 0)) * s) / 2;
        c.Icon(icon, x + w / 2 - 13 * s, top, 26 * s, InkMuted);
        top += 34 * s;
        foreach (string l in lines) { c.Text(l, x + w / 2, top + 13 * s, 13 * s, InkSecondary, 1, 1, w - 24 * s); top += 18 * s; }
        if (!hasBtn) return;
        float bw = MathF.Min(w - 28 * s, c.Measure(actionLabel, 13 * s, 2) + 34 * s);
        float bx = x + (w - bw) / 2, by = top + 12 * s;
        float hov = ui.Button(c, id, bx, by, bw, bh, onAction);
        uint fill = hov > 0 ? Col.Mix(AccentCyan, Col.White, hov * .15f) : AccentCyan;
        c.Rect(bx, by, bw, bh, bh / 2, fill);
        c.Text(actionLabel, x + w / 2, by + bh / 2 + 4.6f * s, 13 * s, InkOn(fill), 2, 1, bw - 16 * s);
    }

    public static void ErrorState(Canvas c, Ui ui, string id, float x, float y, float w, float h, float scale, string title, string reason, string retryLabel = null, Action onRetry = null)
    {
        float s = scale;
        var lines = Note.Wrap(c, reason, 12.5f * s, w - 30 * s);
        if (lines.Count > 2) lines.RemoveRange(2, lines.Count - 2);
        bool hasBtn = onRetry != null && !string.IsNullOrEmpty(retryLabel);
        float bh = 30 * s;
        float top = y + (h - (32 + 18 + 17 * lines.Count + (hasBtn ? 12 + 30 : 0)) * s) / 2;
        c.Icon(Ico.Warn, x + w / 2 - 12 * s, top, 24 * s, StatusError);
        top += 32 * s;
        c.Text(title, x + w / 2, top + 12 * s, 13.5f * s, InkPrimary, 2, 1, w - 24 * s);
        top += 20 * s;
        foreach (string l in lines) { c.Text(l, x + w / 2, top + 11 * s, 12.5f * s, InkSecondary, 1, 1, w - 24 * s); top += 17 * s; }
        if (!hasBtn) return;
        float bw = MathF.Min(w - 28 * s, c.Measure(retryLabel, 13 * s, 2) + 34 * s);
        float bx = x + (w - bw) / 2, by = top + 10 * s;
        float hov = ui.Button(c, id, bx, by, bw, bh, onRetry);
        uint fill = Col.A(StatusError, .22f + hov * .14f);
        c.Rect(bx, by, bw, bh, bh / 2, fill);
        c.Line(bx, by, bw, bh, bh / 2, 1, Col.A(StatusError, .55f));
        c.Text(retryLabel, x + w / 2, by + bh / 2 + 4.6f * s, 13 * s, InkPrimary, 2, 1, bw - 16 * s);
    }
}
