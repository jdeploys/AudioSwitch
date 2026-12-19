using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

sealed class OutputSettings {
    const string Header = "AudioSwitch/2";
    readonly string path;
    readonly AudioService audio;
    List<AudioDevice> slots;
    bool needsDefault;
    public int Count => slots.Count;
    public static string Role(int i) => i == 0 ? "스피커" : i == 1 ? "헤드셋" : "출력 " + (i + 1);
    public string Id(int i) => slots[i].Id;
    public string Name(int i) => Id(i) == "" ? "장치 선택" :
        slots[i].Name == "" ? "저장된 장치" : slots[i].Name;
    public string Label(int i) => Role(i) + " · " + Name(i);
    public int IndexOf(string id) => string.IsNullOrEmpty(id) ? -1 :
        slots.FindIndex(s => AudioService.Same(s.Id, id));

    public OutputSettings(AudioService audio, string path, string legacy) {
        this.audio = audio;
        this.path = path;
        slots = Load(path) ?? Load(legacy) ?? new List<AudioDevice>();
        needsDefault = slots.Count == 0;
        while (slots.Count < 2) slots.Add(new AudioDevice("", ""));
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < Count; i++)
            if (!seen.Add(Id(i))) slots[i] = new AudioDevice("", "");
        try { Refresh(audio.Outputs()); } catch (COMException) {}
    }

    static List<AudioDevice> Load(string file) {
        if (!File.Exists(file)) return null;
        string[] lines;
        try { lines = File.ReadAllLines(file); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        var devices = new List<AudioDevice>();
        if (lines.FirstOrDefault() == Header) {
            for (int i = 1; i < lines.Length; i += 2)
                devices.Add(new AudioDevice(lines[i], lines.ElementAtOrDefault(i + 1)));
        } else if (lines.Length == 2 || lines.Length == 4) {
            for (int i = 0; i < 2; i++)
                devices.Add(new AudioDevice(lines[i], lines.ElementAtOrDefault(i + 2)));
        }
        return devices.Count == 0 ? null : devices;
    }

    public void Refresh(Dictionary<string,string> devices) {
        if (needsDefault) {
            string id = audio.Current(0);
            if (!string.IsNullOrEmpty(id) && devices.ContainsKey(id)) {
                slots[0] = new AudioDevice(id, devices[id]);
                needsDefault = false;
            }
        }
        for (int i = 0; i < Count; i++) {
            string name;
            if (devices.TryGetValue(Id(i), out name) && name != slots[i].Name && name != Id(i))
                slots[i] = new AudioDevice(Id(i), name);
        }
    }

    public int Next(string current, Dictionary<string,string> available) {
        int start = IndexOf(current);
        // Preserve the headset shortcut when Windows is on an unrelated output.
        int first = start < 0 ? 1 : start + 1;
        for (int n = 0; n < Count; n++) {
            int i = (first + n) % Count;
            if (i != start && available.ContainsKey(Id(i))) return i;
        }
        return -1;
    }

    public void Assign(int index, string id) {
        var devices = audio.Outputs();
        if (!devices.ContainsKey(id)) throw new InvalidOperationException("장치 연결을 확인하세요.");
        var next = new List<AudioDevice>(slots);
        int other = IndexOf(id);
        if (index == Count) {
            if (other >= 0) throw new InvalidOperationException("이미 등록한 장치입니다.");
            next.Add(new AudioDevice(id, devices[id]));
        } else {
            if (other >= 0) next[other] = slots[index];
            next[index] = new AudioDevice(id, devices[id]);
        }
        Save(next);
    }

    public void Remove(int index) {
        if (index < 2) throw new InvalidOperationException("기본 카드는 삭제할 수 없습니다.");
        var next = new List<AudioDevice>(slots);
        next.RemoveAt(index);
        Save(next);
    }

    void Save(List<AudioDevice> next) {
        var lines = new List<string> { Header };
        foreach (var device in next) {
            lines.Add(device.Id);
            lines.Add(device.Name.Replace('\r', ' ').Replace('\n', ' '));
        }
        SettingsFile.Write(path, lines.ToArray());
        slots = next;
        needsDefault = false;
    }
}
