using System;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

sealed class DeviceCard {
    readonly ContentControl card;
    readonly Button mute;
    readonly Slider slider;
    readonly TextBlock percent, check;
    readonly AudioService audio;
    readonly string name;
    readonly int index;
    readonly OutputSettings settings;
    readonly Button button;
    string Id { get { return settings.Id(index); } }
    bool reading;

    T Part<T>(string key) { return (T)card.Template.FindName(key, card); }

    public DeviceCard(AudioService audio, OutputSettings settings, int index, ContentControl card,
                      Action pick, Action select, Action refresh, Action<Action> change) {
        this.audio = audio;
        this.index = index;
        this.settings = settings;
        name = OutputSettings.Role(index);
        this.card = card;
        card.ApplyTemplate();
        Part<TextBlock>("Name").Text = name;
        var gear = Part<Button>("Settings");
        gear.ToolTip = name + " 장치 설정";
        AutomationProperties.SetName(gear, (string)gear.ToolTip);
        gear.Click += delegate { pick(); };
        Part<System.Windows.Shapes.Path>("Icon").Data = (Geometry)card.FindResource(
            index == 0 ? "SpeakerIcon" : index == 1 ? "HeadsetIcon" : "LoudIcon");
        button = Part<Button>("Select");
        check = Part<TextBlock>("Check");
        percent = Part<TextBlock>("Percent");
        mute = Part<Button>("Mute");
        slider = Part<Slider>("Volume");
        AutomationProperties.SetName(button, name + " 선택");
        AutomationProperties.SetName(slider, name + " 볼륨");
        button.Click += delegate {
            if (Id == "") pick();
            else { select(); refresh(); }
        };
        mute.Click += delegate {
            change(() => audio.ToggleMute(Id));
            refresh();
        };
        slider.ValueChanged += delegate {
            if (reading) return;
            change(() => audio.SetVolume(Id, (float)(slider.Value / 100)));
            percent.Text = slider.Value + "%";
        };
        slider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e) {
            slider.Value = Math.Max(0, Math.Min(100, slider.Value + Math.Sign(e.Delta) * 2));
            e.Handled = true;
        };
    }

    public void Read(string current) {
        if (slider.IsMouseCaptureWithin) return;
        reading = true;
        try {
            string id = Id;
            var model = Part<TextBlock>("Model");
            model.Text = settings.Name(index);
            model.ToolTip = model.Text;
            bool selected = AudioService.Same(current, id);
            card.Tag = selected ? "current" : "";
            check.Foreground = (Brush)card.FindResource("Accent");
            check.Text = selected ? "✓  사용 중" : "";
            if (id != "" && audio.Active(id)) {
                double value = Math.Round(audio.GetVolume(id) * 100);
                bool muted = audio.Muted(id);
                button.IsEnabled = mute.IsEnabled = slider.IsEnabled = true;
                slider.Value = value;
                percent.Text = value + "%";
                mute.Content = card.FindResource(muted ? "MutedIcon" : value < 34 ? "QuietIcon" :
                    value < 67 ? "MediumIcon" : "LoudIcon");
                mute.ToolTip = muted ? "음소거 해제" : "음소거";
                AutomationProperties.SetName(mute, name + " " + mute.ToolTip);
                mute.Foreground = muted ? Brushes.LightSalmon : Brushes.WhiteSmoke;
                slider.Foreground = muted ? Brushes.SlateGray : (Brush)card.FindResource("LevelFill");
                return;
            }
        } catch (COMException) {
            // A USB device may disappear between the state and volume reads.
        } finally { reading = false; }
        button.IsEnabled = Id == "";
        mute.IsEnabled = slider.IsEnabled = false;
        card.Tag = "";
        check.Foreground = Brushes.Silver;
        check.Text = Id == "" ? "" : "연결 끊김";
        percent.Text = "—";
        mute.Content = card.FindResource("MutedIcon");
        mute.Foreground = Brushes.Gray;
        mute.ToolTip = null;
        reading = true;
        try { slider.Value = 0; } finally { reading = false; }
    }
}
