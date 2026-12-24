using System;
using System.Collections.Generic;

namespace Yamato;

sealed partial class Panel
{
    string presetId = "", detailScene = "";
    float presetScroll;
    int presetFilter;
    internal static readonly string[] Featured = { "kyoto", "orbit", "studio", "loft", "forest", "cabin", "music", "focus", "minimal", "game", "daily", "night", "monitor", "battery", "cinema" };
    static int Collection(string id) => id switch
    {
        "kyoto" or "minimal" or "night" or "forest" or "cinema" => 1,
        "studio" or "focus" or "daily" or "monitor" or "battery" => 2,
        _ => 3
    };

    void InspectPreset(string id)
    {
        if (page != "presets") { Go("presets"); presetFilter = 0; }
        presetScroll = scroll; scroll = scrollTo = 0; presetId = id; focusId = "";
        if (View != null) View.Dirty = true;
    }

    void BrowsePresets(int delta)
    {
        int i = Array.IndexOf(Featured, presetId);
        for (int step = 0; step < Featured.Length; step++)
        {
            i = (i + delta + Featured.Length) % Featured.Length;
            if (presetFilter != 0 && Collection(Featured[i]) != presetFilter) continue;
            presetId = Featured[i]; scroll = scrollTo = 0;
            if (View != null) View.Dirty = true;
            break;
        }
    }

    void BackToPresets()
    {
        presetId = ""; scroll = scrollTo = presetScroll; focusId = "";
        if (View != null) View.Dirty = true;
    }

    float PresetsPage()
    {
        thumbWant = false;
        bool made = false;
        float y = 74 - scroll, x = X0;
        if (Profiles.SetOf(presetId) is Profiles.SetDef selected) return PresetDetails(selected, y, ref made);
        string[] groups = { T("Усі", "All") + " " + Featured.Length, T("Спокій", "Calm"), T("Робота", "Work"), T("Дозвілля", "Play") };
        for (int i = 0; i < groups.Length; i++)
        {
            int index = i;
            x += Chip("presetFilter" + i, groups[i], null, x, y, i == presetFilter,
                () => { presetFilter = index; scroll = scrollTo = 0; }) + 8;
        }
        Theme.Button(c, ui, "savedDesktops", X0 + WW - 153, y, 153, 34, T("Мої столи", "My desktops"), () => Go("prof"), Ico.User);
        y += 47;
        c.Text(T("Оберіть картку для перегляду. Поточний стіл збережеться під час застосування.",
            "Select a card to preview it. Applying a preset saves your current desktop."), X0 + 1, y + 13, 13, Theme.InkSecondary, 1, 0, WW);
        return PresetCards(y + 31, ref made, compact: false);
    }

    float PresetCards(float y, ref bool made, bool compact)
    {
        int cols = compact ? 3 : 2, n = 0;
        float gap = compact ? 12 : 16, tw = (WW - gap * (cols - 1)) / cols;
        float ph = (tw - 12) * .5625f, th = ph + (compact ? 38 : 62);
        foreach (string id in Featured)
        {
            if (compact && n == 3) break;
            if (!compact && presetFilter != 0 && Collection(id) != presetFilter) continue;
            float x = X0 + n % cols * (tw + gap), top = y + n / cols * (th + gap); n++;
            if (top + th < 60 || top > PH + 8) continue;
            var s = Profiles.SetOf(id); var scene = Scenes.Find(s.Scene);
            bool on = desk.Prof.Cur?.Tp == id && desk.Prof.Matches(s, desk.Prof.Cur);
            float h = ui.Button(c, (compact ? "hmset" : "preset_") + id, x, top, tw, th, () => InspectPreset(id));
            c.Rect(x, top, tw, th, 15, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h));
            c.Line(x, top, tw, th, 15, on ? 1.6f : 1, on || h > 0 ? Theme.AccentCyan : Theme.BorderHairline);
            PresetPreview(s, x + 6, top + 6, tw - 12, ph, 10, ref made);
            c.Text(C.En ? s.En : s.Ua, x + 14, top + ph + (compact ? 27 : 29), compact ? 13 : 15, Theme.InkPrimary, 2, 0, tw - 45);
            if (!compact)
            {
                string label = (C.En ? scene.En : scene.Ua) + "  ·  " + (s.Wid.Length == 0 ? T("Без віджетів", "No widgets") : T("Віджетів ", "Widgets ") + s.Wid.Length);
                c.Text(label, x + 14, top + ph + 48, 12, Theme.InkSecondary, 1, 0, tw - 30);
            }
            if (on) c.Icon(Ico.Check, x + tw - 31, top + ph + 13, 17, Theme.AccentCyan);
            else c.Text("→", x + tw - 14, top + ph + 28, 16, h > 0 ? Theme.AccentCyan : Theme.InkMuted, 2, 2);
        }
        return y + (n + cols - 1) / cols * (th + gap);
    }

    float PresetDetails(Profiles.SetDef s, float y, ref bool made)
    {
        var saved = C.Profs.Find(p => p.Tp == s.Id);
        bool modified = saved != null && !desk.Prof.Matches(s, saved);
        bool active = saved != null && saved == desk.Prof.Cur && !modified;
        Chip("presetBack", T("← До галереї", "← Gallery"), null, X0, y, false, BackToPresets);
        float mid = X0 + WW/2;
        Theme.Button(c, ui, "presetPrevious", mid-76, y, 40, 34, "←", () => BrowsePresets(-1));
        Theme.Button(c, ui, "presetNext", mid+36, y, 40, 34, "→", () => BrowsePresets(1));
        int pos = 0, count = 0;
        foreach (var id in Featured)
            if (presetFilter == 0 || Collection(id) == presetFilter)
            {
                count++;
                if (id == s.Id) pos = count;
            }
        c.Text($"{pos} / {count}", mid, y+22, 13, Theme.InkSecondary, 2, 1, 68);
        if (modified)
            Theme.Button(c, ui, "presetSaved", X0 + WW - 196, y, 196, 34, T("Моя версія", "My version"), () =>
            {
                if (saved != desk.Prof.Cur) { desk.Remember("Мій стіл", "My desktop"); desk.Prof.Go(saved); }
                Go("prof");
            }, Ico.User);
        y += 46;
        float width = Math.Min(WW, 554), ph = width * .5625f;
        float left = X0 + (WW - width) / 2;
        PresetPreview(s, left, y, width, ph, 15, ref made);
        c.Line(left, y, width, ph, 15, 1, Theme.BorderSubtle);
        y += ph + 15;
        c.Text(C.En ? s.En : s.Ua, X0, y + 23, 22, Theme.InkPrimary, 3, 0, WW - 220);
        c.Text(C.En ? s.SubEn : s.SubUa, X0, y + 47, 13, Theme.InkSecondary, 1, 0, WW - 185);
        if (!active)
            Theme.Button(c, ui, "presetApply", X0 + WW - 172, y + 4, 172, 42, T("Застосувати", "Apply preset"), () =>
            {
                desk.Prof.ApplyOriginal(s);
                if (View != null) View.Dirty = true;
            }, Ico.Check, primary: true);
        else
            Theme.Button(c, ui, "presetActive", X0 + WW - 172, y + 4, 172, 42, T("Застосовано", "Applied"), null, Ico.Check, selected: true, enabled: false);
        y += 61;
        var bg = Scenes.Find(s.Scene);
        string meta = (C.En ? bg.En : bg.Ua);
        if (s.Wid.Length > 0) meta += "   /   " + T("Годинник", "Clock") + " «" + (C.En ? Clock.LookEn[s.Clock] : Clock.LookUa[s.Clock]) + "»";
        c.Text(meta, X0, y + 14, 12.5f, Theme.InkSecondary, 2, 0, WW);
        string note = active ? T("Цей пресет активний. Зміни зберігаються в розділі «Мої столи».", "Active preset. Your changes are kept in My desktops.")
            : modified ? T("Ваша версія залишиться в розділі «Мої столи». Оригінал відкриється окремо.", "Your version stays in My desktops. The original will open separately.")
            : T("Попередній стіл можна повернути в розділі «Мої столи».", "Return to the previous layout from My desktops.");
        c.Text(note, X0, y + 38, 12.5f, active ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, WW);
        if (active)
        {
            float x = X0;
            x += Chip("presetWall", T("Шпалери", "Wallpaper"), Ico.Picture, x, y+53, false, () => Go("wall")) + 8;
            x += Chip("presetWidgets", T("Віджети", "Widgets"), Ico.Grid, x, y+53, false, () => Go("wid")) + 8;
            Chip("presetClock", T("Годинник", "Clock"), Ico.Clock, x, y+53, false, () => Go("clock"));
            y += 44;
        }
        return y + 60;
    }

    void PresetPreview(Profiles.SetDef s, float x, float y, float w, float h, float r, ref bool made)
    {
        var scene = Scenes.Find(s.Scene);
        if (w >= 500)
        {
            if (detailScene != s.Scene || preview.Tex == 0)
            {
                Scenes.Render(s.Scene, preview, 960, 540, 40, .5f, .5f, (float)(DateTime.Now.TimeOfDay.TotalHours/24),
                    C.Tunes.TryGetValue(s.Scene, out var tune) ? tune : Tune.Def);
                detailScene = s.Scene; previewAt = 0;
            }
            c.Image(preview.Tex, x, y, w, h, r, 0, 1, 1, 0);
        }
        else Pic(s.Scene, x, y, w, h, r, ref made);
        c.Rect(x, y, w, h, r, Col.A(0xFF020617, s.Dim / 100f));
        var main = app.Views.Find(v => v.Main) ?? app.Views[0];
        var layout = Desk.Compose(Desk.GridOf(main), s.Wid);
        PreviewLayout(main, layout, s.Clock, s.Pal == "mono" ? 0xFFB8C4D8 : scene.Accent, s.Pal == "mono" ? 0xFF8794AC : scene.Accent2, x, y, w, h);
    }

    void PreviewLayout(View main, List<Place> layout, int face, uint a, uint b, float x, float y, float w, float h)
    {
        if (main.LW <= 0 || main.LH <= 0) return;
        var grid = Desk.GridOf(main);
        foreach (var p in layout)
        {
            if (p.Mon != "" && p.Mon != main.Id && app.Views.Exists(v => v.Id == p.Mon)) continue;
            float bx = x + grid.Px(p.X) / main.LW * w, by = y + grid.Py(p.Y) / main.LH * h;
            float bw = ((grid.S + Desk.Gap) * p.W - Desk.Gap) / main.LW * w;
            float bh = ((grid.S + Desk.Gap) * p.H - Desk.Gap) / main.LH * h;
            if (bx < x || by < y || bx + bw > x + w || by + bh > y + h || bw < 3 || bh < 3) continue;
            if (p.Shown == "clock") { PreviewClock(face, bx, by, bw, bh, p.W, p.H, a, b); continue; }
            // Compact silhouettes keep personal tasks, notes and media out of template previews.
            float unit = Math.Min(bh, bw), r = unit*.19f;
            c.Rect(bx, by, bw, bh, r, 0xCF111827);
            c.Line(bx, by, bw, bh, r, .7f, 0x55FFFFFF);
            uint accent = Col.Mix(a, Col.White, .30f);
            if (p.Shown is "pc" or "act")
            {
                for (int k = 0; k < 3; k++)
                {
                    float yy = by + bh*(.25f + .23f*k);
                    c.Rect(bx+bw*.13f, yy, bw*.74f, bh*.085f, 2, 0x40FFFFFF);
                    c.Rect(bx+bw*.13f, yy, bw*(k==1 ? .37f : k==2 ? .49f : .61f), bh*.085f, 2, k==1 ? b : accent);
                }
            }
            else if (p.Shown is "tasks" or "note" or "rem")
            {
                for (int k=0;k<3;k++)
                {
                    float yy=by+bh*(.26f+.24f*k);
                    c.Dot(bx+.16f*bw,yy,.042f*unit,accent);
                    c.Rect(bx+bw*.28f,yy-.03f*unit,bw*(k==2?.34f:.54f),.06f*unit,1,0xBDFFFFFF);
                }
            }
            else if (p.Shown == "cal")
            {
                DateTime t = DateTime.Now;
                bool wide = bw > bh*1.4f;
                float dx = bx + (wide && bw >= 36 ? bw*.25f : bw*.5f);
                if (wide || bw < 36)
                    c.Text(t.Day.ToString(),dx,by+bh*.67f,unit*.48f,Col.White,2,1);
                if (bw >= 36)
                {
                    int days = DateTime.DaysInMonth(t.Year,t.Month);
                    int offset = ((int)new DateTime(t.Year,t.Month,1).DayOfWeek + 6) % 7;
                    float cell = (wide ? .42f : .83f)*bw/7, left = bx + (wide ? .53f : .085f)*bw;
                    float step = bh*.106f;
                    c.Text(Widget.Month(C.En, t),wide ? dx : bx+bw/2,by+bh*(wide?.86f:.19f),unit*.105f,accent,2,1,bw*.42f);
                    for (int i=0; i<days; i++)
                    {
                        int k = i+offset;
                        float gx = left+cell*(k%7+.5f), gy = by+bh*(wide?.24f:.32f)+step*(k/7);
                        if (i+1 == t.Day) c.Dot(gx,gy,cell*.46f,accent);
                        if (bw>=80) c.TextT((i+1).ToString(),gx,gy+step*.24f,step*.64f,i+1 == t.Day ? 0xFF111827 : Col.White,1,1);
                        else if (i+1 != t.Day) c.Dot(gx,gy,cell*.16f,0xBBFFFFFF);
                    }
                }
            }
            else
            {
                string path = p.Shown switch { "now" => Ico.Music, "timer" => Ico.Clock, "bat" => Ico.Battery,
                    "prog" => Ico.Chart, _ => Widget.Get(p.Shown)?.Icon ?? Ico.Grid };
                float size=unit*.55f, mx=bx+(bw>bh*1.6f?bw*.25f:bw*.5f);
                c.Icon(path,mx-size/2,by+(bh-size)/2,size,accent);
                if (bw>bh*1.6f)
                {
                    c.Rect(bx+bw*.47f,by+bh*.36f,bw*.4f,bh*.09f,1,0xEDFFFFFF);
                    c.Rect(bx+bw*.47f,by+bh*.55f,bw*.26f,bh*.08f,1,0x88FFFFFF);
                }
            }
        }
    }

    void PreviewClock(int face, float x, float y, float w, float h, int bw, int bh, uint a, uint b)
    {
        float width = bw * (172 + Desk.Gap) - Desk.Gap, height = bh * (172 + Desk.Gap) - Desk.Gap;
        float scale = Math.Min(w/width, h/height), k = c.K, dx = c.Dx, dy = c.Dy;
        int old = Clock.Force;
        try
        {
            c.Dx = (dx + x + (w-width*scale)/2)/scale;
            c.Dy = (dy + y + (h-height*scale)/2)/scale;
            c.K = k*scale;
            Clock.Force = face;
            var (ia, ib) = global::Yamato.Look.Ink(0, a, b);
            Widget.Get("clock").Draw(new Draw { C = c, Ui = Pv, App = app, Data = desk.Data, W = width, H = height,
                Bw = bw, Bh = bh, S = 1, A = ia, B = ib, Style = 0 });
        }
        finally { Clock.Force = old; c.Dx = dx; c.Dy = dy; c.K = k; }
    }
}
