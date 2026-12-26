using System.Windows;
using System.Windows.Media;
using M2MaxRemap.Services;
using Color = System.Windows.Media.Color;

namespace M2MaxRemap.UI;

public partial class TrayMenuWindow : Window
{
    private readonly App _app;

    public TrayMenuWindow(App app)
    {
        InitializeComponent();
        _app = app;
    }

    public void ShowMenu()
    {
        RefreshItems();
        UpdateLayout();

        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth - 12;
        Top = workArea.Bottom - ActualHeight - 12;

        Show();
        Activate();
    }

    private void RefreshItems()
    {
        RemapDotBrush.Color = _app.Config.RemappingEnabled
            ? Color.FromRgb(22, 163, 74)
            : Color.FromRgb(156, 163, 175);

        ProfilesList.ItemsSource = _app.Config.Profiles
            .Where(p => !p.IsAppSpecific)
            .Select(p =>
            {
                bool active = p.Id == _app.Config.ActiveManualProfileId;
                return new
                {
                    p.Id,
                    p.Name,
                    Bg = new SolidColorBrush(active ? Color.FromRgb(255, 243, 237) : Colors.Transparent),
                    Dot = new SolidColorBrush(active ? Color.FromRgb(217, 83, 30) : Color.FromRgb(209, 213, 219)),
                    Fg = new SolidColorBrush(active ? Color.FromRgb(194, 65, 12) : Color.FromRgb(55, 65, 81)),
                    Weight = active ? FontWeights.SemiBold : FontWeights.Normal
                };
            })
            .ToList();
    }

    private void OpenApp_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _app.ShowMainWindow();
    }

    private void ToggleRemap_Click(object sender, RoutedEventArgs e)
    {
        _app.Config.RemappingEnabled = !_app.Config.RemappingEnabled;
        ProfileStore.Save(_app.Config);
        _app.RefreshTrayMenu();
        _app.SyncMainWindow();
        Hide();
    }

    private void SelectProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string id })
        {
            _app.Engine.SelectManualProfile(id);
            _app.SyncMainWindow();
        }
        Hide();
    }

    private void ExitApp_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _app.ExitApp();
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        Hide();
    }
}
