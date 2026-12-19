using System;
using System.Windows.Input;

interface IHotkeys {
    bool Register(int id, ModifierKeys mods, Key key);
    void Unregister(int id);
}

sealed class WindowsHotkeys : IHotkeys {
    readonly IntPtr handle;
    public WindowsHotkeys(IntPtr handle) { this.handle = handle; }

    public bool Register(int id, ModifierKeys mods, Key key) {
        const uint NoRepeat = 0x4000;
        return NativeMethods.RegisterHotKey(handle, id, NoRepeat | (uint)mods, (uint)KeyInterop.VirtualKeyFromKey(key));
    }

    public void Unregister(int id) { NativeMethods.UnregisterHotKey(handle, id); }
}
