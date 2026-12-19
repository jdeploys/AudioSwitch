using System;
using System.IO;
using System.Linq;
using System.Windows.Input;

static class Regression {
    static void Check(bool ok, string name) {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    [STAThread]
    static int Main() {
        string dir = Path.Combine(Path.GetTempPath(), "AudioSwitch-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        try {
            Check(Shortcut.Format(Shortcut.DefaultMods, Shortcut.DefaultKey) == "Ctrl + Alt + F10", "default shortcut");
            Check(!Shortcut.Valid(ModifierKeys.None, Key.A) && !Shortcut.Valid(ModifierKeys.Shift, Key.D1), "typing protected");
            Check(Shortcut.Valid(ModifierKeys.Control, Key.A) && Shortcut.Valid(ModifierKeys.None, Key.F8), "allowed shortcuts");
            var fake = new FakeAudio();
            var audio = new AudioService(fake);
            fake.FailMedia = true;
            try {
                audio.SelectOutputAsync("b").GetAwaiter().GetResult();
                throw new Exception("media failure ignored");
            } catch (InvalidOperationException) {}
            Check(fake.Defaults.SequenceEqual(new[] { "a", "a", "chat" }), "partial switch rolled back");
            fake.FailMedia = false;
            audio.SelectOutputAsync("b").GetAwaiter().GetResult();
            Check(fake.Defaults.SequenceEqual(new[] { "b", "b", "chat" }), "communications unchanged");
            string path = Path.Combine(dir, "devices.txt");
            string legacy = Path.Combine(dir, "legacy.txt");
            File.WriteAllLines(legacy, new[] { "speaker", "headset" });
            var settings = new OutputSettings(audio, path, legacy);
            Check(settings.Id(0) == "speaker" && settings.Id(1) == "headset", "legacy pair");
            File.WriteAllLines(path, new[] { "first", "second", "A", "B" });
            settings = new OutputSettings(audio, path, legacy);
            Check(settings.Name(0) == "A" && settings.Name(1) == "B", "saved names override legacy");
            try {
                settings.Assign(0, "missing");
                throw new Exception("missing device accepted");
            } catch (InvalidOperationException) {}
            Check(settings.Id(0) == "first" && File.ReadAllLines(path)[0] == "first", "failed assignment unchanged");
            var ids = audio.Outputs().Keys.Take(2).ToArray();
            settings.Assign(0, ids[0]);
            settings.Assign(1, ids[1]);
            settings.Assign(0, ids[1]);
            var saved = new OutputSettings(audio, path, legacy);
            Check(saved.Id(0) == ids[1] && saved.Id(1) == ids[0], "swap persists");
            saved.Assign(saved.Count, "c");
            saved = new OutputSettings(audio, path, legacy);
            Check(saved.Count == 3 && saved.Next("a", audio.Outputs()) == 2, "third output persists");
            fake.Devices.Remove("a");
            saved.Refresh(audio.Outputs());
            Check(saved.Id(1) == "a" && saved.Next("b", audio.Outputs()) == 2, "skip missing and keep assignment");
            fake.Devices.Remove("c");
            Check(saved.Next("b", audio.Outputs()) == -1, "no alternative");
            fake.Devices.Clear();
            Check(saved.Next(null, audio.Outputs()) == -1, "no outputs");
            fake.Devices["a"] = "Reconnected";
            saved.Refresh(audio.Outputs());
            Check(saved.Name(1) == "Reconnected" && saved.Next(null, audio.Outputs()) == 1, "reconnect by ID");
            saved.Remove(2);
            Check(new OutputSettings(audio, path, legacy).Count == 2, "remove persists");
            UiTests.Run(dir);
            StoreScreenshots.Run(dir);
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        } finally {
            Directory.Delete(dir, true);
        }
    }
}
