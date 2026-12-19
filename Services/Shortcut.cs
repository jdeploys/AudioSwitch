using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Input;

sealed class Shortcut : IDisposable {

    public const ModifierKeys DefaultMods = ModifierKeys.Control | ModifierKeys.Alt;
    public const Key DefaultKey = Key.F10;
    public ModifierKeys Mods { get; private set; }
    public Key KeyCode { get; private set; }
    public int Id { get; private set; }
    public bool Active { get { return Id != 0; } }
    public string Label { get { return Format(Mods, KeyCode); } }
    public event Action Changed;
    readonly IHotkeys hotkeys;
    readonly string path;

    public Shortcut(IHotkeys hotkeys, string path) {
        this.hotkeys = hotkeys;
        this.path = path;
        Mods = DefaultMods;
        KeyCode = DefaultKey;
        try {
            if (File.Exists(path)) {
                var lines = File.ReadAllLines(path);
                ModifierKeys mods;
                Key key;
                if (lines.Length == 2 && Enum.TryParse(lines[0], out mods) &&
                    Enum.TryParse(lines[1], out key) && Valid(mods, key)) {
                    Mods = mods;
                    KeyCode = key;
                }
            }
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
        if (Register(1, Mods, KeyCode)) Id = 1;
    }

    bool Register(int id, ModifierKeys mods, Key key) {
        return hotkeys.Register(id, mods, key);
    }

    public static bool Valid(ModifierKeys mods, Key key) {
        if ((mods & ~(DefaultMods | ModifierKeys.Shift)) != 0) return false;
        if (key >= Key.F1 && key <= Key.F24) return true;
        return (mods & DefaultMods) != 0 && ((key >= Key.A && key <= Key.Z) ||
            (key >= Key.D0 && key <= Key.D9) || (key >= Key.NumPad0 && key <= Key.NumPad9));
    }

    public static string Format(ModifierKeys mods, Key key) {
        return ((mods & ModifierKeys.Control) != 0 ? "Ctrl + " : "") +
               ((mods & ModifierKeys.Alt) != 0 ? "Alt + " : "") +
               ((mods & ModifierKeys.Shift) != 0 ? "Shift + " : "") +
               (key >= Key.D0 && key <= Key.D9 ? key.ToString().Substring(1) : key.ToString());
    }

    public string Save(ModifierKeys mods, Key key) {
        if (!Valid(mods, key)) return "지원하는 키 조합을 입력하세요.";
        if (Active && mods == Mods && key == KeyCode) return null;
        // Keep the live shortcut until registration and persistence both succeed.
        int next = Id == 1 ? 2 : 1;
        if (!Register(next, mods, key)) return "이미 사용 중이거나 등록할 수 없는 조합입니다.";
        try {
            SettingsFile.Write(path, new[] { mods.ToString(), key.ToString() });
        } catch (Exception e) {
            hotkeys.Unregister(next);
            if (!(e is IOException || e is UnauthorizedAccessException)) throw;
            return "설정 파일을 저장할 수 없습니다.";
        }
        if (Active) hotkeys.Unregister(Id);
        Id = next;
        Mods = mods;
        KeyCode = key;
        if (Changed != null) Changed();
        return null;
    }

    public void Dispose() {
        if (Active) hotkeys.Unregister(Id);
        Id = 0;
    }
}
