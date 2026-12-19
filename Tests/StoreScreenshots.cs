using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Render the actual WPF views using only sample endpoints. Never capture the desktop.
static class StoreScreenshots {
    public static void Run(string dir) {
        string folder = Environment.GetEnvironmentVariable("AUDIOSWITCH_STORE_SCREENSHOTS");
        if (string.IsNullOrEmpty(folder)) return;
        Directory.CreateDirectory(folder);
        var fake = new FakeAudio();
        fake.Devices["a"] = "데스크 스피커";
        fake.Devices["b"] = "USB 헤드셋";
        fake.Devices["c"] = "블루투스 이어폰";
        fake.Devices["d"] = "HDMI 모니터";
        fake.Devices["e"] = "USB 오디오 인터페이스";
        var audio = new AudioService(fake);
        string path = Path.Combine(dir, "example.txt");
        File.WriteAllLines(path, new[] { "a", "b" });
        var settings = new OutputSettings(audio, path, "");
        using (var shortcut = new Shortcut(new FakeHotkeys(), Path.Combine(dir, "demo-keys.txt")))
        using (var window = new OutputPanel(audio, settings, shortcut, i => {})) {
            window.Open();
            Render(window, folder, "01-outputs");
            window.Pick(1);
            Render(window, folder, "02-select");
            window.Pick(settings.Count);
            Render(window, folder, "03-add");
            ((DevicePicker)window.Page.Content).Back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.EditShortcut.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Render(window, folder, "04-shortcut");
        }
    }

    static void Render(OutputPanel window, string folder, string name) {
        window.UpdateLayout();
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen()) {
            context.DrawRectangle(new SolidColorBrush(Color.FromRgb(44,46,56)), null, new Rect(0,0,720,450));
            context.DrawRectangle(new VisualBrush(window), null, new Rect(
                (720 - window.Width) / 2, (450 - window.Height) / 2, window.Width, window.Height));
        }
        var bitmap = new RenderTargetBitmap(1440,900,192,192,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var image = new PngBitmapEncoder();
        image.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(Path.Combine(folder, name + ".png"))) image.Save(stream);
    }
}
