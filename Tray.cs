using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class Tray : NativeWindow, IDisposable {
    readonly AudioService audio = new AudioService(new CoreAudio());
    readonly OutputSettings settings;
    readonly NotifyIcon icon = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly ToolStripMenuItem switchItem;
    readonly Shortcut shortcut;
    readonly OutputPanel panel;

    static Icon Headphones() {
        using (var bitmap = new Bitmap(32, 32))
        using (var g = Graphics.FromImage(bitmap))
        using (var background = new SolidBrush(Color.FromArgb(88, 101, 242)))
        using (var pen = new Pen(Color.White, 3)) {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(background, 0, 0, 32, 32);
            g.DrawArc(pen, 7, 7, 18, 18, 180, 180);
            g.FillRectangle(Brushes.White, 6, 16, 6, 8);
            g.FillRectangle(Brushes.White, 20, 16, 6, 8);
            IntPtr handle = bitmap.GetHicon();
            try { return (Icon)Icon.FromHandle(handle).Clone(); }
            finally { NativeMethods.DestroyIcon(handle); }
        }
    }

    public Tray() {
        settings = new OutputSettings(audio,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AudioSwitch", "devices.txt"),
            Path.Combine(Application.StartupPath, "devices.txt"));
        CreateHandle(new CreateParams { Caption = "AudioSwitch" });
        shortcut = new Shortcut(new WindowsHotkeys(Handle), Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "AudioSwitch", "shortcut.txt"));
        switchItem = new ToolStripMenuItem("전환", null, delegate { Switch(-1); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(switchItem);
        menu.Items.Add("종료", null, delegate { Application.Exit(); });
        menu.Opening += delegate { RefreshMenu(); };
        panel = new OutputPanel(audio, settings, shortcut, Switch);
        icon.Icon = Headphones();
        shortcut.Changed += UpdateShortcut;
        UpdateShortcut();
        icon.ContextMenuStrip = menu;
        icon.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) panel.Open();
        };
        icon.Visible = true;
        if (!shortcut.Active) Notify("단축키 등록 실패", "트레이 아이콘을 클릭해 전환하세요.");
    }

    void UpdateShortcut() {
        icon.Text = shortcut.Active ? "출력 전환 · " + shortcut.Label : "출력 전환";
        switchItem.Text = shortcut.Active ? "전환   " + shortcut.Label : "전환";
    }

    void RefreshMenu() {
        while (menu.Items[0] is ToolStripMenuItem) {
            var item = menu.Items[0];
            menu.Items.RemoveAt(0);
            item.Dispose();
        }
        try {
            var available = audio.Outputs();
            settings.Refresh(available);
            int current = settings.IndexOf(audio.Current(0));
            for (int i = 0; i < settings.Count; i++) {
                int index = i;
                var item = new ToolStripMenuItem(settings.Label(i).Replace("&", "&&"), null, delegate { Switch(index); });
                item.Enabled = available.ContainsKey(settings.Id(i));
                item.Checked = i == current;
                menu.Items.Insert(i, item);
            }
        } catch (COMException) { Notify("장치 조회 실패", "오디오 서비스를 확인하세요."); }
    }

    void Notify(string title, string message) {
        icon.ShowBalloonTip(1500, title, message, ToolTipIcon.None);
    }

    bool switching;
    async void Switch(int index) {
        if (switching) return;
        switching = true;
        try {
            if (index < 0) {
                var available = audio.Outputs();
                settings.Refresh(available);
                index = settings.Next(audio.Current(0), available);
                if (index < 0) {
                    for (int i = 0; i < settings.Count; i++)
                        if (settings.Id(i) == "") { panel.Open(); panel.Pick(i); return; }
                    Notify("전환할 장치 없음", "다른 등록 장치를 연결하거나 장치 설정을 확인하세요.");
                    return;
                }
            }
            if (settings.Id(index) == "") { panel.Open(); panel.Pick(index); return; }
            string label = settings.Label(index);
            await audio.SelectOutputAsync(settings.Id(index));
            if (!panel.IsVisible) Notify("출력 전환", label);
        } catch (Exception e) {
            Notify("출력 전환 실패", e.Message);
        } finally { switching = false; }
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x0312 && shortcut.Active && m.WParam.ToInt32() == shortcut.Id) {
            if (panel.EditingShortcut) panel.ShowCurrentShortcut();
            else Switch(-1);
        }
        else base.WndProc(ref m);
    }

    public void Dispose() {
        shortcut.Dispose();
        Icon picture = icon.Icon;
        icon.Dispose();
        picture.Dispose();
        panel.Dispose();
        menu.Dispose();
        DestroyHandle();
    }

}
