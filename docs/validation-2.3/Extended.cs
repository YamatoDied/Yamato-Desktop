using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Runtime.Versioning;

namespace Yamato;

// Extra checks for 2.3. This file is compiled with its own entry point in a private copy.
static unsafe partial class Test
{
    static void AssertThat(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
        Console.WriteLine("PASS " + name);
    }

    [STAThread]
    static int Main(string[] args)
    {
        string dir = Directory.CreateDirectory("roundtrip").FullName;
        string path = Path.Combine(dir, "core.json");
        Config c = new(); c.Load(dir);
        c.Note = "recovery-marker"; c.Tasks.Add("task-marker"); c.Done.Add(false);
        c.Profs.Add(new Prof { Id = "demo", Name = "demo", Scene = "own", Own = "demo.mp4" });
        c.MonScene["other"] = "user:example"; c.Onboarded = true;
        foreach (string scene in new[] { "own", "user:example", "glass" })
        {
            c.Scene = scene;
            c.Own = scene == "own" ? "photo.png" : "";
            for (int i = 0; i < 2; i++)
            {
                c.Save(); c = new Config(); c.Load(dir);
                AssertThat(c.Scene == scene && c.MonScene["other"] == "user:example" && c.Profs[0].Own == "demo.mp4" &&
                    (scene != "own" || c.Own == "photo.png"), $"media key {scene} round {i+1}");
            }
        }
        for (int i = 0; i < 10; i++)
        {
            File.WriteAllText(path, "{");
            c = new Config(); c.Load(dir);
            if (!c.ConfigRecoveredFromBackup || c.Note != "recovery-marker" || c.Tasks.Count != 1 || c.Profs.Count != 1)
                throw new InvalidDataException("Recovery content");
            c.ConfigRecoveredFromBackup = false; c.Save();
            if (c.WriteFailed) throw new IOException();
        }
        AssertThat(File.ReadAllText(path).Contains("task-marker"), "10 recoveries preserve tasks, notes and profiles");
        File.Delete(path);
        c = new Config(); c.Load(dir);
        AssertThat(c.ConfigRecoveredFromBackup && c.Note == "recovery-marker", "missing main file recovers from backup");
        string appName = @"X:\private-marker\example.exe";
        AppUse.Load(dir); AppUse.Bump(appName); AppUse.Load(dir);
        AssertThat(AppUse.Score(appName) > 0 && !File.ReadAllText(Path.Combine(dir, "apps-use.txt")).Contains("private-marker"),
            "app ranking persists with hashed paths");
        AppUse.Clear(); AppUse.Load(dir);
        AssertThat(AppUse.Score(appName) == 0, "app ranking clear survives reload");
        var platform = new FakeOverPlatform();
        var a = new App(platform) { NoSave = true };
        a.Views.Add(new View { Id = "test", Main = true, W = 1920, H = 1080, WW = 1920, WH = 1032, Scale = 1, Hz = 60 });
        a.Desk = new Desk(a);
        Files.Fake("dummy.txt");
        for (int i = 1; i <= 12; i++) a.C.Profs.Add(new Prof { Id = "p" + i, Name = "ExampleUnique" + i });
        a.Desk.Command("palette");
        a.Desk.Shell.Palette.SetPose("ExampleUnique12");
        AssertThat(a.Desk.Shell.Palette.HitCount == 1, "twelfth workspace is searchable in the command palette");
        a.Desk.Shell.CloseCenter();
        if (OperatingSystem.IsWindows() && args.Length > 0 && args[0] == "gl") RefreshStress();
        return 0;
    }

    [DllImport("opengl32.dll")] static extern byte glIsTexture(uint texture);

    [SupportedOSPlatform("windows")]
    static void RefreshStress()
    {
        var win = new Win();
        var app = new App(win) { NoSave = true };
        try
        {
            if (!app.Start(true)) throw new InvalidOperationException("OpenGL");
            AssertThat(Path.GetFullPath(win.DataDir).StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase), "hidden Windows platform uses isolated directory");
            app.Views.Add(new View { Id = "main", Main = true, W = 1920, H = 1080, WW = 1920, WH = 1032, Scale = 1, Hz = 144 });
            var q = new View { Id = "panel", W = 940, H = 640, Scale = 1 };
            var target = new Target(); target.Fit(q.W, q.H);
            var panel = app.Desk.Panel;
            panel.View = q;
            var thumbs = (Dictionary<string, Target>)typeof(Panel).GetField("thumbs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(panel);
            int released = 0;
            for (int i = 0; i < 100; i++)
            {
                panel.Test("wall");
                app.C.ReducedMotion = true;
                for (int page = 0; page < 9; page++)
                {
                    for (int frame = 0; frame < 15; frame++) { q.Dirty = true; app.Frame(q, app.Now, true, target.Fb); }
                    panel.Input(q.Ui, Ev.Key, 0, 0, 10);
                }
                panel.Test("wall"); q.Dirty = true; app.Frame(q, app.Now, true, target.Fb);
                var ids = new List<uint>();
                foreach (Target thumb in thumbs.Values) if (thumb.Tex != 0) ids.Add(thumb.Tex);
                var zone = q.Ui.Zones.Find(z => z.Id == "wdir_ref");
                float x = zone.X + zone.W / 2, y = zone.Y + zone.H / 2;
                panel.Input(q.Ui, Ev.Down, x, y, 0); panel.Input(q.Ui, Ev.Up, x, y, 0);
                GL.Finish();
                if (ids.Count != 50 || thumbs.Count != 0 || ids.Exists(id => glIsTexture(id) != 0) || GL.GetError() != 0)
                    throw new InvalidDataException("texture release " + i);
                released += ids.Count;
                panel.Test("home");
            }
            AssertThat(released == 5000, "100 gallery refreshes release 5000 built-in scene textures, no GL errors");
            target.Free(); q.Free(); app.Desk.Data.Stop();
        }
        finally { win.Dispose(); }
    }
}
