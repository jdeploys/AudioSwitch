using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

partial class OutputPanel : Window, IDisposable {
    readonly OutputSettings settings;
    readonly AudioService audio;
    readonly Shortcut shortcut;
    readonly Action<int> select;
    readonly ShortcutEditor editor;
    readonly DevicePicker picker;
    readonly List<DeviceCard> rows = new List<DeviceCard>();
    readonly DispatcherTimer refresh = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
    bool disposing;

    public bool EditingShortcut => IsVisible && Page.Content == editor;
    string ShortcutHint => shortcut.Active ? "전환 단축키" : "단축키 등록 실패";

    public OutputPanel(AudioService audio, OutputSettings settings, Shortcut shortcut, Action<int> select) {
        InitializeComponent();
        this.audio = audio;
        this.settings = settings;
        this.shortcut = shortcut;
        this.select = select;
        System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(this);
        editor = new ShortcutEditor(shortcut, Home);
        picker = new DevicePicker(settings, Home, ReadOutputs);
        AddDevice.Click += delegate { Pick(settings.Count); };
        EditShortcut.Click += delegate { Navigate(editor); editor.Begin(); };
        ClosePanel.Click += delegate { Hide(); };
        refresh.Tick += delegate { ReadOutputs(); };
        IsVisibleChanged += delegate { refresh.IsEnabled = IsVisible; };
        Deactivated += delegate { if (!disposing) Hide(); };
        PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape) {
                if (Page.Content != null) Home(); else Hide();
                e.Handled = true;
            } else if (EditingShortcut) editor.CaptureKey(key, e);
        };
        Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) {
            if (!disposing) { e.Cancel = true; Hide(); }
        };
    }

    public void ShowCurrentShortcut() { editor.ShowCurrentShortcut(); }

    void Navigate(UserControl page) {
        Page.Content = page;
        Page.Visibility = page == null ? Visibility.Collapsed : Visibility.Visible;
        HomePage.Visibility = page == null ? Visibility.Visible : Visibility.Collapsed;
    }

    void Home() {
        Navigate(null);
        Hint.Text = ShortcutHint;
        Keys.Text = shortcut.Label;
        bool added = rows.Count > 0 && settings.Count > rows.Count;
        if (rows.Count != settings.Count) {
            rows.Clear();
            Cards.Children.Clear();
            for (int i = 0; i < settings.Count; i++) {
                int index = i;
                var card = new ContentControl {
                    Template = (ControlTemplate)FindResource("Device"), Focusable = false,
                    Margin = new Thickness(0, i == 0 ? 0 : 12, 0, 0)
                };
                Cards.Children.Add(card);
                rows.Add(new DeviceCard(audio, settings, i, card, () => Pick(index),
                    () => select(index), ReadOutputs, Change));
            }
            if (added) CardScroll.ScrollToEnd();
        }
        ReadOutputs();
    }

    public void Pick(int index) {
        Navigate(picker);
        picker.Begin(index);
        ReadOutputs();
    }

    void Change(Action change) {
        try { change(); Hint.Text = ShortcutHint; }
        catch (COMException) { Hint.Text = "장치 연결을 확인하세요"; }
    }

    internal void ReadOutputs() {
        if (Page.Content == editor) return;
        string current = null;
        try {
            var devices = audio.Outputs();
            settings.Refresh(devices);
            if (Page.Content == picker) { picker.Refresh(devices); return; }
            current = audio.Current(0);
        } catch (COMException) {
            if (Page.Content == picker) { picker.Refresh(new Dictionary<string,string>()); return; }
        }
        foreach (var row in rows) row.Read(current);
    }

    public void Open() {
        Home();
        var point = Forms.Cursor.Position;
        var area = Forms.Screen.FromPoint(point).WorkingArea;
        uint dx, dy;
        if (NativeMethods.GetDpiForMonitor(NativeMethods.MonitorFromPoint(point, 2), 0, out dx, out dy) != 0) dx = dy = 96;
        int width = (int)Math.Round(Width * dx / 96);
        int height = (int)Math.Round(Height * dy / 96);
        int gap = (int)(10 * dx / 96);
        int x = Math.Max(area.Left + gap, Math.Min(point.X - width / 2, area.Right - width - gap));
        int y = point.Y - height - gap;
        if (y < area.Top) y = point.Y + gap;
        y = Math.Max(area.Top + gap, Math.Min(y, area.Bottom - height - gap));
        var handle = new WindowInteropHelper(this).EnsureHandle();
        NativeMethods.SetWindowPos(handle, IntPtr.Zero, x, y, width, height, 0x14);
        Show();
        NativeMethods.SetForegroundWindow(handle);
        Activate();
    }

    public void Dispose() {
        disposing = true;
        refresh.Stop();
        Close();
    }
}
