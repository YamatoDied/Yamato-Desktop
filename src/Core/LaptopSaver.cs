using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Yamato;

enum PowerStep { Silent, Gpu, AC, DC, Games, Refresh }
enum StepStatus { Done, Available, Already, Restored, Changed, Unavailable, Display, Renderer, Unsafe, Hotkeys, GHelper, Rtss, Failed, Blocked, Unknown, Pending }
interface IPowerDevice
{
    StepStatus Read(PowerStep step, out string value);
    StepStatus Write(PowerStep step, string value);
    StepStatus Check(PowerStep step) => Read(step, out _);
}

// Local limits are a temporary overlay. Profile switches, edits and Undo still operate on the underlying settings.
// OS and hardware actions only run from the explicit button. A journal allows a deliberate restore after a restart.
sealed class LaptopSaver
{
    internal const string Efficiency = "961cc777-2547-4f9d-8174-7d86181b8a7a";
    const string Performance = "ded574b5-45a0-4f42-8737-46345c09c238";
    internal static bool Valid(PowerStep step, string value) => step switch
    {
        PowerStep.Silent => value is "0" or "1" or "2" or "3" or "4",
        PowerStep.Gpu => value is "0" or "1",
        PowerStep.AC or PowerStep.DC => value is Efficiency or Performance || value == Guid.Empty.ToString(),
        PowerStep.Games => int.TryParse(value, out int n) && n is >= 0 and <= 1000,
        PowerStep.Refresh => int.TryParse(value, out int hz) && hz is >= 2 and <= 1000 && hz.ToString() == value,
        _ => false
    };
    public int Limit { get; private set; }
    public bool Lite { get; private set; }
    public bool Active { get; private set; }
    public bool Busy => worker != null;
    public bool Recovery { get; private set; }
    public bool Warning { get; private set; }
    public bool InvalidJournal { get; private set; }
    public static bool Selected(Config c) => c.SaverFps > 0 || c.SaverLite ||
        OperatingSystem.IsWindows() && (c.Saver60Hz || c.SaverSilent || c.SaverGpu || c.SaverWindows || c.GameLimit > 0);
    public bool CanConfigure => !Active && !Busy && !Recovery;
    public readonly Dictionary<PowerStep, StepStatus> Results = new();
    readonly Dictionary<PowerStep, (string old, string applied)> saved = new();
    IPowerDevice device;
    string journal;
    Task<Dictionary<PowerStep, StepStatus>> worker;
    bool restoring;
    public bool Probing { get; private set; }

    internal void Connect(IPowerDevice backend, string directory)
    {
        device = backend;
        journal = Path.Combine(directory, "power-restore.json");
        if (!File.Exists(journal)) return;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(journal)) as JsonObject ?? throw new InvalidDataException();
            foreach (var pair in root)
            {
                if (!Enum.TryParse<PowerStep>(pair.Key, out var step) || pair.Key != step.ToString()
                    || pair.Value is not JsonArray entry || entry.Count != 2) throw new InvalidDataException();
                string old = (string)entry[0], applied = (string)entry[1];
                if (!Valid(step, old) || !Valid(step, applied) || !IsTarget(step, applied)
                    || step == PowerStep.Refresh && int.Parse(old) <= 60) throw new InvalidDataException();
                saved.Add(step, (old, applied));
            }
            Recovery = saved.Count != 0;
            foreach (var step in saved.Keys) Results[step] = StepStatus.Pending;
        }
        catch (Exception e)
        {
            saved.Clear(); InvalidJournal = Warning = true;
            Log.Once("power restore", e);
        }
    }

    static bool IsTarget(PowerStep step, string v) => step switch
    {
        PowerStep.Silent => v == "2", PowerStep.Gpu => v == "0",
        PowerStep.AC or PowerStep.DC => v == Efficiency,
        PowerStep.Refresh => v == "60",
        PowerStep.Games => v is "30" or "45" or "60", _ => false
    };

    void Journal()
    {
        // Short-lived Windows file sharing conflicts must not break restore between two actions.
        for (int attempt = 0; ; attempt++)
        {
            try { CommitJournal(); return; }
            catch (Exception e) when (attempt < 4 && e is IOException or UnauthorizedAccessException)
            { System.Threading.Thread.Sleep(25 << attempt); }
        }
    }

    void CommitJournal()
    {
        if (saved.Count == 0) { File.Delete(journal); return; }
        var root = new JsonObject();
        foreach (var (step, data) in saved)
            root[step.ToString()] = new JsonArray(JsonValue.Create(data.old), JsonValue.Create(data.applied));
        string tmp = journal + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(System.Text.Encoding.UTF8.GetBytes(root.ToJsonString()));
                stream.Flush(true);
            }
            File.Move(tmp, journal, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    public void CheckSupport()
    {
        if (device == null || !CanConfigure || InvalidJournal) return;
        Results.Clear(); Warning = false; Probing = true; restoring = false;
        worker = Task.Run(() =>
        {
            var result = new Dictionary<PowerStep, StepStatus>();
            foreach (var step in Enum.GetValues<PowerStep>())
            {
                var status = device.Check(step);
                result[step] = status == StepStatus.Done ? StepStatus.Available : status;
            }
            return result;
        });
    }

    public void Toggle(Config c, bool allowDevice)
    {
        if (Busy) return;
        restoring = Active || Recovery;
        Results.Clear(); Warning = InvalidJournal;
        var requests = new Dictionary<PowerStep, string>();
        if (restoring)
        {
            foreach (var (step, snapshot) in saved) requests[step] = snapshot.old;
            Limit = 0; Lite = Active = false;
        }
        else
        {
            Limit = Config.ValidLimit(c.SaverFps); Lite = c.SaverLite;
            if (c.SaverSilent) requests.Add(PowerStep.Silent, "2");
            if (c.SaverGpu) requests.Add(PowerStep.Gpu, "0");
            if (c.SaverWindows) { requests.Add(PowerStep.AC, Efficiency); requests.Add(PowerStep.DC, Efficiency); }
            int fps = Config.ValidLimit(c.GameLimit);
            if (fps > 0) requests.Add(PowerStep.Games, fps.ToString());
            if (c.Saver60Hz && (device != null || OperatingSystem.IsWindows())) requests.Add(PowerStep.Refresh, "60");
            Active = Lite || Limit != 0;
        }
        if (requests.Count == 0) return;
        if (device == null || InvalidJournal || !allowDevice && !restoring)
        {
            Warning = true;
            foreach (var step in requests.Keys) Results[step] = StepStatus.Blocked;
            return;
        }
        worker = Task.Run(() => Execute(requests));
    }

    Dictionary<PowerStep, StepStatus> Execute(Dictionary<PowerStep, string> requests)
    {
        var results = new Dictionary<PowerStep, StepStatus>();
        var initial = new Dictionary<PowerStep, string>();
        // Take every reading before G-Helper can change Windows power mode as a side effect.
        foreach (var step in requests.Keys)
        {
            try
            {
                var result = device.Read(step, out string current);
                if (result != StepStatus.Done) results[step] = result;
                else if (!Valid(step, current)) results[step] = StepStatus.Unavailable;
                else initial[step] = current;
            }
            catch (Exception e) { Log.Once("power read", e); results[step] = StepStatus.Failed; }
        }
        foreach (var (step, target) in requests)
        {
            if (!initial.TryGetValue(step, out string current)) continue;
            try
            {
                if (restoring && current != saved[step].applied)
                {
                    // A manual change takes precedence over our old snapshot.
                    results[step] = current == target ? StepStatus.Restored : StepStatus.Changed;
                    saved.Remove(step); Journal(); continue;
                }
                // Silent mode can itself alter the Windows power mode. Confirm the current value
                // again before skipping a requested AC/DC setting.
                if (!restoring && current == target && step is PowerStep.AC or PowerStep.DC &&
                    device.Read(step, out string now) == StepStatus.Done && now != target)
                {
                    var reset = device.Write(step, target);
                    results[step] = reset != StepStatus.Done ? reset :
                        device.Read(step, out string final) == StepStatus.Done && final == target ? StepStatus.Done : StepStatus.Unknown;
                    continue;
                }
                if (!restoring && (current == target || step == PowerStep.Refresh && int.Parse(current) < 60
                    || step == PowerStep.Games && int.Parse(current) > 0 && int.Parse(current) < int.Parse(target)))
                {
                    results[step] = StepStatus.Already; continue;
                }
                if (!restoring)
                {
                    saved[step] = (current, target);
                    try { Journal(); }
                    catch { saved.Remove(step); throw; }
                }
                StepStatus status = device.Write(step, target);
                if (status == StepStatus.Done)
                {
                    status = device.Read(step, out string actual) == StepStatus.Done && actual == target
                        ? (restoring ? StepStatus.Restored : StepStatus.Done) : StepStatus.Unknown;
                }
                results[step] = status;
                // Unconfirmed writes remain recoverable. Definite refusals made no change.
                if (restoring ? status == StepStatus.Restored : status is not (StepStatus.Done or StepStatus.Unknown))
                { saved.Remove(step); Journal(); }
            }
            catch (Exception e) { Log.Once("power apply", e); results[step] = StepStatus.Failed; }
        }
        return results;
    }

    public bool Poll()
    {
        if (worker == null || !worker.IsCompleted) return false;
        try
        {
            foreach (var (step, status) in worker.GetAwaiter().GetResult())
            {
                Results[step] = status;
                if (!Probing && status is not (StepStatus.Done or StepStatus.Restored or StepStatus.Already)) Warning = true;
            }
        }
        catch (Exception e) { Warning = true; Log.Once("power task", e); }
        worker = null; Probing = false;
        Recovery = restoring && saved.Count > 0;
        if (!restoring) Active |= saved.Count > 0;
        return true;
    }

    public void Finish()
    {
        if (worker == null) return;
        // Exiting never synthesises keys or switches a GPU. Any pending changes remain in the journal.
        try { worker.Wait(TimeSpan.FromSeconds(1)); } catch (Exception ex) { Log.Once("power finish", ex); }
        Poll();
    }
}
