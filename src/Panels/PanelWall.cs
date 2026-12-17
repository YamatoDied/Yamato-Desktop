using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>Settings: the wallpaper page, the thumbnails of the scenes and of the user's own wallpapers, picking a picture.</summary>
sealed partial class Panel
{
    float Wall()
    {
        float y = 70 - scroll; int cols = 4; float tw = (WW - 12 * (cols - 1)) / cols, th = tw * .5625f; bool made = false;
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
            thumbs.Clear(); FreeOwnThumbs();
            if (View != null) View.Dirty = true;
        });
        Chip("wdir_pick", pLbl, null, X0 + WW - rw - pwBtn - 18, y + 12, false, PickOwn);
        Chip("wdir_open", oLbl, Ico.Folder, X0 + WW - rw - pwBtn - owBtn - 26, y + 12, false, () => { Scenes.EnsureWallpapersDir(app.P.DataDir); app.P.OpenUrl(wallDir); });
        y += 66;

        int uCount = Scenes.UserDefs.Count + wallFiles.Count;
        if (uCount > 0)
        {
            Head(T("МОЇ ШПАЛЕРИ З ПАПКИ", "MY WALLPAPERS FOLDER"), ref y);
            for (int uiIdx = 0; uiIdx < uCount; uiIdx++)
            {
                float x = X0 + uiIdx % cols * (tw + 12), ty = y + uiIdx / cols * (th + 36);
                if (uiIdx < Scenes.UserDefs.Count)
                {
                    var ud = Scenes.UserDefs[uiIdx]; bool on = C.Scene == ud.Key && C.Own == "";
                    float h = ui.Button(c, "us_" + uiIdx, x, ty, tw, th + 26, () => { C.Own = ""; C.Scene = ud.Key; app.Save(); });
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
                    float h = ui.Button(c, "uf_" + uiIdx, x, ty, tw, th + 26, () => { C.Own = path; C.Scene = "own"; app.Save(); });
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

        Head(T("ЖИВІ GPU-СЦЕНИ (21)", "BUILT-IN GPU SCENES (21)"), ref y);
        for (int i = 0; i <= Scenes.All.Length; i++)
        {
            float x = X0 + i % cols * (tw + 12), ty = y + i / cols * (th + 36); bool own = i == 0; var d = own ? null : Scenes.All[i - 1]; bool on = own ? C.Scene == "own" : C.Scene == d.Key && C.Own == ""; float h = ui.Button(c, "s" + i, x, ty, tw, th + 26, () => { if (own) PickOwn(); else { C.Own = ""; C.Scene = d.Key; app.Save(); } });
            if (own) { c.Grad(x, ty, tw, th, Theme.RadiusCard, Col.A(Theme.AccentCyan, .42f), Col.A(Theme.AccentViolet, .42f), 45); c.Icon(Ico.Plus, x + tw / 2 - 15, ty + th / 2 - 15, 30, Theme.InkPrimary); }
            else if (thumbs.TryGetValue(d.Key, out Target t)) c.Image(t.Tex, x, ty, tw, th, Theme.RadiusCard, 0, 1, 1, 0);
            else { c.Rect(x, ty, tw, th, Theme.RadiusCard, Theme.BgElevated); if (!made) { made = true; Thumb(d); } }
            if (on) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusCard + 2, 2f, Theme.AccentCyan); else if (h > 0) c.Line(x, ty, tw, th, Theme.RadiusCard, 1.5f, Col.A(Theme.BorderHairline, .6f + h));
            c.Text(own ? T("Своє фото чи відео", "Own picture or video") : C.En ? d.En : d.Ua, x + tw / 2, ty + th + 18, 12.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, tw);
        }
        y += (Scenes.All.Length / cols + 1) * (th + 36) + 6;
        Slide("dim", T("Затемнення", "Dim"), C.Dim / 80f, C.Dim + "%", v => C.Dim = (int)(v * 80 + .5f), ref y);
        if (C.Scene == "own")
        {
            Pick("fit", T("Розмір картинки", "Picture size"), new (string, bool, Action)[] { (T("Заповнити", "Fill"), C.Fit == 0, () => { C.Fit = 0; app.Save(); }), (T("Вмістити", "Fit"), C.Fit == 1, () => { C.Fit = 1; app.Save(); }), (T("Розтягнути", "Stretch"), C.Fit == 2, () => { C.Fit = 2; app.Save(); }) }, ref y);
            if (app.Own.Error != null) { c.Text(T("Не вдалося відкрити: ", "Cannot open: ") + app.Own.Error, X0 + 4, y + 16, 13, Theme.StatusError, 1, 0, WW); y += 30; }
        }
        else if (More("wall", ref y))
        {
            string k = C.Scene; Tune u = C.Tunes.TryGetValue(k, out Tune w) ? w : Tune.Def;
            Slide("sp", T("Швидкість", "Speed"), u.Speed / 2, (int)(u.Speed * 100 + .5f) + "%", v => { Tune n = u; n.Speed = MathF.Round(v * 40) / 20; C.Tunes[k] = n; }, ref y);
            Slide("br", T("Яскравість", "Brightness"), (u.Bright - .3f) / 1.1f, (int)(u.Bright * 100 + .5f) + "%", v => { Tune n = u; n.Bright = .3f + v * 1.1f; C.Tunes[k] = n; }, ref y);
            Slide("sa", T("Насиченість", "Saturation"), u.Sat / 2, (int)(u.Sat * 100 + .5f) + "%", v => { Tune n = u; n.Sat = v * 2; C.Tunes[k] = n; }, ref y);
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
        string f = picked;
        if (f == null) return;
        picked = null;
        if (pickerOwner != C || f.Length == 0) return;
        C.Own = f; C.Scene = "own";
        if (page == "onboard") onbWallPicked = true;
        else app.Save();
        if (View != null) View.Dirty = true;
    }
}
