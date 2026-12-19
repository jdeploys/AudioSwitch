using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

sealed class FakeHotkeys : IHotkeys {
    public readonly System.Collections.Generic.HashSet<int> Live = new System.Collections.Generic.HashSet<int>();
    public bool Register(int id, System.Windows.Input.ModifierKeys mods, System.Windows.Input.Key key) {
        return key != System.Windows.Input.Key.F9 && Live.Add(id);
    }
    public void Unregister(int id) { Live.Remove(id); }
}

static class UiTests {
    static void Click(Button button) {
        if (!button.IsEnabled) throw new Exception("disabled: " + button.Name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    static void Check(bool value, string test) {
        if (!value) throw new Exception(test);
        Console.WriteLine("PASS " + test);
    }

    static double IconCenterY(OutputPanel window, Button button) {
        var origin = button.TranslatePoint(new Point(), window);
        var drawing = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)window.Width, (int)window.Height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        drawing.Render(window);
        var area = new Int32Rect((int)origin.X, (int)origin.Y, (int)button.ActualWidth, (int)button.ActualHeight);
        int stride = area.Width * 4;
        var pixels = new byte[stride * area.Height];
        drawing.CopyPixels(area, pixels, stride, 0);
        int top = area.Height, bottom = -1;
        for (int i = 0; i < pixels.Length; i += 4) {
            if (pixels[i + 2] < 65) continue;
            int y = i / stride;
            top = Math.Min(top, y);
            bottom = Math.Max(bottom, y);
        }
        if (bottom < top) throw new Exception("blank icon: " + button.Name);
        return area.Y + (top + bottom) / 2.0;
    }

    static void Snapshot(OutputPanel window, string name) {
        string folder = Environment.GetEnvironmentVariable("AUDIOSWITCH_TEST_SCREENSHOTS");
        if (string.IsNullOrEmpty(folder)) return;
        window.UpdateLayout();
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(388,342,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(window);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using (var stream = File.Create(Path.Combine(folder, name + ".png"))) png.Save(stream);
    }

    public static void Run(string dir) {
        var fake = new FakeAudio();
        var audio = new AudioService(fake);
        string path = Path.Combine(dir, "ui.txt");
        File.WriteAllLines(path, new[] { "a", "b" });
        var settings = new OutputSettings(audio, path, "");
        var keys = new FakeHotkeys();
        string shortcutPath = Path.Combine(dir, "keys.txt");
        using (var shortcut = new Shortcut(keys, shortcutPath))
        using (var window = new OutputPanel(audio, settings, shortcut, i => { throw new Exception("unexpected switch"); })) {
            window.Open();
            window.UpdateLayout();
            Check(window.Cards.Children.Count == 2, "two default cards");
            Check(IconCenterY(window, window.AddDevice) == IconCenterY(window, window.ClosePanel),
                  "add and close centered on the same pixel row");
            Snapshot(window, "home");
            Click(window.AddDevice);
            var picker = (DevicePicker)window.Page.Content;
            Check(picker.Devices.Children.Count == 1, "only unused devices listed");
            fake.Devices.Remove("c");
            window.ReadOutputs();
            Check(picker.Devices.Children.Count == 0, "picker removes disconnected device");
            fake.Devices["c"] = "Third";
            window.ReadOutputs();
            Snapshot(window, "picker");
            Click((Button)picker.Devices.Children[0]);
            Check(window.Cards.Children.Count == 3, "added reconnected device");
            fake.Devices.Remove("c");
            window.ReadOutputs();
            Snapshot(window, "three");
            var card = (ContentControl)window.Cards.Children[2];
            Check(!((Button)card.Template.FindName("Select", card)).IsEnabled, "offline switch disabled");
            Click((Button)card.Template.FindName("Settings", card));
            Click(picker.RemoveCard);
            Check(settings.Count == 2, "offline card removable");
            Click(window.EditShortcut);
            window.UpdateLayout();
            Snapshot(window, "editor");
            Check(window.EditingShortcut, "shortcut editor");
            Click(((ShortcutEditor)window.Page.Content).CancelShortcut);
            int original = shortcut.Id;
            Check(shortcut.Save(Shortcut.DefaultMods, System.Windows.Input.Key.F9) != null &&
                  keys.Live.SetEquals(new[] { original }), "shortcut conflict keeps registration");
            Check(shortcut.Save(Shortcut.DefaultMods, System.Windows.Input.Key.F8) == null &&
                  keys.Live.SetEquals(new[] { shortcut.Id }), "replacement releases previous shortcut");
            window.Hide();
            window.Open();
            Check(window.IsVisible && window.Page.Content == null, "popup reopens");
        }
        Check(keys.Live.Count == 0, "shortcut released on shutdown");
        using (var restored = new Shortcut(keys, shortcutPath))
            Check(restored.KeyCode == System.Windows.Input.Key.F8, "saved shortcut restored");
    }
}
