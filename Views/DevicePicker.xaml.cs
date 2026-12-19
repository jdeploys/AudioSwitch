using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

partial class DevicePicker : UserControl {
    readonly OutputSettings settings;
    readonly Action back;
    int index;
    Dictionary<string,string> previous;

    public DevicePicker(OutputSettings settings, Action back, Action reload) {
        InitializeComponent();
        this.settings = settings;
        this.back = back;
        Back.Click += delegate { back(); };
        Reload.Click += delegate { previous = null; reload(); };
        RemoveCard.Click += delegate { Save(() => settings.Remove(index)); };
    }

    public void Begin(int slot) {
        previous = null;
        index = slot;
        Heading.Text = index == settings.Count ? "출력 장치 추가" : OutputSettings.Role(index) + " 장치 선택";
        RemoveCard.Visibility = index >= 2 && index < settings.Count ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
    }

    public void Refresh(Dictionary<string,string> outputs) {
        if (previous != null && previous.Count == outputs.Count &&
            outputs.All(p => previous.TryGetValue(p.Key, out string value) && p.Value == value)) return;
        previous = outputs;
        Devices.Children.Clear();
        bool adding = index == settings.Count;
        Message.Text = adding ? "등록하지 않은 장치를 추가할 수 있습니다." : "장치를 지정한 뒤 메인 화면에서 출력을 전환하세요.";
        foreach (var pair in outputs.OrderByDescending(p => settings.IndexOf(p.Key) == index).ThenBy(p => p.Value)) {
            string id = pair.Key;
            int other = settings.IndexOf(id);
            if (adding && other >= 0) continue;
            bool current = other == index;
            bool swap = other >= 0 && !current;
            var row = new DockPanel { Margin = new Thickness(10, 9, 10, 9) };
            if (current || swap) {
                var label = new TextBlock {
                    Text = current ? "✓ 선택됨" : "맞바꾸기", Margin = new Thickness(6,0,0,0),
                    Foreground = (Brush)FindResource("Accent"), VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(label, Dock.Right);
                row.Children.Add(label);
            }
            row.Children.Add(new TextBlock { Text = pair.Value, FontSize = 13, TextWrapping = TextWrapping.Wrap });
            var item = new Button { Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                ToolTip = swap ? OutputSettings.Role(other) + " 장치와 맞바꿉니다" : pair.Value };
            item.Background = current ? (Brush)FindResource("LiveCard") : (Brush)FindResource("Surface");
            item.Margin = new Thickness(0,0,4,5);
            AutomationProperties.SetName(item, pair.Value + (swap ? " 맞바꾸기" : ""));
            item.Click += delegate {
                if (current) back();
                else Save(() => settings.Assign(index, id));
            };
            Devices.Children.Add(item);
        }
        if (outputs.Count == 0) Message.Text = "재생 장치를 연결하면 여기에 표시됩니다.";
        else if (Devices.Children.Count == 0) Message.Text = "연결된 장치가 모두 등록되어 있습니다.";
    }

    void Save(Action change) {
        try { change(); back(); }
        catch (IOException) { Message.Text = "설정을 저장할 수 없습니다."; }
        catch (UnauthorizedAccessException) { Message.Text = "설정 폴더의 쓰기 권한을 확인하세요."; }
        catch (COMException) { Message.Text = "장치 목록을 새로 고침하세요."; }
        catch (InvalidOperationException e) { Message.Text = e.Message; }
    }
}
