using System;
using System.Collections.Generic;
using System.IO;

namespace Yamato;

/// <summary>The lists of the settings (tasks, reminders, desktops, AIs), the text field and the notice of a new version, pressed like with the mouse
/// and the keyboard on the real drawing (L2, part of --desk; alone: --desk &lt;folder that ends with "lists"&gt;)</summary>
static unsafe partial class Test
{
    static int Lists(App app, View desk, Target t, string dir)
    {
        int bad = 0; Config c = app.C; Panel panel = app.Desk.Panel; bool still = c.ReducedMotion, en0 = c.En; c.ReducedMotion = true; c.En = false; c.Onboarded = true; app.Desk.ForgetUndo();
        var tasks0 = c.Tasks.ToArray(); var rems0 = c.Rems.ToArray(); var ais0 = c.Ais.ToArray(); var profs0 = c.Profs.ToArray(); string note0 = c.Note, cur0 = c.ProfCur;
        View was = panel.View, q = new View { Id = "panel", W = 1410, H = 960, Scale = 1.5f }; panel.View = q; t.Fit(q.W, q.H);
        void Draw(int n = 1) { for (int i = 0; i < n; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } }
        Ui.Zone Zone(string id) { Draw(); return q.Ui.Zones.FindLast(z => z.Id == id); }
        bool On(string id) => Zone(id).Id != null;
        void Put(Ev e, float x = 0, float y = 0, int n = 0) => panel.Input(q.Ui, e, x, y, n);
        bool Press(string id, float at = .5f)
        {
            var z = Zone(id); if (z.Id == null) return false; float x = z.X + z.W * at, y = z.Y + z.H / 2; int i = q.Ui.At(x, y); if (i < 0 || q.Ui.Zones[i].Id != id) return false;
            Put(Ev.Move, x, y); Put(Ev.Down, x, y); Put(Ev.Up, x, y); Draw(); return true;
        }
        void Type(string s) { foreach (char ch in s) Put(Ev.Char, 0, 0, ch); }
        void Key(int k) => Put(Ev.Key, 0, 0, k);
        void Shot(string name) { Draw(2); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "list-" + name + ".png"), q.W, q.H); }
        // the handle of the row a goes to the row b, a little past its middle; let go, or Esc while the button is still down
        bool Drag(int a, int b, bool esc = false, string shot = "")
        {
            var z = Zone("grip" + a); var to = Zone("grip" + b); if (z.Id == null || to.Id == null) return false; float x = z.X + z.W / 2, y = z.Y + z.H / 2, y1 = to.Y + to.H / 2 + (b > a ? 6 : -6);
            Put(Ev.Down, x, y); for (int i = 1; i <= 8; i++) { Put(Ev.Move, x, y + (y1 - y) * i / 8); Draw(2); } if (shot != "") Shot(shot); if (esc) { Key(6); Draw(); } Put(Ev.Up, x, y1); Draw(); return true;
        }
        string Now() => string.Join("|", c.Tasks.ConvertAll(k => (k.Done ? "+" : "") + (k.Star ? "*" : "") + k.T));
        void Fill(params string[] words) { c.Tasks.Clear(); foreach (string w in words) c.Tasks.Add(new Todo { T = w.TrimStart('+'), Done = w[0] == '+' }); c.TaskLast = false; c.TaskDone = 0; panel.Test("tasks"); Draw(); }

        // tasks: the button, Enter, nothing to add
        Fill("А", "Б", "+В"); bool dull = !On("tnew"); Type("   "); dull &= !On("tnew"); Type("Купити молоко"); bool made = Press("tnew") && Now() == "Купити молоко|А|Б|+В" && !On("tnew"); Type("Ще одна\r"); made &= Now() == "Ще одна|Купити молоко|А|Б|+В";
        Ok2(dull && made, "Tasks: the button Add and Enter add a task, an empty one is not added", ref bad);
        bool set = Press("tset") && Press("tplace1") && c.TaskLast; Type("Остання"); set &= Press("tnew") && Now().EndsWith("Остання"); set &= Press("tafter1") && c.TaskDone == 1 && Press("tafter2") && c.TaskDone == 2 && Tasks.Order(c).Count == 5 && Tasks.Order(c, false).Count == 6 && Press("tset") && !On("tplace0");
        Ok2(set, "Tasks: where a new one goes and what becomes of the done ones is set on the page", ref bad);

        // editing in the row
        Fill("Перша", "Друга", "Третя"); Type("чернетка"); bool edit = Press("te1"); Key(4); Type(" змінена"); Shot("edit"); edit &= Now() == "Перша|Друга|Третя"; Type("\r"); edit &= Now() == "Перша|Друга змінена|Третя" && Press("tnew") && Now().StartsWith("чернетка|Перша");
        edit &= Press("te0"); Key(4); Type("!!!"); Key(6); edit &= Now().StartsWith("чернетка|Перша") && panel.View == q && Press("te0"); Key(4); Type("1"); edit &= Press("tok") && Now().StartsWith("чернетка1|"); edit &= Press("te0"); for (int i = 0; i < 30; i++) Type("\b"); Type("\r"); edit &= Now().StartsWith("чернетка1|");
        edit &= Press("te2"); Key(4); Type("?"); panel.Test("rem"); edit &= Now().Contains("Друга змінена?"); panel.Test("tasks"); Ok2(edit, "Tasks: a click on the words edits them; Enter, the tick and another page keep them, Esc and an empty line do not; what stood in the upper field stays", ref bad);
        Fill("абвгд"); Press("te0", .002f); Type("1"); var tz = Zone("text"); Put(Ev.Down, tz.X + tz.W - 4, tz.Y + 8); Put(Ev.Up, tz.X + tz.W - 4, tz.Y + 8); Type("2\r"); Ok2(Now() == "1абвгд2", "Tasks: the cursor stands where the click was", ref bad);

        // order: with the mouse, Esc, the keyboard; the open and the done ones stay apart
        Fill("1", "2", "3", "+4", "+5"); bool move = Drag(0, 2, shot: "drag") && Now() == "2|3|1|+4|+5" && Drag(2, 1) && Now() == "2|1|3|+4|+5" && Drag(0, 4) && Now() == "1|3|2|+4|+5" && Drag(4, 3) && Now() == "1|3|2|+5|+4" && Drag(0, 2, esc: true) && Now() == "1|3|2|+5|+4";
        Ok2(move, "Tasks: a row is dragged to its new place, Esc puts it back, the done ones stay below", ref bad);
        Fill("1", "2", "3"); for (int i = 0; i < 60 && Now() == "1|2|3"; i++) { Key(11); Key(8); } string once = Now(); Key(8); string twice = Now(); Key(8); string end = Now(); Key(3); Ok2(once == "2|1|3" && twice == "2|3|1" && end == twice && Now() == "1|2|3", "Tasks: the arrow keys move the row whose handle has the focus", ref bad);
        c.Tasks.Clear(); for (int i = 0; i < 30; i++) c.Tasks.Add(new Todo { T = "n" + i }); panel.Test("tasks"); Draw(2); { var g = Zone("grip0"); float x = g.X + 14, y = g.Y + 20; Put(Ev.Down, x, y); for (int i = 0; i < 260; i++) { Put(Ev.Move, x, q.LH - 6); Draw(); } Put(Ev.Up, x, q.LH - 6); Draw(); } Ok2(c.Tasks.FindIndex(k => k.T == "n0") > 15, $"Tasks: at the edge of the page the list runs on while a row is held (to {c.Tasks.FindIndex(k => k.T == "n0")})", ref bad);

        // a star, the bin and the way back
        Fill("1", "2", "+3", "4"); bool star = Press("ts1") && Now() == "*2|1|+3|4" && Press("ts0") && Now() == "2|1|+3|4"; Ok2(star, "Tasks: a star brings a task to the top", ref bad);
        bool bin = Press("td1") && Now() == "2|+3|4" && On("lundo"); Shot("undo"); bin &= Press("lundo") && Now() == "2|1|+3|4" && !On("lundo") && Press("tclear") && Now() == "2|1|4"; Put(Ev.Char, 0, 0, 26); bin &= Now() == "2|1|+3|4"; bin &= Press("te0") && !On("te0") && Press("td1") && On("text"); Type("\r"); panel.Test("rem"); bin &= !On("lundo");
        Ok2(bin, "Tasks: what was deleted comes back to its place with Undo or Ctrl+Z", ref bad);

        // reminders: the day of a new one and of an old one, the calendar, the order inside a day
        c.Rems.Clear(); panel.Test("rem"); Type("Лист"); bool rem = Press("rday2") && Press("rnew") && c.Rems.Count == 1 && c.Rems[0].D == Rems.Plus(1); Type("Дзвінок"); rem &= Press("rnew") && Rems.Order(c)[0].T == "Дзвінок" && Drag(0, 1) && Rems.Order(c)[0].T == "Лист";
        rem &= Press("rday4") && Press("rdaynext"); Shot("calendar"); rem &= Press("rdayd15") && !On("rdayd15"); Type("Стоматолог\r"); DateTime next = DateTime.Now.AddDays(1 - DateTime.Now.Day).AddMonths(1); rem &= c.Rems.Exists(r => r.T == "Стоматолог" && r.D == next.ToString("yyyy-MM") + "-15");
        rem &= Press("re0") && Press("reday1") && Rems.Order(c)[0].D == Rems.Plus(1); Shot("rem-edit"); Type("\r"); rem &= Rems.Order(c)[0].T == "Лист" && Rems.Order(c)[0].D == Rems.Today; rem &= Press("re1"); Key(4); Type("X"); rem &= Press("reday0"); Key(6); rem &= !c.Rems.Exists(r => r.T.EndsWith("X") || r.D == "") && Press("rd0") && c.Rems.Count == 2 && Press("lundo") && c.Rems.Count == 3;
        Ok2(rem, "Reminders: added with a day, the day changed, a day picked in the calendar, dragged inside a day, deleted and back", ref bad);
        while (c.Rems.Count < Rems.Max) c.Rems.Add(new Rem { T = "r" + c.Rems.Count }); panel.Test("rem"); Type("Зайве"); Press("rnew"); Ok2(c.Rems.Count == Rems.Max, "Reminders: a full list takes no more", ref bad);

        // the note: a long one is seen to its end, the click and the keys find their line, an emoji is one letter
        c.Note = ""; panel.Test("note"); for (int i = 0; i < 60; i++) Type("рядок " + i + "\r"); Draw(); bool note = true; string step = ""; void N(bool ok, string s) { note &= ok; if (!ok) step += " " + s; } N(c.Note.StartsWith("рядок 0\n", StringComparison.Ordinal) && c.Note.EndsWith("рядок 59\n", StringComparison.Ordinal), "typed"); Type("кінець"); Shot("note"); N(c.Note.EndsWith("\nкінець", StringComparison.Ordinal), "1");
        var nz = Zone("text"); Put(Ev.Wheel, 0, 0, 60); Draw(); Put(Ev.Down, nz.X + 20, nz.Y + 24); Put(Ev.Up, nz.X + 20, nz.Y + 24); Type("А"); N(c.Note.StartsWith("Арядок 0\n", StringComparison.Ordinal), "2"); Key(8); Type("Б"); N(c.Note.Contains("\nрБядок 1\n"), "3"); Key(4); Type("В"); N(c.Note.Contains("\nрБядок 1В\n"), "4");
        Type("\U0001F600"); N(c.Note.Contains("1В\U0001F600\n"), "5"); Key(1); Key(2); Type("\b"); N(c.Note.Contains("\nрБядок 1В\n") && c.Snapshot().ToJsonString().Length > 100, "6"); Put(Ev.Char, 0, 0, 127); N(c.Note.Contains("\nрБядок \n"), "7");
        Ok2(note, "Note: the text scrolls, the click and the arrow keys find their line, an emoji is one letter, Ctrl+Backspace takes a word" + step + (note ? "" : ": " + c.Note[..60].Replace("\n", "/")), ref bad);
        Fill("x"); Type(new string('щ', 120)); Draw(2); tz = Zone("text"); Shot("long-line"); Ok2(tz.W > 0 && Press("tnew") && c.Tasks[0].T.Length == 120, "The line of a field moves along with the cursor", ref bad);

        // the desktops: dragged, and back with the Undo of the settings
        c.Profs.Clear(); foreach (string n in new[] { "a", "b", "c" }) c.Profs.Add(new Prof { Id = "p" + n, Name = "Стіл " + n, Scene = "glass" }); c.ProfCur = "pb"; app.Desk.ForgetUndo(); panel.Test("prof"); Draw(3); string Desks() => string.Join("", c.Profs.ConvertAll(p => p.Id[1..]));
        bool prof = Drag(0, 1, shot: "desktops") && Desks() == "bac" && app.Desk.CanUndo && Press("pundo") && Desks() == "abc"; app.Desk.ForgetUndo(); prof &= Press("pepa") && Drag(0, 2) && Desks() == "bca"; app.Desk.ForgetUndo(); Ok2(prof, "My desktops: the order is changed with the handle and comes back with Undo", ref bad);
        c.Ais.Clear(); c.Ais.AddRange(new[] { new Ai { Id = "gpt", Used = 10, Reset = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 9000 }, new Ai { Id = "gpt", Hours = 168 }, new Ai { Id = "claude" }, new Ai { Id = "gemini", Hours = 24 } }); panel.Test("wid:ai"); Draw(2); for (int i = 0; i < 3; i++) Put(Ev.Wheel, 0, 0, -1); Draw(2); string Names() => string.Join(",", c.Ais.ConvertAll(a => a.Key));
        bool ai = Drag(1, 0, shot: "ai") && Names() == "claude-5,gpt-5,gpt-168,gemini-24"; app.Desk.ForgetUndo(); Ok2(ai, "AI limits: an AI moves with all its limits, the first one opens the chat", ref bad);

        // a new version: the settings say it, the plate stands on the desktop until the user answers
        c.UpdateCheck = true; c.UpdateSeen = ""; var fresh = new Updates.Release { Tag = "v99.1.0", Ver = new Version(99, 1, 0), SetupName = "YamatoDesktop-99.1-Setup.exe", SetupUrl = "https://example.invalid/x.exe" }; panel.Test("home"); bool news = !On("hmbn"); panel.Upd.Take(fresh);
        foreach (int skin in new[] { 0, Look.Code }) foreach (bool en in new[] { false, true })
        {
            c.Skin = skin; c.En = en; string s = (skin == 0 ? "" : "-code") + (en ? "-en" : ""); panel.View = q; t.Fit(q.W, q.H); panel.Test("home"); news &= On("hmbn"); Shot("news-home" + s); panel.Test("sys"); news &= On("sysupd") && On("sysnews"); Shot("news-sys" + s); panel.Upd.Setup = "x.exe"; panel.Upd.Stage = 5; q.Canvas.Cuts = 0; Shot("news-install" + s); news &= q.Canvas.Cuts == 0; panel.Upd.Setup = null; panel.Upd.Stage = 3;
            foreach (string p in new[] { "tasks", "rem" }) { if (p == "tasks") Fill("Купити хліб", "Записати кліп для TikTok", "+Подзвонити"); else { c.Rems.Clear(); c.Rems.AddRange(rems0); panel.Test(p); } c.Tasks[0].Star = true; panel.OpenMore("tasks"); Shot(p + s); }
            panel.View = null; t.Fit(desk.W, desk.H); for (int i = 0; i < 3; i++) { app.Desk.WatchNews(); desk.Dirty = true; app.Frame(desk, app.Now, true, t.Fb); }
            { var bar = desk.Ui.Zones.Find(z => z.Id == "news_bar"); foreach (Place o in c.Places) { var g = Desk.GridOf(desk); float x = g.Px(o.X), y = g.Py(o.Y); if (Widget.Get(o.Key).Card && x < bar.X + bar.W && bar.X < x + g.S && y < bar.Y + bar.H && bar.Y < y + g.S) news = false; } }   // a free corner was there
            news &= desk.Ui.Zones.Exists(z => z.Id == "news_go") && desk.Ui.Zones.Exists(z => z.Id == "news_later"); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "list-news-desktop" + s + ".png"), desk.W, desk.H);
        }
        c.Skin = 0; c.En = false;
        {
            var z = desk.Ui.Zones.Find(k => k.Id == "news_later"); foreach (Ev e in new[] { Ev.Move, Ev.Down, Ev.Up }) app.Desk.Input(desk, e, z.X + 20, z.Y + 10, 0); app.Desk.WatchNews(); desk.Dirty = true; app.Frame(desk, app.Now, true, t.Fb);
            news &= c.UpdateSeen == "v99.1.0" && !desk.Ui.Zones.Exists(k => k.Id.StartsWith("news_")); panel.View = q; t.Fit(q.W, q.H); panel.Test("sys"); news &= On("sysnews");
        }
        Ok2(news, "A new version: the overview, the page of the system and a plate on the desktop say it; Later puts the plate away, the settings keep it", ref bad);
        panel.Upd.Take(new Updates.Release { Tag = "v" + AppInfo.Full, Ver = Updates.Local }); panel.Upd.Stage = 0;

        // the date of the big clock is whole in every design, at every size
        {
            var dry = new Canvas(); var inert = new Ui(app); Widget clock = Widget.Get("clock"); int look0 = c.ClockLook, force = Clock.Force, cut = 0, seen = 0; Clock.Force = -1; string where = "";
            foreach (int look in Clock.LookOrder) foreach (bool en in new[] { false, true }) foreach (bool h12 in new[] { false, true }) foreach (var (w, h) in clock.Sizes) for (int zoom = 75; zoom <= 250; zoom += 5) foreach (DateTime at in Clock.Widest)
            {
                float s = 172f * zoom / 100, g = 14f; dry.Begin(app.Font, 1); dry.Dry = true; dry.Cuts = 0; c.ClockLook = look; c.En = en; c.H12 = h12; Clock.At = at; inert.Begin();
                clock.Draw(new Draw { C = dry, Ui = inert, App = app, Data = app.Desk.Data, W = w * s + (w - 1) * g, H = h * s + (h - 1) * g, Bw = w, Bh = h, S = zoom / 100f, A = Col.White, B = Col.White }); seen++; if (dry.Cuts > 0) { cut++; if (where.Length < 200) where += $" {look}:{w}x{h}@{zoom}{(en ? "en" : "")}{(h12 ? "ap" : "")}"; }
            }
            Clock.At = null; Clock.Force = force; c.ClockLook = look0; c.En = false; c.H12 = false; Ok2(cut == 0, $"The big clock: the date is never cut ({seen} sizes and designs, {cut} cut{where})", ref bad);
        }
        c.Tasks.Clear(); c.Tasks.AddRange(tasks0); c.Rems.Clear(); c.Rems.AddRange(rems0); c.Ais.Clear(); c.Ais.AddRange(ais0); c.Profs.Clear(); c.Profs.AddRange(profs0); c.ProfCur = cur0; c.Note = note0; c.TaskLast = false; c.TaskDone = 0; c.UpdateSeen = ""; app.Desk.ForgetUndo(); c.ReducedMotion = still; c.En = en0; panel.Test("home"); panel.View = was; q.Free(); return bad;
    }
}
