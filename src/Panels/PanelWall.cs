using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>Settings: the wallpaper page, the thumbnails of the scenes and of the user's own wallpapers, picking a picture.</summary>
sealed partial class Panel
{
    int galleryFilter, eyeFilter;
    bool livePreview, wallAdjust, eyesTab;   // the page has two parts: the scenes and the eyes
    double previewAt;
    readonly Target preview = new();

    List<Scenes.Def> Gallery()
    {
        var result = new List<Scenes.Def>(); int filter = eyesTab ? eyeFilter : galleryFilter;
        if (filter == 1 || filter == 2 && !eyesTab)
        {
            foreach (string key in filter == 1 ? C.Favorites : C.RecentScenes)
                if (Array.Find(Scenes.All, d => d.Key == key) is Scenes.Def def && def.Follow == eyesTab) result.Add(def);
        }
        else if (eyesTab)
        {
            foreach (var d in Scenes.All) if (d.Follow && (filter == 0 || d.Group == (filter == 2 ? "naruto" : filter == 3 ? "anime" : "eyes"))) result.Add(d);
        }
        else for (int i = 0; i < Scenes.FirstEye; i++)
        {
            // Keep the on-disk scene indices stable while featuring the new collection.
            var d = Scenes.All[(i + 21) % Scenes.FirstEye];
            bool warm = (d.Accent >> 16 & 255) > (d.Accent & 255);
            if (galleryFilter switch
            {
                3 => warm, 4 => !warm, 5 => d.Group == "land", 6 => d.Group == "city",
                7 => d.Group == "space", 8 => d.Group == "design", _ => true
            }) result.Add(d);
        }
        return result;
    }

    float Wall()
    {
        thumbWant = livePreview = false;
        float y = 70 - scroll; int cols = 3; float tw = (WW - 12 * (cols - 1)) / cols, th = tw * .5625f; bool made = false;
        float half = (WW - 8) / 2; void Part(bool eyes) { eyesTab = eyes; wallAdjust = false; scroll = scrollTo = 0; }
        Theme.Button(c, ui, "wtab0", X0, y, half, 42, T("Сцени", "Scenes") + "  " + Scenes.FirstEye, () => Part(false), Ico.Picture, selected: !eyesTab, focused: !eyesTab);
        Theme.Button(c, ui, "wtab1", X0 + half + 8, y, half, 42, T("Очі", "Eyes") + "  " + (Scenes.All.Length - Scenes.FirstEye), () => Part(true), Ico.Eye, selected: eyesTab, focused: eyesTab);
        y += 54;
        if (!eyesTab) y = WallSources(y);
        else if (!wallAdjust) Num("eyetap", T("Зіниця на клік", "Pupil on a click"), C.EyeTap, 0, 200, "%", v => { if ((int)v == C.EyeTap) return; C.EyeTap = (int)v; if (app.Views.Count > 0) app.Click(app.Views[0], app.Views[0].LW / 2, app.Views[0].LH / 2); }, ref y, 5);   // the eye on the desktop shows at once how strong it is
        float filterX = X0;
        string[] filters = eyesTab ? new[] { T("Усі", "All"), T("Улюблені", "Favourites"), T("Наруто", "Naruto"), T("Інші аніме", "Other anime"), T("Інші", "Other") } :
            new[] { T("Усі", "All"), T("Улюблені", "Favourites"), T("Недавні", "Recent"), T("Теплі", "Warm"), T("Холодні", "Cool"), T("Природа", "Nature"), T("Місто", "City"), T("Космос", "Space"), T("Дизайн", "Design") };
        for (int i = 0; i < filters.Length; i++)
        {
            if (i == 5) { filterX = X0; y += 38; }
            int filter = i;
            filterX += Chip((eyesTab ? "eyef" : "filter") + i, filters[i], null, filterX, y, (eyesTab ? eyeFilter : galleryFilter) == i, () =>
            {
                if (eyesTab) eyeFilter = filter; else galleryFilter = filter; wallAdjust = false; scroll = scrollTo = 0;
            }) + 8;
        }
        Theme.Button(c, ui, "adjustScene", X0 + WW - 194, y, 194, 34, wallAdjust ? T("До галереї", "Back to gallery") : T("Налаштувати", "Adjust wallpaper"), () =>
        {
            wallAdjust = !wallAdjust; scroll = scrollTo = 0;
        }, Ico.Sliders, selected: wallAdjust);
        y += 44;
        if (wallAdjust) return SceneSettings(y);
        int uCount = galleryFilter == 0 && !eyesTab ? Scenes.UserDefs.Count + wallFiles.Count : 0;
        if (uCount > 0)
        {
            Head(T("МОЇ ШПАЛЕРИ З ПАПКИ", "MY WALLPAPERS FOLDER"), ref y);
            for (int uiIdx = 0; uiIdx < uCount; uiIdx++)
            {
                float x = X0 + uiIdx % cols * (tw + 12), ty = y + uiIdx / cols * (th + 36);
                if (uiIdx < Scenes.UserDefs.Count)
                {
                    var ud = Scenes.UserDefs[uiIdx]; bool on = C.Scene == ud.Key && C.Own == "";
                    float h = ui.Button(c, "us_" + uiIdx, x, ty, tw, th + 26, () => { desk.SelectScene(ud.Key); });
                    if (thumbs.TryGetValue(ud.Key, out Target ut)) c.Image(ut.Tex, x, ty, tw, th, Theme.RadiusCard, 0, 1, 1, 0);
                    else { c.Rect(x, ty, tw, th, Theme.RadiusCard, Theme.BgElevated); if (!made) { made = true; Thumb(ud); } }
                    c.Rect(x + 8, ty + 8, 42, 18, 5, 0xBF0A0E16u);
                    c.Text("GLSL", x + 29, ty + 20.5f, 10, Theme.AccentCyan, 3, 1, 38);
                    if (on) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusCard + 2, 2f, Theme.AccentCyan); else if (h > 0) c.Line(x, ty, tw, th, Theme.RadiusCard, 1.5f, Col.A(Theme.BorderHairline, .6f + h));
                    c.Text(C.En ? ud.En : ud.Ua, x + tw / 2, ty + th + 18, 12.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, tw);
                }
                else
                {
                    string path = wallFiles[uiIdx - Scenes.UserDefs.Count];
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
                    bool isVid = ext is ".mp4" or ".mkv" or ".webm" or ".mov" or ".avi" or ".wmv";
                    bool on = C.Scene == "own" && string.Equals(C.Own, path, StringComparison.OrdinalIgnoreCase);
                    float h = ui.Button(c, "uf_" + uiIdx, x, ty, tw, th + 26, () => { desk.Remember("Шпалери", "Wallpaper"); if (app.Own?.Error != null) app.Own.Free(); C.Own = path; C.Scene = "own"; app.Save(); });
                    if (OwnThumb(path, isVid, out uint otx, out int ow, out int oh))
                    {   // a real preview (photo: decoded once at thumbnail size; video: its first frame), cropped to fill the 16:9 tile
                        float ta = tw / th, ia = ow / (float)Math.Max(1, oh), u0 = 0, u1 = 1, v0 = 0, v1 = 1;
                        if (ia > ta) { float k = ta / ia; u0 = (1 - k) / 2; u1 = u0 + k; } else { float k = ia / ta; v0 = (1 - k) / 2; v1 = v0 + k; }
                        c.Image(otx, x, ty, tw, th, Theme.RadiusCard, u0, v0, u1, v1);
                        if (isVid) c.Icon(Ico.Play, x + tw / 2 - 12, ty + th / 2 - 12, 24, 0xE6FFFFFF);
                    }
                    else
                    {   // still decoding (or it cannot be read): the tile says so honestly
                        c.Grad(x, ty, tw, th, Theme.RadiusCard, isVid ? 0x448B5CF6u : 0x4422D3EEu, 0x3310151Fu, 45);
                        c.Icon(isVid ? Ico.Play : Ico.Picture, x + tw / 2 - 14, ty + th / 2 - 14, 28, on ? Theme.AccentCyan : Theme.InkPrimary);
                    }
                    c.Rect(x + 8, ty + 8, 46, 18, 5, 0xBF0A0E16u);
                    c.Text(isVid ? T("ВІДЕО", "VIDEO") : T("ФОТО", "PHOTO"), x + 31, ty + 20.5f, 10, Theme.InkPrimary, 2, 1, 42);
                    if (on) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusCard + 2, 2f, Theme.AccentCyan); else if (h > 0) c.Line(x, ty, tw, th, Theme.RadiusCard, 1.5f, Col.A(Theme.BorderHairline, .6f + h));
                    c.Text(name, x + tw / 2, ty + th + 18, 12.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, tw);
                }
            }
            y += ((uCount + cols - 1) / cols) * (th + 36) + 8;
        }

        var gallery = Gallery();
        Head((eyesTab ? T("ОЧІ ДИВЛЯТЬСЯ НА КУРСОР", "THE EYES WATCH THE CURSOR") : T("ЖИВІ СЦЕНИ", "LIVE SCENES")) + "   /   " + gallery.Count, ref y);
        for (int i = 0; i < gallery.Count; i++)
        {
            var d = gallery[i];
            float x = X0 + i % cols * (tw + 12), ty = y + i / cols * (th + 36);
            if (ty > PH + th || ty + th + 32 < -th) continue;
            bool on = C.Scene == d.Key;
            string id = "scene_" + d.Key;
            float hover = ui.Button(c, id, x, ty, tw, th + 26, () => desk.SelectScene(d.Key));
            bool animate = ui.Hot == id && !C.ReducedMotion && !app.Lite && !app.SafeMode && !app.Battery && !app.Game;
            if (animate)
            {
                livePreview = true;
                if (app.Now >= previewAt || preview.Tex == 0)
                {
                    detailScene = ""; previewAt = app.Now + 1.0 / 24;
                    float look = d.Follow ? (float)(app.Now % 1000) : 0;   // an eye looks around in its preview
                    Scenes.Render(d.Key, preview, 320, 180, app.Now + 40, .5f + .42f * MathF.Sin(look * 1.3f), .5f + .36f * MathF.Sin(look * .9f), .8f,
                        C.Tunes.TryGetValue(d.Key, out var tune) ? tune : Tune.Def);
                }
            }
            if (animate) c.Image(preview.Tex, x, ty, tw, th, Theme.RadiusCard, 0, 1, 1, 0);
            else if (thumbs.TryGetValue(d.Key, out Target t)) c.Image(t.Tex, x, ty, tw, th, Theme.RadiusCard, 0, 1, 1, 0);
            else
            {
                c.Rect(x, ty, tw, th, Theme.RadiusCard, Theme.BgElevated);
                thumbWant = true;
                if (!made) { made = true; Thumb(d); }
            }
            bool favorite = C.Favorites.Contains(d.Key);
            float fav = ui.Button(c, "fav_" + d.Key, x + tw - 34, ty + 4, 30, 30, () =>
            {
                if (!C.Favorites.Remove(d.Key)) C.Favorites.Add(d.Key);
                app.Save();
            });
            c.Dot(x + tw - 19, ty + 19, 13, 0xBA0B1019);
            c.Icon("M12 2l3 6 7 1-5 5 1 7-6-3-6 3 1-7-5-5 7-1z", x + tw - 27, ty + 11, 16,
                favorite ? 0xFFFFCF68 : fav > 0 ? Col.White : 0x98FFFFFF);
            if (on || hover > 0) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusCard + 2, on ? 2 : 1, Theme.AccentCyan);
            c.Text(C.En ? d.En : d.Ua, x + 2, ty + th + 18, 12.5f, on ? Theme.AccentCyan : Theme.InkSecondary, on ? 2 : 1, 0, tw - 6);
        }
        y += ((gallery.Count + cols - 1) / cols) * (th + 36) + 6;
        if (gallery.Count == 0)
        {
            c.Text((eyesTab ? eyeFilter : galleryFilter) == 1 ? T("Позначте сцени зіркою, щоб створити добірку.", "Star scenes to make a playlist.")
                : T("Виберіть сцену в розділі «Усі».", "Choose a scene in All."), X0 + 4, y + 22, 14, Theme.InkSecondary);
            y += 60;
        }
        return SceneSettings(y);
    }

    /// <summary>where wallpapers of the user's own come from: the folder, YouTube, and what is wrong with the one chosen</summary>
    float WallSources(float y)
    {
        string wallDir = Scenes.WallpapersDir(app.P.DataDir);
        // Folder bar for user wallpapers (.png/.jpg/.mp4/.glsl)
        c.Rect(X0, y, WW, 56, Theme.RadiusRow, Theme.BgElevated);
        c.Line(X0, y, WW, 56, Theme.RadiusRow, 1f, Theme.BorderHairline);
        c.Icon(Ico.Folder, X0 + 14, y + 19, 18, Theme.AccentCyan);
        c.Text(T("Папка шпалер: …\\YamatoDesktop\\wallpapers", "Wallpapers folder: …\\YamatoDesktop\\wallpapers"), X0 + 40, y + 23, 13.5f, Theme.InkPrimary, 2, 0, WW - 360);
        c.Text(T("Покладіть фото, відео чи .glsl сюди", "Drop photos, videos, or .glsl here"), X0 + 40, y + 42, 11.5f, Theme.InkMuted, 1, 0, WW - 360);
        string oLbl = T("Відкрити", "Open"), pLbl = T("Обрати…", "Browse…"), rLbl = T("Оновити", "Refresh");
        float rw = c.Measure(rLbl, 13, 2) + 28, pwBtn = c.Measure(pLbl, 13, 2) + 28, owBtn = c.Measure(oLbl, 13, 2) + 44;
        Chip("wdir_ref", rLbl, null, X0 + WW - rw - 10, y + 12, false, () =>
        {
            Scenes.EnsureWallpapersDir(app.P.DataDir);
            Scenes.LoadUserScenes(wallDir);
            wallFiles.Clear(); wallFiles.AddRange(Scenes.UserWallpapers(wallDir));
            foreach (Target target in thumbs.Values) target.Free();
            thumbs.Clear(); preview.Free(); FreeOwnThumbs();
            if (app.Own?.Error != null) app.Own.Free();
            app.Changed();
            if (View != null) View.Dirty = true;
        });
        Chip("wdir_pick", pLbl, null, X0 + WW - rw - pwBtn - 18, y + 12, false, PickOwn);
        Chip("wdir_open", oLbl, Ico.Folder, X0 + WW - rw - pwBtn - owBtn - 26, y + 12, false, () => { Scenes.EnsureWallpapersDir(app.P.DataDir); app.P.OpenUrl(wallDir); });
        y += 66;

        if (app.P.TubeOk || app.NoSave) y = TubeCard(y); else if (OperatingSystem.IsWindows()) y = NoTubeCard(y);
        if (C.Scene == "own" && Tube.Is(C.Own) && app.Own?.Error != null)
            y += DrawBanner(y, Theme.StatusWarn, Tube.Why(app.Own.Error, C.En), T("Знайти інше…", "Find another…"), () => app.P.BrowseTube(NearView, C.En, ""));
        else if (C.Scene == "own" && (string.IsNullOrEmpty(C.Own) || app.Own?.Error != null))
        {
            bool missing = string.IsNullOrEmpty(C.Own) || app.Own?.Error == "no file";
            y += DrawBanner(y, Theme.StatusWarn, missing
                ? T("Файл недоступний. Під’єднайте диск і натисніть «Оновити».", "File unavailable. Reconnect your drive and press Refresh.")
                : T("Не вдалося відкрити файл. Спробуйте інше фото чи відео.", "Unable to open this file. Try another photo or video."),
                T("Змінити…", "Browse…"), PickOwn);
        }
        else if (C.Scene.StartsWith("user:", StringComparison.Ordinal) && !Scenes.Find(C.Scene).User)
            y += DrawBanner(y, Theme.StatusWarn, T("Сцену не знайдено. Поверніть файл .glsl і натисніть «Оновити».", "Scene missing. Restore the .glsl file and press Refresh."), "", null);
        return y;
    }
    View NearView => app.Views.Find(v => v.Main) ?? (app.Views.Count > 0 ? app.Views[0] : null);
    string tubeNote = ""; double tubeNoteAt;
    /// <summary>YouTube: find a video in our own window, or take the link from the clipboard; the videos chosen lately</summary>
    float TubeCard(float y)
    {
        bool has = C.Tubes.Count > 0; float h = has ? 100 : 56;
        c.Rect(X0, y, WW, h, Theme.RadiusRow, Theme.BgElevated); c.Line(X0, y, WW, h, Theme.RadiusRow, 1f, Theme.BorderHairline);
        c.Icon(Ico.Play, X0 + 14, y + 19, 18, Theme.AccentCyan);
        string find = T("Знайти відео", "Find a video"), paste = T("Вставити посилання", "Paste a link"); float fw = c.Measure(find, 13, 2) + 44, pw = c.Measure(paste, 13, 2) + 28;
        bool note = tubeNote != "" && app.Now - tubeNoteAt < 6; float tw = WW - fw - pw - 76;
        c.Text(T("Відео з YouTube шпалерами", "A YouTube video as the wallpaper"), X0 + 40, y + 23, 13.5f, Theme.InkPrimary, 2, 0, tw);
        c.Text(note ? tubeNote : T("Грає по колу. Потрібен інтернет", "On repeat. Needs the internet"), X0 + 40, y + 42, 11.5f, note ? Theme.StatusWarn : Theme.InkMuted, 1, 0, tw);
        Chip("tube_paste", paste, null, X0 + WW - pw - 10, y + 12, false, () =>
        {
            string id = Tube.IdOf(app.P.Clipboard() ?? "");
            if (id != "") { tubeNote = ""; desk.SetTube(id, ""); } else { tubeNote = T("Спершу скопіюйте посилання на відео", "Copy a link to a video first"); tubeNoteAt = app.Now; app.Animate(.3); }
        });
        Chip("tube_find", find, Ico.Search, X0 + WW - pw - fw - 18, y + 12, false, () => app.P.BrowseTube(NearView, C.En, ""));
        if (has)
        {
            float x = X0 + 12; string now = C.Scene == "own" ? Tube.IdOf(C.Own) : "";
            for (int i = 0; i < C.Tubes.Count; i++)
            {
                var (id, title) = C.Tubes[i]; string t = title == "" ? id : title; while (t.Length > 4 && c.Measure(t, 13, 2) > 190) t = t[..^(t.EndsWith('…') ? 2 : 1)].TrimEnd() + "…";
                float w = c.Measure(t, 13, 2) + 28; if (x + w + 22 > X0 + WW - 12) break;
                Chip("tube_" + i, t, null, x, y + 57, id == now, () => desk.SetTube(id, title)); x += w;
                float off = ui.Button(c, "tubex" + i, x, y + 57, 22, 32, () => { C.Tubes.RemoveAll(v => v.id == id); app.Save(); }); c.Icon(Ico.Close, x + 5, y + 67, 12, Col.Mix(Theme.InkMuted, Theme.StatusError, off)); x += 26;
            }
        }
        y += h + 6; if (!has) return y + 4;
        void Hear() => app.Own.Sound(C.TubeVol, C.TubeCc, C.En);
        if (C.Scene == "own" && Tube.IdOf(C.Own) != "")
        {
            string title = app.Own?.Title is { Length: > 0 } t ? t : T("Відео", "Video"); bool off = app.BgPaused;
            Theme.Row(c, ui, "tube_play", X0, y, WW, 48, title, off ? T("на паузі, натисни, щоб грало", "paused, click to play") : T("грає, натисни для паузи", "playing, click to pause"), off ? Ico.Play : Ico.Pause, () => desk.Command("pausebg")); y += 54;
        }
        Num("tvol", T("Гучність відео", "Video volume"), C.TubeVol, 0, 100, "%", v => { C.TubeVol = (int)v; Hear(); }, ref y, 5);
        Switch("tcc", T("Субтитри", "Captions"), T("якщо вони є у відео", "when the video has them"), C.TubeCc, () => { C.TubeCc = !C.TubeCc; Hear(); app.Save(); }, ref y);
        return y + 4;
    }
    /// <summary>Windows 10 without WebView2: what is missing and where to get it (the program itself downloads nothing)</summary>
    float NoTubeCard(float y)
    {
        const float h = 56; c.Rect(X0, y, WW, h, Theme.RadiusRow, Theme.BgElevated); c.Line(X0, y, WW, h, Theme.RadiusRow, 1f, Theme.BorderHairline);
        c.Icon(Ico.Play, X0 + 14, y + 19, 18, Theme.InkMuted); string get = T("Сторінка Microsoft", "Microsoft page"); float gw = c.Measure(get, 13, 2) + 44;
        c.Text(T("Відео з YouTube шпалерами", "A YouTube video as the wallpaper"), X0 + 40, y + 23, 13.5f, Theme.InkPrimary, 2, 0, WW - gw - 60);
        c.Text(T("Потрібен безкоштовний Microsoft Edge WebView2 Runtime", "Needs the free Microsoft Edge WebView2 Runtime"), X0 + 40, y + 42, 11.5f, Theme.StatusWarn, 1, 0, WW - gw - 60);
        Chip("tube_get", get, Ico.Out, X0 + WW - gw - 10, y + 12, false, () => app.P.OpenUrl("https://developer.microsoft.com/microsoft-edge/webview2/"));
        return y + h + 10;
    }
    float SceneSettings(float y)
    {
        Head(T("АВТОЗМІНА СЦЕН", "ROTATION"), ref y);
        Pick("rotate", C.Favorites.Count == 0 ? Scenes.Find(C.Scene).Follow ? T("Усі очі", "All the eyes") : T("Усі вбудовані", "All built-ins") : T("Улюблені", "Favourites"),
            new (string, bool, Action)[] {
                (T("Вимк.", "Off"), C.RotateMinutes == 0, () => { C.RotateMinutes = 0; app.Save(); }),
                (T("15 хв", "15 min"), C.RotateMinutes == 15, () => { C.RotateMinutes = 15; app.Save(); }),
                (T("1 год", "1 h"), C.RotateMinutes == 60, () => { C.RotateMinutes = 60; app.Save(); }),
                (T("6 год", "6 h"), C.RotateMinutes == 360, () => { C.RotateMinutes = 360; app.Save(); }) }, ref y);
        Num("dim", T("Затемнення", "Dim"), C.Dim, 0, 80, "%", v => C.Dim = (int)v, ref y);
        if (C.Scene == "own")
        {
            Pick("fit", T("Розмір картинки", "Picture size"), new (string, bool, Action)[] { (T("Заповнити", "Fill"), C.Fit == 0, () => { C.Fit = 0; app.Save(); }), (T("Вмістити", "Fit"), C.Fit == 1, () => { C.Fit = 1; app.Save(); }), (T("Розтягнути", "Stretch"), C.Fit == 2, () => { C.Fit = 2; app.Save(); }) }, ref y);

        }
        else if (More("wall", ref y))
        {
            string k = C.Scene; Tune u = C.Tunes.TryGetValue(k, out Tune w) ? w : Tune.Def;
            Num("sp", T("Швидкість", "Speed"), u.Speed * 100, 0, 200, "%", v => { Tune n = u; n.Speed = v / 100; C.Tunes[k] = n; }, ref y, 5);
            Num("scenezoom", T("Масштаб", "Zoom"), u.Zoom * 100, 50, 200, "%", v => { Tune n = u; n.Zoom = v / 100; C.Tunes[k] = n; }, ref y);
            Num("tint", T("Відтінок віджетів", "Widget colour tint"), u.Tint * 100, 0, 100, "%", v =>
            {
                Tune n = u; n.Tint = v / 100; n.C1 = A; n.C2 = B; C.Tunes[k] = n;
            }, ref y);
            Num("br", T("Яскравість", "Brightness"), u.Bright * 100, 30, 140, "%", v => { Tune n = u; n.Bright = v / 100; C.Tunes[k] = n; }, ref y);
            Num("sa", T("Насиченість", "Saturation"), u.Sat * 100, 0, 200, "%", v => { Tune n = u; n.Sat = v / 100; C.Tunes[k] = n; }, ref y);
        }
        return y;
    }
    void Thumb(Scenes.Def d)
    {
        var t = new Target(); try { Scenes.Render(d.Key, t, 320, 180, 40, .5f, .5f, .8f, Tune.Def); } catch (Exception e) { Log.Add(d.Key + ": " + e.Message); } thumbs[d.Key] = t; View.Dirty = true;
    }
    /* ------------------------------------------------ thumbnails of the user's own wallpapers (2.1) ------------------------------------------------ */
    readonly Dictionary<string, (uint tex, int w, int h)> ownTex = new(); readonly Dictionary<string, Pix> ownDone = new(); readonly HashSet<string> ownBusy = new(), ownBad = new(); readonly Dictionary<string, Picture> filmTex = new();
    int thumbGeneration;
    const int MaxFilmThumbs = 4;   // every paused film keeps one decoded frame in video memory: only the first few get a preview
    bool OwnThumb(string path, bool film, out uint tex, out int w, out int h)
    {
        tex = 0; w = h = 0; lock (ownDone) { if (ownBad.Contains(path)) return false; } thumbWant = true;
        if (film)
        {
            if (!filmTex.TryGetValue(path, out Picture p)) { if (filmTex.Count >= MaxFilmThumbs) return false; filmTex[path] = p = new Picture(); }
            if (p.Ready(path) && p.W > 0) { p.Pause(true); tex = p.Tex; w = p.W; h = p.H; return tex != 0; }
            if (p.Error != null) lock (ownDone) ownBad.Add(path);
            return false;
        }
        lock (ownDone) { if (ownDone.Remove(path, out Pix px)) ownTex[path] = (Picture.Load(px), px.W, px.H); }
        if (ownTex.TryGetValue(path, out var t)) { tex = t.tex; w = t.w; h = t.h; return true; }
        if (ownBusy.Add(path))
        {
            int generation = thumbGeneration;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Pix px = null;
                try { px = Decoder.File(path, 480); }
                catch (Exception e) { Log.Add("thumb: " + e.GetType().Name); }
                lock (ownDone)
                {
                    if (generation != thumbGeneration) return;
                    if (px != null) ownDone[path] = px; else ownBad.Add(path);
                }
                if (View != null) View.Dirty = true;
            });
        }
        return false;
    }
    void FreeOwnThumbs()
    {
        foreach (var t in ownTex.Values) { uint x = t.tex; GL.Drop(ref x); } ownTex.Clear(); lock (ownDone) { thumbGeneration++; ownDone.Clear(); ownBad.Clear(); } ownBusy.Clear();
        foreach (Picture p in filmTex.Values) p.Free(); filmTex.Clear();
    }
    volatile string picked; volatile bool picking; Config pickerOwner;
    void PickOwn()
    {
        if (picking || picked != null) return; pickerOwner = C; picking = true;
        var t = new Thread(() => { try { picked = app.P.PickPicture(); } catch (Exception e) { Log.Add("file dialog: " + e.Message); } picking = false; }) { IsBackground = true }; if (OperatingSystem.IsWindows()) t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    public void Tick()
    {
        SwapMini(); if (goneBack != null && app.Now > goneUntil) { goneBack = null; if (View != null) View.Dirty = true; }
        string f = picked;
        if (f == null) return;
        picked = null;
        if (pickerOwner != C || f.Length == 0) return;
        if (page != "onboard") { desk.Remember("Шпалери", "Wallpaper"); if (app.Own?.Error != null) app.Own.Free(); }
        C.Own = f; C.Scene = "own";
        if (page == "onboard") onbWallPicked = true;
        else app.Save();
        if (View != null) View.Dirty = true;
    }
}
