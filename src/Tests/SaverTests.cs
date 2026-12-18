using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

static unsafe partial class Test
{
    sealed class SimulatedPower : IPowerDevice
    {
        public int Writes;
        public bool Ignore;
        public readonly Dictionary<PowerStep, string> Values = new() {
            [PowerStep.Silent] = "0", [PowerStep.Gpu] = "1", [PowerStep.Games] = "90",
            [PowerStep.AC] = Guid.Empty.ToString(), [PowerStep.DC] = Guid.Empty.ToString()
        };
        public StepStatus Read(PowerStep step, out string value) { value = Values[step]; return StepStatus.Done; }
        public StepStatus Write(PowerStep step, string value)
        {
            if (step == PowerStep.Gpu) return StepStatus.Display;
            Writes++;
            if (!Ignore) Values[step] = value;
            return StepStatus.Done;
        }
    }

    // No Windows setters, driver functions, third-party processes or key events are used by this suite.
    static void SaverTests(string root, Action<bool, string> check)
    {
        string dir = Directory.CreateDirectory(Path.Combine(root, "saver")).FullName;
        string journal = Path.Combine(dir, "power-restore.json");
        var c = new Config();
        var device = new SimulatedPower();
        var saver = new LaptopSaver();
        saver.Connect(device, dir);
        void Run(bool allowed = true)
        {
            saver.Toggle(c, allowed);
            if (!SpinWait.SpinUntil(() => !saver.Busy || saver.Poll(), 4000)) throw new TimeoutException();
        }
        saver.CheckSupport();
        bool queried = SpinWait.SpinUntil(() => !saver.Busy || saver.Poll(), 4000);
        check(queried && saver.Results.Count == 5 && !saver.Active && !File.Exists(journal) && device.Writes == 0,
            "Compatibility checks have no hardware or file side effects");
        Run();
        check(saver.Active && saver.Lite && saver.Limit == 30 && !File.Exists(journal) && device.Writes == 0,
            "Default power button is local to Yamato");
        Run();
        c.SaverSilent = c.SaverWindows = c.SaverGpu = true; c.GameLimit = 45;
        Run(false);
        check(saver.Warning && device.Writes == 0 && saver.Limit == 30, "Read-only or preview sessions cannot change device state");
        Run();
        Run();
        check(saver.Warning && saver.Results[PowerStep.Gpu] == StepStatus.Display && device.Values[PowerStep.Gpu] == "1"
            && device.Values[PowerStep.Silent] == "2" && device.Values[PowerStep.Games] == "45"
            && device.Values[PowerStep.AC] == LaptopSaver.Efficiency && device.Values[PowerStep.DC] == LaptopSaver.Efficiency,
            "External display blocks GPU Eco independently of Silent, RTSS and Windows");
        check(File.Exists(journal) && !File.ReadAllText(journal).Contains("Gpu"), "Refused GPU action is excluded from the restore journal");
        saver = new LaptopSaver(); saver.Connect(device, dir);
        check(saver.Recovery && !saver.Active && device.Writes == 4, "Restart offers restore without replaying hardware changes");
        device.Values[PowerStep.Games] = "60";
        Run();
        check(device.Values[PowerStep.Silent] == "0" && device.Values[PowerStep.AC] == Guid.Empty.ToString()
            && device.Values[PowerStep.DC] == Guid.Empty.ToString() && device.Values[PowerStep.Games] == "60"
            && !saver.Recovery && !File.Exists(journal), "Restore preserves manual changes and clears the completed journal");
        c.SaverGpu = c.SaverSilent = c.SaverWindows = false; device.Ignore = true;
        Run();
        check(saver.Results[PowerStep.Games] == StepStatus.Unknown && saver.Warning, "An accepted call without readback is never reported as success");
        Run();
        device.Ignore = false; device.Values[PowerStep.Games] = "30";
        Run();
        check(saver.Results[PowerStep.Games] == StepStatus.Already && device.Values[PowerStep.Games] == "30",
            "Saver never raises a stricter existing game cap");
        Run();
        Directory.CreateDirectory(journal);
        int beforeFailure = device.Writes; device.Values[PowerStep.Games] = "90";
        Run();
        check(device.Writes == beforeFailure && saver.Warning && saver.Results[PowerStep.Games] == StepStatus.Failed,
            "Refuse device changes if the original value cannot be journaled");
        Run();
        Directory.Delete(journal);
        File.WriteAllText(journal, "{\"Games\":[\"-1\",\"45\"]}");
        int count = device.Writes;
        saver = new LaptopSaver(); saver.Connect(device, dir);
        Run();
        check(saver.InvalidJournal && saver.Warning && device.Writes == count, "Invalid journal data cannot reach the power backend");
    }
}
