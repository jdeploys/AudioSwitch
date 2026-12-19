using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

interface IAudioBackend {
    Dictionary<string,string> Outputs();
    string Current(int role);
    bool Active(string id);
    float GetVolume(string id);
    bool Muted(string id);
    void SetVolume(string id, float level);
    void ToggleMute(string id);
    void SetDefault(string id, int role);
}

sealed class AudioService {
    readonly IAudioBackend backend;
    public AudioService(IAudioBackend backend) { this.backend = backend; }
    public Dictionary<string,string> Outputs() { return backend.Outputs(); }
    public string Current(int role) {
        try { return backend.Current(role); }
        catch (COMException e) when (e.HResult == unchecked((int)0x80070490)) { return null; }
    }
    public bool Active(string id) { return backend.Active(id); }
    public float GetVolume(string id) { return backend.GetVolume(id); }
    public bool Muted(string id) { return backend.Muted(id); }
    public void SetVolume(string id, float level) { backend.SetVolume(id, level); }
    public void ToggleMute(string id) { backend.ToggleMute(id); }

    public static bool Same(string a, string b) {
        return String.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    public async Task SelectOutputAsync(string id) {
        if (!Active(id)) throw new InvalidOperationException("장치 연결을 확인하세요.");
        string console = Current(0), media = Current(1);
        try {
            backend.SetDefault(id, 0);
            backend.SetDefault(id, 1);
            for (int i = 0; i < 20; i++) {
                if (Same(Current(0), id) && Same(Current(1), id)) return;
                await Task.Delay(25);
            }
            throw new InvalidOperationException("Windows 기본 출력 변경을 확인할 수 없습니다.");
        } catch {
            Restore(console, 0);
            Restore(media, 1);
            throw;
        }
    }

    void Restore(string id, int role) {
        if (id == null) return;
        try { if (Active(id)) backend.SetDefault(id, role); }
        catch (COMException) { /* Preserve the original switch error on disconnect. */ }
    }
}
