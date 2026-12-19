using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevices {
    void EnumAudioEndpoints(int flow, uint states, out IDeviceCollection collection);
    void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDevice device);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice {
    void Activate(ref Guid iid, uint context, IntPtr parameters, out IEndpointVolume volume);
    void OpenPropertyStore(uint mode, out IPropertyStore properties);
    void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    void GetState(out int state);
}

[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDeviceCollection {
    void GetCount(out uint count);
    void Item(uint index, out IDevice device);
}

[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore {
    void GetCount();
    void GetAt();
    void GetValue(ref PropertyKey key, out PropVariant value);
}

[StructLayout(LayoutKind.Sequential)]
struct PropertyKey { public Guid Format; public uint Id; }

[StructLayout(LayoutKind.Explicit, Size = 24)]
struct PropVariant {
    [FieldOffset(0)] public ushort Type;
    [FieldOffset(8)] public IntPtr Text;
}

// IAudioEndpointVolume slots through GetMute.
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IEndpointVolume {
    void RegisterControlChangeNotify();
    void UnregisterControlChangeNotify();
    void GetChannelCount();
    void SetMasterVolumeLevel();
    void SetMasterVolumeLevelScalar(float value, IntPtr context);
    void GetMasterVolumeLevel();
    void GetMasterVolumeLevelScalar(out float value);
    void SetChannelVolumeLevel();
    void SetChannelVolumeLevelScalar();
    void GetChannelVolumeLevel();
    void GetChannelVolumeLevelScalar();
    void SetMute([MarshalAs(UnmanagedType.Bool)] bool muted, IntPtr context);
    void GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
}

// Undocumented Windows IPolicyConfig. Unused methods preserve COM slot order.
[ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicy {
    void GetMixFormat();
    void GetDeviceFormat();
    void ResetDeviceFormat();
    void SetDeviceFormat();
    void GetProcessingPeriod();
    void SetProcessingPeriod();
    void GetShareMode();
    void SetShareMode();
    void GetPropertyValue();
    void SetPropertyValue();
    void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
}

sealed class CoreAudio : IAudioBackend {
    readonly IDevices devices = (IDevices)Create("BCDE0395-E52F-467C-8E3D-C4579291692E");
    readonly IPolicy policy = (IPolicy)Create("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");

    static object Create(string clsid) {
        return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(clsid)));
    }

    [DllImport("ole32.dll")]
    static extern int PropVariantClear(ref PropVariant value);

    static string FriendlyName(IDevice device) {
        IPropertyStore store;
        device.OpenPropertyStore(0, out store);
        var key = new PropertyKey { Format = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id = 14 };
        PropVariant value;
        store.GetValue(ref key, out value);
        try { return value.Type == 31 ? Marshal.PtrToStringUni(value.Text) : null; }
        finally { PropVariantClear(ref value); }
    }

    public Dictionary<string,string> Outputs() {
        var result = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        IDeviceCollection collection;
        devices.EnumAudioEndpoints(0, 1, out collection); // eRender, DEVICE_STATE_ACTIVE
        uint count;
        collection.GetCount(out count);
        for (uint i = 0; i < count; i++) {
            try {
                IDevice device;
                collection.Item(i, out device);
                string id;
                device.GetId(out id);
                try { result[id] = FriendlyName(device) ?? id; }
                catch (COMException) { result[id] = id; }
            } catch (COMException) {
                // A device can disappear during enumeration.
            }
        }
        return result;
    }

    public string Current(int role) {
        IDevice device;
        devices.GetDefaultAudioEndpoint(0, role, out device);
        string id;
        device.GetId(out id);
        return id;
    }

    public bool Active(string id) {
        IDevice device;
        devices.GetDevice(id, out device);
        int state;
        device.GetState(out state);
        return state == 1;
    }

    IEndpointVolume Volume(string id) {
        IDevice device;
        devices.GetDevice(id, out device);
        Guid iid = typeof(IEndpointVolume).GUID;
        IEndpointVolume volume;
        device.Activate(ref iid, 23, IntPtr.Zero, out volume);
        return volume;
    }

    public float GetVolume(string id) {
        var volume = Volume(id);
        try {
            float value;
            volume.GetMasterVolumeLevelScalar(out value);
            return value;
        } finally { Marshal.ReleaseComObject(volume); }
    }

    public void SetVolume(string id, float value) {
        if (!(value >= 0 && value <= 1)) throw new ArgumentOutOfRangeException("value");
        var volume = Volume(id);
        try { volume.SetMasterVolumeLevelScalar(value, IntPtr.Zero); }
        finally { Marshal.ReleaseComObject(volume); }
    }

    public bool Muted(string id) {
        var volume = Volume(id);
        try {
            bool muted;
            volume.GetMute(out muted);
            return muted;
        } finally { Marshal.ReleaseComObject(volume); }
    }

    public void ToggleMute(string id) {
        var volume = Volume(id);
        try {
            bool muted;
            volume.GetMute(out muted);
            volume.SetMute(!muted, IntPtr.Zero);
        } finally { Marshal.ReleaseComObject(volume); }
    }

    public void SetDefault(string id, int role) { policy.SetDefaultEndpoint(id, role); }
}
