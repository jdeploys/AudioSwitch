using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

partial class ShortcutEditor : UserControl {
    readonly Shortcut shortcut;
    ModifierKeys pendingMods;
    Key pendingKey;

    public ShortcutEditor(Shortcut shortcut, Action back) {
        InitializeComponent();
        this.shortcut = shortcut;
        CancelShortcut.Click += delegate { back(); };
        ResetShortcut.Click += delegate {
            Preview(Shortcut.DefaultMods, Shortcut.DefaultKey);
        };
        SaveShortcut.Click += delegate {
            string error = shortcut.Save(pendingMods, pendingKey);
            if (error == null) back();
            else KeyError.Text = error;
        };
    }

    public void Begin() {
        CurrentKeys.Text = (shortcut.Active ? "현재 단축키   " : "등록 실패   ") + shortcut.Label;
        ShowCurrentShortcut();
        Dispatcher.BeginInvoke(new Action(() => {
            if (IsVisible) ShortcutPage.Focus();
        }), System.Windows.Threading.DispatcherPriority.Input);
    }

    public void CaptureKey(Key key, KeyEventArgs e) {
        if (key == Key.Enter && ShortcutPage.IsKeyboardFocused) {
            var save = SaveShortcut;
            if (save.IsEnabled) save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            e.Handled = true;
        } else if (key != Key.Tab && key != Key.Enter && key != Key.Space) {
            e.Handled = true;
            if (key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftAlt ||
                key == Key.RightAlt || key == Key.LeftShift || key == Key.RightShift) return;
            Preview(Keyboard.Modifiers, key);
        }
    }

    public void ShowCurrentShortcut() { Preview(shortcut.Mods, shortcut.KeyCode); }

    void Preview(ModifierKeys mods, Key key) {
        pendingMods = mods;
        pendingKey = key;
        bool valid = Shortcut.Valid(mods, key);
        Candidate.Text = valid ? Shortcut.Format(mods, key) : "—";
        KeyError.Text = valid ? "" : "다른 조합을 입력하세요.";
        var save = SaveShortcut;
        save.IsEnabled = valid;
        save.Opacity = valid ? 1 : 0.5;
    }

}
