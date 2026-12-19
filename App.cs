using System;
using System.Threading;
using System.Windows.Forms;

static class App {
    [STAThread]
    static void Main() {
        bool first;
        using (var instance = new Mutex(true, @"Local\Tools.AudioSwitch", out first)) {
            if (!first) return;
            NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            try {
                using (var tray = new Tray()) Application.Run();
            } catch (Exception e) {
                MessageBox.Show(e.Message, "AudioSwitch");
            }
        }
    }
}
