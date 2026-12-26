using System.Windows;
using System.Windows.Input;
using M2MaxRemap.Models;

namespace M2MaxRemap.UI;

public partial class ShortcutRecorderWindow : Window
{
    public ButtonAction? RecordedAction { get; private set; }

    public ShortcutRecorderWindow()
    {
        InitializeComponent();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None)
        {
            return;
        }

        var mods = KeyModifiers.None;
        var kbMods = Keyboard.Modifiers;
        if (kbMods.HasFlag(ModifierKeys.Control)) mods |= KeyModifiers.Ctrl;
        if (kbMods.HasFlag(ModifierKeys.Alt)) mods |= KeyModifiers.Alt;
        if (kbMods.HasFlag(ModifierKeys.Shift)) mods |= KeyModifiers.Shift;
        if (kbMods.HasFlag(ModifierKeys.Windows)) mods |= KeyModifiers.Win;

        int vkInt = KeyInterop.VirtualKeyFromKey(key);
        if (vkInt <= 0 || vkInt > ushort.MaxValue) return;

        string label = BuildLabel(mods, key);
        RecordedAction = ButtonAction.Key(label, (ushort)vkInt, mods);
        ShortcutPreviewText.Text = label;
        SaveButton.IsEnabled = true;
    }

    private static string BuildLabel(KeyModifiers mods, Key key)
    {
        var parts = new List<string>();
        if (mods.HasFlag(KeyModifiers.Ctrl)) parts.Add("Ctrl");
        if (mods.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (mods.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (mods.HasFlag(KeyModifiers.Win)) parts.Add("Win");

        string keyName = key switch
        {
            Key.Return => "Enter",
            Key.Left => "Seta Esquerda (←)",
            Key.Right => "Seta Direita (→)",
            Key.Up => "Seta Cima (↑)",
            Key.Down => "Seta Baixo (↓)",
            Key.Space => "Espaço",
            Key.Escape => "Esc",
            Key.Back => "Backspace",
            Key.Delete => "Delete",
            _ => key.ToString()
        };

        parts.Add(keyName);
        return string.Join("+", parts);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
