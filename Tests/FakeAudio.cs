using System;
using System.Collections.Generic;

sealed class FakeAudio : IAudioBackend {
    public readonly Dictionary<string,string> Devices = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
        { "a", "First" }, { "b", "Second" }, { "c", "Third" }
    };
    public readonly string[] Defaults = { "a", "a", "chat" };
    public bool FailMedia;
    public Dictionary<string,string> Outputs() { return new Dictionary<string,string>(Devices, Devices.Comparer); }
    public string Current(int role) { return Defaults[role]; }
    public bool Active(string id) { return Devices.ContainsKey(id); }
    public float GetVolume(string id) { return 0.42f; }
    public bool Muted(string id) { return false; }
    public void SetVolume(string id, float level) { throw new Exception("unexpected volume write"); }
    public void ToggleMute(string id) { throw new Exception("unexpected mute write"); }
    public void SetDefault(string id, int role) {
        if (FailMedia && role == 1 && id == "b") throw new InvalidOperationException();
        Defaults[role] = id;
    }
}
