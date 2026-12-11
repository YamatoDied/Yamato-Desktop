using System;
using System.Collections.Generic;
using System.Globalization;

namespace Yamato;

sealed class Pc : Widget
{
    public Pc() { Key = "pc"; Ua = "Комп’ютер"; En = "Computer"; Icon = Ico.Chart; Sizes = new[] { (1, 1), (2, 1), (2, 2), (3, 2), (4, 2) }; }
    public override bool Live(Config c, Data d, int s) => true;

    static bool procByRam;
    static string Pct(float v) => v < 0 ? "–" : ((int)(v * 100 + .5f)) + "%";
    static uint Hot(float v, uint ok) => v > .85f ? Theme.StatusError : v > .65f ? Theme.StatusWarn : ok;
    static string Gb(double gb, bool en) => gb.ToString("0.0", CultureInfo.InvariantCulture) + (en ? " GB" : " ГБ");
    static string Gb0(double gb, bool en) => gb.ToString("0", CultureInfo.InvariantCulture) + (en ? " GB" : " ГБ");
    static string Speed(float mbs, bool en)
    {
        if (mbs >= 100) return $"{mbs.ToString("0", CultureInfo.InvariantCulture)} " + (en ? "MB/s" : "МБ/с");
        if (mbs >= 0.99f) return $"{mbs.ToString("0.0", CultureInfo.InvariantCulture)} " + (en ? "MB/s" : "МБ/с");
        if (mbs >= 0.01f) return $"{(mbs * 1024f).ToString("0", CultureInfo.InvariantCulture)} " + (en ? "KB/s" : "КБ/с");
        return "0 " + (en ? "MB/s" : "МБ/с");
    }
    static string Up(long sec, bool en)
    {
        if (sec <= 0) return "";
        long d = sec / 86400, h = (sec % 86400) / 3600, m = (sec % 3600) / 60;
        if (d > 0) return en ? $"{d}d {h}h" : $"{d}д {h}г";
        if (h > 0) return en ? $"{h}h {m}m" : $"{h}г {m}хв";
        return en ? $"{m}m" : $"{m}хв";
    }
    static string ShortCpu(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "CPU";
        s = s.Replace("(R)", "").Replace("(TM)", "").Replace("Processor", "").Replace("CPU", "").Trim();
        int at = s.IndexOf(" @ ", StringComparison.Ordinal); if (at > 4) s = s.Substring(0, at).Trim();
        at = s.IndexOf(" with ", StringComparison.OrdinalIgnoreCase); if (at > 4) s = s.Substring(0, at).Trim();
        at = s.IndexOf("-Core", StringComparison.OrdinalIgnoreCase); if (at > 4) { int sp = s.LastIndexOf(' ', at); if (sp > 4) s = s.Substring(0, sp).Trim(); }
        return s.Trim();
    }
    static string ShortGpu(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "GPU";
        return s.Replace("NVIDIA GeForce ", "").Replace("AMD Radeon ", "Radeon ").Replace("Intel(R) ", "").Replace("(TM)", "").Trim();
    }
    static void Spark(Canvas c, float x, float y, float w, float h, float s, float[] hist, int at, uint col, float scaleMax = 1f)
    {
        int n = hist.Length;
        float bw = w / n, gap = MathF.Min(1.5f * s, bw * .22f);
        for (int i = 0; i < n; i++)
        {
            float v = hist[(at + i) % n] / MathF.Max(.001f, scaleMax);
            float k = MathF.Max(.04f, Math.Clamp(v, 0f, 1f)) * h;
            float a = .32f + .68f * i / n;
            c.Grad(x + i * bw, y + h - k, MathF.Max(1.2f, bw - gap), k, MathF.Min(1.8f * s, bw * .4f), Col.A(col, a), Col.A(col, a * .32f), 90);
        }
    }
    static void CoresGrid(Canvas c, float x, float y, float w, float h, float s, float[] cores, uint baseCol)
    {
        if (cores == null || cores.Length == 0) return;
        int n = Math.Min(cores.Length, 32);
        int cols = n <= 8 ? n : n <= 16 ? 8 : n <= 24 ? 12 : 16;
        int rows = (n + cols - 1) / cols;
        float gap = 2.5f * s, cw = (w - gap * (cols - 1)) / cols, rh = (h - gap * (rows - 1)) / rows;
        for (int i = 0; i < n; i++)
        {
            int cx = i % cols, cy = i / cols;
            float rx = x + cx * (cw + gap), ry = y + cy * (rh + gap);
            float v = Math.Clamp(cores[i], 0f, 1f);
            uint cc = Hot(v, baseCol);
            c.Rect(rx, ry, cw, rh, 2 * s, Theme.BgSurfacePressed);
            if (v > 0.01f)
            {
                float fillH = MathF.Max(2 * s, rh * v);
                c.Rect(rx, ry + rh - fillH, cw, fillH, 2 * s, cc);
            }
        }
    }
    static void MiniBar(Canvas c, float x, float y, float w, float h, float s, float v, uint col)
    {
        v = Math.Clamp(v, 0f, 1f);
        c.Rect(x, y, w, h, h / 2, Theme.BgSurfacePressed);
        if (v > 0.005f) c.Grad(x, y, MathF.Max(h, w * v), h, h / 2, col, Col.Mix(col, Theme.InkPrimary, .3f), 0);
    }

    public override (float w, float h) PeekSize(in Draw d) => (520, 480);

    public override void Peek(in Draw d)
    {
        Canvas c = d.C; Data m = d.Data; Config cf = d.App.C; App app = d.App; float wW = d.W, wH = d.H, s = d.S, p = 20 * s; bool en = cf.En;
        TaskSys ts = d.App.Desk.Shell.Tasks;
        uint a2 = Col.Mix(d.A, Theme.InkPrimary, .25f), b2 = Col.Mix(d.B, Theme.InkPrimary, .25f), okCol = Theme.StatusOk;

        // Header: title + Detail mode chips + Task Manager button
        c.Text(d.T("Моніторинг ПК", "PC Monitor"), p, p + 18 * s, 18 * s, Theme.InkPrimary, 2);

        float tx = p + 148 * s;
        string[] modes = { d.T("Простий", "Simple"), d.T("Детальний", "Detailed"), d.T("Експерт", "Expert") };
        for (int i = 0; i < 3; i++)
        {
            int idx = i; bool on = cf.PcDetail == i;
            float cw = c.Measure(modes[i], 11.5f * s, 2) + 18 * s;
            float hv = d.Ui.Button(c, "pkm" + i, tx, p + 2 * s, cw, 24 * s, () => { cf.PcDetail = idx; app.Save(); });
            c.Rect(tx, p + 2 * s, cw, 24 * s, 12 * s, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, hv));
            if (on) c.Line(tx, p + 2 * s, cw, 24 * s, 12 * s, 1f, Theme.AccentCyan);
            c.Text(modes[i], tx + cw / 2, p + 18 * s, 11.5f * s, on ? Theme.AccentCyan : Theme.InkSecondary, on ? 2 : 1, 1);
            tx += cw + 6 * s;
        }
        if (ts != null)
        {
            string tmLbl = d.T("Диспетчер", "Task Mgr");
            float tw = c.Measure(tmLbl, 11.5f * s, 2) + 18 * s;
            float hv = d.Ui.Button(c, "pktm", d.W - p - tw, p + 2 * s, tw, 24 * s, () => ts.Tool("taskmgr.exe", ""));
            c.Rect(d.W - p - tw, p + 2 * s, tw, 24 * s, 12 * s, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, hv));
            c.Text(tmLbl, d.W - p - tw / 2, p + 18 * s, 11.5f * s, Theme.InkPrimary, 2, 1);
        }

        // Hardware subtitle: CPU model · GPU model · Uptime · Procs
        string subL = ShortCpu(m.CpuName) + (m.GpuName != "" ? " · " + ShortGpu(m.GpuName) : "");
        string up = Up(m.UptimeSec, en);
        string subR = (up != "" ? (en ? "Up " : "Аптайм ") + up : "") + (m.ProcCount > 0 ? $" · {m.ProcCount} proc" : "");
        float rw0 = subR != "" ? c.Measure(subR, 11.5f * s, 1) + 10 * s : 0;
        c.Text(subL, p, p + 40 * s, 11.5f * s, Theme.InkMuted, 1, 0, MathF.Max(80 * s, d.W - p * 2 - rw0));
        if (subR != "") c.TextT(subR, d.W - p, p + 40 * s, 11.5f * s, Theme.InkMuted, 1, 2);

        // 2 Top telemetry cards: CPU & GPU
        float y = p + 54 * s, cardW = (d.W - p * 2 - 12 * s) / 2, topH = 148 * s;
        // CPU card
        c.Rect(p, y, cardW, topH, 14 * s, Theme.BgElevated);
        c.Text("CPU", p + 12 * s, y + 22 * s, 13 * s, a2, 2);
        string cpuEx = (m.CpuMhz > 0 ? $"{(m.CpuMhz / 1000f).ToString("0.00", CultureInfo.InvariantCulture)} GHz" : "") + (m.CpuT > 0 ? $" · {m.CpuT}°" : "");
        if (cpuEx != "") c.TextT(cpuEx, p + cardW - 56 * s, y + 22 * s, 11.5f * s, Theme.InkMuted, 1, 2);
        c.TextT(Pct(m.Cpu), p + cardW - 12 * s, y + 23 * s, 16 * s, Hot(m.Cpu, Theme.InkPrimary), 3, 2);
        Spark(c, p + 12 * s, y + 32 * s, cardW - 24 * s, cf.PcDetail >= 1 && m.CoreLoad.Length > 0 ? 46 * s : 102 * s, s, m.CpuH, m.HistAt, Hot(m.Cpu, a2));
        if (cf.PcDetail >= 1 && m.CoreLoad.Length > 0)
        {
            c.Text(string.Format(en ? "{0} logical cores" : "{0} потоків CPU", m.CoreCount), p + 12 * s, y + 92 * s, 10.5f * s, Theme.InkMuted, 1);
            CoresGrid(c, p + 12 * s, y + 98 * s, cardW - 24 * s, 40 * s, s, m.CoreLoad, a2);
        }

        // GPU card
        float gx = p + cardW + 12 * s;
        c.Rect(gx, y, cardW, topH, 14 * s, Theme.BgElevated);
        c.Text("GPU", gx + 12 * s, y + 22 * s, 13 * s, b2, 2);
        string gpuEx = (m.VramAll > 0 ? $"{m.VramGb.ToString("0.0", CultureInfo.InvariantCulture)}/{m.VramAll.ToString("0", CultureInfo.InvariantCulture)}" + (en ? " GB" : " ГБ") : "") + (m.GpuT > 0 ? $" · {m.GpuT}°" : "");
        if (gpuEx != "") c.TextT(gpuEx, gx + cardW - 56 * s, y + 22 * s, 11.5f * s, Theme.InkMuted, 1, 2);
        c.TextT(Pct(m.Gpu), gx + cardW - 12 * s, y + 23 * s, 16 * s, Hot(m.Gpu, Theme.InkPrimary), 3, 2);
        bool showEng = cf.PcDetail >= 1 && (m.Gpu3d >= 0 || m.VramAll > 0);
        Spark(c, gx + 12 * s, y + 32 * s, cardW - 24 * s, showEng ? 46 * s : 102 * s, s, m.GpuH, m.HistAt, Hot(m.Gpu, b2));
        if (showEng)
        {
            float ey = y + 92 * s;
            void EngRow(string lbl, float val, string txt, uint col)
            {
                c.Text(lbl, gx + 12 * s, ey + 9 * s, 10.5f * s, Theme.InkSecondary, 1);
                MiniBar(c, gx + 54 * s, ey + 2 * s, cardW - 118 * s, 5 * s, s, val, col);
                c.TextT(txt, gx + cardW - 12 * s, ey + 9 * s, 10.5f * s, Theme.InkPrimary, 2, 2);
                ey += 16 * s;
            }
            if (m.VramAll > 0) EngRow("VRAM", (float)(m.VramGb / m.VramAll), Gb(m.VramGb, en), Theme.AccentViolet);
            EngRow("3D", Math.Max(0, m.Gpu3d), Pct(m.Gpu3d), b2);
            if (cf.PcDetail >= 2 && m.GpuVideo >= 0) EngRow("Video", m.GpuVideo, Pct(m.GpuVideo), Theme.AccentCyan);
            else if (m.SharedGpuGb > 0.05) EngRow(en ? "Shared" : "Спільн.", (float)Math.Min(1, m.SharedGpuGb / Math.Max(1, m.RamAll * .5)), Gb(m.SharedGpuGb, en), Theme.InkSecondary);
        }

        // 3 Middle cards: RAM · Disk IO · Network
        y += topH + 10 * s;
        float midW = (d.W - p * 2 - 20 * s) / 3, midH = 66 * s;
        // RAM
        c.Rect(p, y, midW, midH, 12 * s, Theme.BgElevated);
        c.Text(en ? "RAM" : "ОЗП", p + 10 * s, y + 18 * s, 12 * s, Theme.InkSecondary, 2);
        c.TextT(Pct(m.Ram), p + midW - 10 * s, y + 18 * s, 13 * s, Hot(m.Ram, okCol), 2, 2);
        c.TextT($"{m.RamGb.ToString("0.0", CultureInfo.InvariantCulture)} / {m.RamAll.ToString("0", CultureInfo.InvariantCulture)}" + (en ? " GB" : " ГБ"), p + 10 * s, y + 36 * s, 11.5f * s, Theme.InkPrimary, 1);
        MiniBar(c, p + 10 * s, y + 48 * s, midW - 20 * s, 6 * s, s, m.Ram, Hot(m.Ram, okCol));

        // Disk
        float dx = p + midW + 10 * s;
        c.Rect(dx, y, midW, midH, 12 * s, Theme.BgElevated);
        float dVal = m.DiskBusy >= 0 ? m.DiskBusy : m.Disk;
        c.Text(d.T("Диск", "Disk"), dx + 10 * s, y + 18 * s, 12 * s, Theme.InkSecondary, 2);
        c.TextT(Pct(dVal), dx + midW - 10 * s, y + 18 * s, 13 * s, Hot(dVal, Theme.StatusWarn), 2, 2);
        string ioTxt = cf.PcShowDiskIo ? $"R {m.DiskReadMBs.ToString("0.0", CultureInfo.InvariantCulture)} · W {m.DiskWriteMBs.ToString("0.0", CultureInfo.InvariantCulture)}" : $"{m.DiskGb:0}/{m.DiskAll:0}";
        c.TextT(ioTxt, dx + 10 * s, y + 36 * s, 11 * s, Theme.InkPrimary, 1, 0);
        MiniBar(c, dx + 10 * s, y + 48 * s, midW - 20 * s, 6 * s, s, dVal, Hot(dVal, Theme.StatusWarn));

        // Network
        float nx = p + (midW + 10 * s) * 2;
        c.Rect(nx, y, midW, midH, 12 * s, Theme.BgElevated);
        c.Text(d.T("Мережа", "Network"), nx + 10 * s, y + 18 * s, 12 * s, Theme.InkSecondary, 2);
        c.TextT("↓ " + Speed(m.NetDownMBs, en), nx + 10 * s, y + 36 * s, 11.5f * s, Theme.AccentCyan, 2);
        c.TextT("↑ " + Speed(m.NetUpMBs, en), nx + 10 * s, y + 53 * s, 11.5f * s, Theme.AccentViolet, 1);

        // Bottom: Drives (left) + Top Processes (right)
        y += midH + 10 * s;
        float botH = d.H - p - y, leftW = (d.W - p * 2 - 12 * s) * .42f, rightW = d.W - p * 2 - 12 * s - leftW, rightX = p + leftW + 12 * s;

        c.Rect(p, y, leftW, botH, 14 * s, Theme.BgElevated);
        c.Text(d.T("Диски", "Drives"), p + 12 * s, y + 22 * s, 13 * s, Theme.InkSecondary, 2);
        var drs = m.Drives;
        float dy = y + 34 * s;
        for (int i = 0; i < drs.Count && i < 4; i++)
        {
            DriveStat ds = drs[i];
            float frac = ds.TotalGb > 0 ? ds.UsedGb / ds.TotalGb : 0;
            c.Text(ds.Root, p + 12 * s, dy + 11 * s, 12 * s, Theme.InkPrimary, 2);
            c.TextT($"{ds.UsedGb:0}/{ds.TotalGb:0}" + (en ? " GB" : " ГБ"), p + leftW - 12 * s, dy + 11 * s, 11 * s, Theme.InkMuted, 1, 2);
            MiniBar(c, p + 12 * s, dy + 17 * s, leftW - 24 * s, 5 * s, s, frac, Hot(frac, Theme.StatusWarn));
            dy += 30 * s;
        }
        if (drs.Count == 0)
        {
            c.Text("OS", p + 12 * s, dy + 11 * s, 12 * s, Theme.InkPrimary, 2);
            c.TextT($"{m.DiskGb:0}/{m.DiskAll:0}" + (en ? " GB" : " ГБ"), p + leftW - 12 * s, dy + 11 * s, 11 * s, Theme.InkMuted, 1, 2);
            MiniBar(c, p + 12 * s, dy + 17 * s, leftW - 24 * s, 5 * s, s, m.Disk, Hot(m.Disk, Theme.StatusWarn));
        }

        c.Rect(rightX, y, rightW, botH, 14 * s, Theme.BgElevated);
        c.Text(d.T("Топ-5 процесів", "Top 5 processes"), rightX + 12 * s, y + 22 * s, 13 * s, Theme.InkSecondary, 2);
        float cPillW = 42 * s;
        float hC = d.Ui.Button(c, "pkpcpu", rightX + rightW - cPillW * 2 - 14 * s, y + 6 * s, cPillW, 20 * s, () => procByRam = false);
        c.Rect(rightX + rightW - cPillW * 2 - 14 * s, y + 6 * s, cPillW, 20 * s, 10 * s, !procByRam ? Theme.AccentCyanSoft : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, hC));
        c.Text("CPU", rightX + rightW - cPillW * 1.5f - 14 * s, y + 19.5f * s, 10.5f * s, !procByRam ? Theme.AccentCyan : Theme.InkMuted, 2, 1);

        float hR = d.Ui.Button(c, "pkpram", rightX + rightW - cPillW - 10 * s, y + 6 * s, cPillW, 20 * s, () => procByRam = true);
        c.Rect(rightX + rightW - cPillW - 10 * s, y + 6 * s, cPillW, 20 * s, 10 * s, procByRam ? Theme.AccentCyanSoft : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, hR));
        c.Text("RAM", rightX + rightW - cPillW * .5f - 10 * s, y + 19.5f * s, 10.5f * s, procByRam ? Theme.AccentCyan : Theme.InkMuted, 2, 1);

        var procs = procByRam ? m.TopRam : m.TopCpu;
        float py = y + 34 * s;
        for (int i = 0; i < procs.Count && i < 5; i++)
        {
            ProcStat ps = procs[i];
            float valNorm = procByRam ? Math.Clamp(ps.RamMb / 4096f, 0.04f, 1f) : Math.Clamp(ps.CpuPct / 100f, 0.02f, 1f);
            string metric = procByRam
                ? (ps.RamMb >= 1024 ? $"{(ps.RamMb / 1024f).ToString("0.0", CultureInfo.InvariantCulture)}G" : $"{ps.RamMb.ToString("0", CultureInfo.InvariantCulture)}M")
                : $"{ps.CpuPct.ToString("0.0", CultureInfo.InvariantCulture)}%";
            c.Text(ps.Name, rightX + 12 * s, py + 12 * s, 11.5f * s, Theme.InkPrimary, 1, 0, rightW - 76 * s);
            c.TextT(metric, rightX + rightW - 12 * s, py + 12 * s, 11.5f * s, procByRam ? okCol : a2, 2, 2);
            MiniBar(c, rightX + 12 * s, py + 17 * s, rightW - 24 * s, 3.5f * s, s, valNorm, procByRam ? okCol : a2);
            py += 25 * s;
        }
        if (procs.Count == 0)
            c.Text(cf.PcShowProcs ? d.T("Оновлення списку…", "Sampling processes…") : d.T("Вимкнено в налаштуваннях", "Disabled in settings"), rightX + 12 * s, y + 54 * s, 11.5f * s, Theme.InkMuted, 1);
    }

    public override void Draw(in Draw d)
    {
        Canvas c = d.C; Data m = d.Data; Config cf = d.App.C; float p = Pad(d), s = d.S; bool en = cf.En;
        if (m.Cpu < 0 && m.RamAll <= 0) { d.Empty("pcload", Ico.Chart, d.T("Читаю датчики ПК…", "Reading PC sensors…"), "", null); return; }
        uint a2 = Col.Mix(d.A, Theme.InkPrimary, .35f), b2 = Col.Mix(d.B, Theme.InkPrimary, .35f), gCol = Theme.StatusOk;

        var all = new (string n, float v, uint a, string extra)[]
        {
            ("CPU", m.Cpu, d.A, m.CpuT > 0 ? m.CpuT + "°" : ""),
            (d.Bw == 1 ? "GPU" : d.T("Відео", "GPU"), m.Gpu, d.B, m.GpuT > 0 ? m.GpuT + "°" : ""),
            (d.Bw == 1 ? (en ? "RAM" : "ОЗП") : d.T("Пам’ять", "RAM"), m.Ram, gCol, ""),
            (d.T("Диск", "Disk"), m.DiskBusy >= 0 ? m.DiskBusy : m.Disk, Theme.StatusWarn, "")
        };

        // 1x1 or wide 1-row bar layout (2x1, 3x1, 4x1)
        if (d.Bw == 1 || d.Bh == 1)
        {
            int n = d.Bw == 1 ? 3 : 4; float top = p * .78f, rh = (d.H - top * 2) / n;
            for (int i = 0; i < n; i++)
            {
                float y0 = top + i * rh, v = Math.Clamp(all[i].v, 0, 1), bh = 6.5f * s; uint cc = Hot(v, all[i].a);
                if (d.Bw == 1)
                {
                    c.Text(all[i].n, p, y0 + rh * .40f, 12.5f * s, Theme.InkSecondary, 2, 0, d.W - p * 2 - 54 * s);
                    if (all[i].extra != "") c.TextT(all[i].extra, d.W - p - 36 * s, y0 + rh * .40f, 10.5f * s, Theme.InkMuted, 1, 2);
                    c.TextT(Pct(all[i].v), d.W - p, y0 + rh * .40f, 14.5f * s, Theme.InkPrimary, 2, 2);
                    MiniBar(c, p, y0 + rh * .64f, d.W - p * 2, bh, s, v, cc);
                }
                else
                {
                    float lw = 68 * s, vw = d.Bw >= 3 ? 112 * s : 62 * s, bx = p + lw, bw = d.W - p * 2 - lw - vw, cy = y0 + rh / 2;
                    c.Text(all[i].n, p, cy + 4.5f * s, 13 * s, Theme.InkSecondary, 2, 0, lw - 6 * s);
                    if (all[i].extra != "") c.TextT(all[i].extra, d.W - p - 40 * s, cy + 4.5f * s, 11.5f * s, Theme.InkMuted, 1, 2);
                    c.TextT(Pct(all[i].v), d.W - p, cy + 5 * s, 14.5f * s, Theme.InkPrimary, 2, 2);
                    MiniBar(c, bx, cy - bh / 2, bw, bh, s, v, cc);
                }
            }
            return;
        }

        // 2x2: Dual CPU & GPU sparklines + RAM + Disk + Network speed footer
        if (d.Bw == 2)
        {
            float wW = d.W, wH = d.H;
            void Chart2(float y, string n, float v, float[] hist, uint col, string extra)
            {
                float w = wW - p * 2, ch = 46 * s;
                c.Text(n, p, y + 13 * s, 13.5f * s, Theme.InkSecondary, 2);
                if (extra != "") c.TextT(extra, wW - p - 46 * s, y + 13 * s, 11.5f * s, Theme.InkMuted, 1, 2);
                c.TextT(Pct(v), wW - p, y + 13 * s, 14.5f * s, Theme.InkPrimary, 2, 2);
                Spark(c, p, y + 20 * s, w, ch, s, hist, m.HistAt, Hot(v, col));
            }
            string cpuEx = (m.CpuMhz > 0 ? $"{(m.CpuMhz / 1000f).ToString("0.0", CultureInfo.InvariantCulture)}GHz" : "") + (m.CpuT > 0 ? $" {m.CpuT}°" : "");
            string gpuEx = (cf.PcShowVram && m.VramAll > 0 ? $"{m.VramGb.ToString("0.0", CultureInfo.InvariantCulture)}/{m.VramAll.ToString("0", CultureInfo.InvariantCulture)}G" : "") + (m.GpuT > 0 ? $" {m.GpuT}°" : "");
            Chart2(p, "CPU", m.Cpu, m.CpuH, a2, cpuEx.Trim());
            Chart2(p + 76 * s, "GPU", m.Gpu, m.GpuH, b2, gpuEx.Trim());
            void BarRow(float y, string n, float v, string t, uint col)
            {
                float w = wW - p * 2;
                c.Text(n, p, y, 12.5f * s, Theme.InkSecondary, 2);
                c.TextT(t, wW - p, y, 12 * s, Theme.InkPrimary, 1, 2);
                MiniBar(c, p, y + 6 * s, w, 6.5f * s, s, v, Hot(v, col));
            }
            BarRow(p + 166 * s, en ? "RAM" : "ОЗП", m.Ram, $"{m.RamGb.ToString("0.0", CultureInfo.InvariantCulture)} / {m.RamAll.ToString("0", CultureInfo.InvariantCulture)} " + (en ? "GB" : "ГБ"), gCol);
            string dTxt = cf.PcShowDiskIo && m.DiskBusy >= 0 ? $"{Pct(m.DiskBusy)} · R{m.DiskReadMBs:0} W{m.DiskWriteMBs:0}" : $"{m.DiskGb:0}/{m.DiskAll:0}";
            BarRow(p + 202 * s, d.T("Диск", "Disk"), m.DiskBusy >= 0 ? m.DiskBusy : m.Disk, dTxt, Theme.StatusWarn);
            if (cf.PcShowNet)
            {
                float fy = wH - p + 2 * s;
                c.TextT("↓ " + Speed(m.NetDownMBs, en), p, fy, 11.5f * s, Theme.AccentCyan, 2);
                c.TextT("↑ " + Speed(m.NetUpMBs, en), wW - p, fy, 11.5f * s, Theme.AccentViolet, 1, 2);
            }
            return;
        }

        // 3x2 and 4x2 Workstation layouts
        bool wide4 = d.Bw >= 4;
        float mainW = wide4 ? (d.W - p * 2 - 14 * s) * .58f : d.W - p * 2;
        string hwTitle = ShortCpu(m.CpuName) + (m.CpuMhz > 0 ? $" · {(m.CpuMhz / 1000f).ToString("0.00", CultureInfo.InvariantCulture)} GHz" : "");
        c.Text(hwTitle, p, p + 12 * s, 12.5f * s, Theme.InkPrimary, 2, 0, mainW - (wide4 ? 0 : 72 * s));
        if (!wide4 && m.UptimeSec > 0) c.TextT(Up(m.UptimeSec, en), p + mainW, p + 12 * s, 11.5f * s, Theme.InkMuted, 1, 2);

        float colW = (mainW - 10 * s) / 2, cy0 = p + 22 * s, ch0 = 48 * s;
        // Left mini chart: CPU
        c.Text("CPU", p, cy0 + 11 * s, 12 * s, a2, 2);
        if (m.CpuT > 0) c.TextT(m.CpuT + "°", p + colW - 40 * s, cy0 + 11 * s, 11 * s, Theme.InkMuted, 1, 2);
        c.TextT(Pct(m.Cpu), p + colW, cy0 + 12 * s, 14 * s, Hot(m.Cpu, Theme.InkPrimary), 2, 2);
        Spark(c, p, cy0 + 18 * s, colW, ch0, s, m.CpuH, m.HistAt, Hot(m.Cpu, a2));

        // Right mini chart: GPU
        float gx0 = p + colW + 10 * s;
        c.Text("GPU", gx0, cy0 + 11 * s, 12 * s, b2, 2);
        string gSub = (cf.PcShowVram && m.VramAll > 0 ? $"{m.VramGb.ToString("0.0", CultureInfo.InvariantCulture)}/{m.VramAll.ToString("0", CultureInfo.InvariantCulture)}G" : "") + (m.GpuT > 0 ? $" {m.GpuT}°" : "");
        if (gSub.Trim() != "") c.TextT(gSub.Trim(), gx0 + colW - 40 * s, cy0 + 11 * s, 10.5f * s, Theme.InkMuted, 1, 2);
        c.TextT(Pct(m.Gpu), gx0 + colW, cy0 + 12 * s, 14 * s, Hot(m.Gpu, Theme.InkPrimary), 2, 2);
        Spark(c, gx0, cy0 + 18 * s, colW, ch0, s, m.GpuH, m.HistAt, Hot(m.Gpu, b2));

        float midY = cy0 + 74 * s;
        if (cf.PcShowCores && m.CoreLoad.Length > 0 && cf.PcDetail >= 1)
        {
            float cGridH = d.H - p - midY > 110 * s ? 26 * s : 18 * s;
            CoresGrid(c, p, midY, mainW, cGridH, s, m.CoreLoad, a2);
            midY += cGridH + 10 * s;
        }

        // Bottom telemetry bars in left/main column
        float halfW = (mainW - 10 * s) / 2;
        c.Text(en ? "RAM" : "ОЗП", p, midY + 11 * s, 12 * s, Theme.InkSecondary, 2);
        c.TextT($"{m.RamGb.ToString("0.0", CultureInfo.InvariantCulture)}/{m.RamAll.ToString("0", CultureInfo.InvariantCulture)} " + (en ? "GB" : "ГБ"), p + halfW, midY + 11 * s, 11.5f * s, Theme.InkPrimary, 1, 2);
        MiniBar(c, p, midY + 17 * s, halfW, 5.5f * s, s, m.Ram, Hot(m.Ram, gCol));

        float dx0 = p + halfW + 10 * s;
        c.Text(d.T("Диск", "Disk"), dx0, midY + 11 * s, 12 * s, Theme.InkSecondary, 2);
        string dEx = cf.PcShowDiskIo ? $"R{m.DiskReadMBs:0} W{m.DiskWriteMBs:0}" : Pct(m.Disk);
        c.TextT(dEx, dx0 + halfW, midY + 11 * s, 11 * s, Theme.InkPrimary, 1, 2);
        MiniBar(c, dx0, midY + 17 * s, halfW, 5.5f * s, s, m.DiskBusy >= 0 ? m.DiskBusy : m.Disk, Hot(m.DiskBusy >= 0 ? m.DiskBusy : m.Disk, Theme.StatusWarn));

        if (cf.PcShowNet)
        {
            float ny = d.H - p + 1 * s;
            c.TextT("↓ " + Speed(m.NetDownMBs, en), p, ny, 11.5f * s, Theme.AccentCyan, 2);
            c.TextT("↑ " + Speed(m.NetUpMBs, en), p + mainW, ny, 11.5f * s, Theme.AccentViolet, 1, 2);
        }

        // 4x2 Right Column: GPU Name + Top 4 Processes + Top 2 Drives
        if (wide4)
        {
            float rx = p + mainW + 14 * s, rw = d.W - p - rx;
            c.Rect(rx, p - 2 * s, rw, d.H - p * 2 + 4 * s, 12 * s, Col.A(Theme.BgBase, .32f));
            float rpx = rx + 10 * s, rpw = rw - 20 * s, ry = p + 12 * s;
            if (m.GpuName != "")
            {
                c.Text(ShortGpu(m.GpuName), rpx, ry, 11.5f * s, b2, 2, 0, rpw - 42 * s);
                if (m.UptimeSec > 0) c.TextT(Up(m.UptimeSec, en), rpx + rpw, ry, 10.5f * s, Theme.InkMuted, 1, 2);
                ry += 16 * s;
            }
            if (cf.PcShowProcs)
            {
                c.Text(d.T("Топ процеси (CPU)", "Top processes (CPU)"), rpx, ry, 11.5f * s, Theme.InkSecondary, 2);
                ry += 14 * s;
                var procs = m.TopCpu;
                for (int i = 0; i < procs.Count && i < 4 && ry < d.H - p - 46 * s; i++)
                {
                    ProcStat ps = procs[i];
                    c.Text(ps.Name, rpx, ry + 10 * s, 11 * s, Theme.InkPrimary, 1, 0, rpw - 48 * s);
                    c.TextT($"{ps.CpuPct.ToString("0.0", CultureInfo.InvariantCulture)}%", rpx + rpw, ry + 10 * s, 11 * s, a2, 2, 2);
                    MiniBar(c, rpx, ry + 15 * s, rpw, 3 * s, s, Math.Clamp(ps.CpuPct / 100f, .02f, 1f), a2);
                    ry += 22 * s;
                }
            }
            var drs = m.Drives;
            float dy = MathF.Max(ry + 4 * s, d.H - p - Math.Min(2, drs.Count) * 24 * s);
            for (int i = 0; i < drs.Count && i < 2; i++)
            {
                DriveStat ds = drs[i];
                float frac = ds.TotalGb > 0 ? ds.UsedGb / ds.TotalGb : 0;
                c.Text(ds.Root, rpx, dy + 10 * s, 11 * s, Theme.InkPrimary, 2);
                c.TextT($"{ds.UsedGb:0}/{ds.TotalGb:0}" + (en ? "G" : "Г"), rpx + rpw, dy + 10 * s, 10.5f * s, Theme.InkMuted, 1, 2);
                MiniBar(c, rpx, dy + 14 * s, rpw, 4 * s, s, frac, Hot(frac, Theme.StatusWarn));
                dy += 24 * s;
            }
        }
    }
}
