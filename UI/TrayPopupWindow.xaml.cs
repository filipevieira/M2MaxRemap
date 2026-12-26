using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace M2MaxRemap.UI;

public partial class TrayPopupWindow : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _hideTimer;

    public TrayPopupWindow(App app)
    {
        InitializeComponent();
        _app = app;
        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            Hide();
        };
    }

    public void ShowAndRefresh()
    {
        RefreshItems();
        UpdatePosition();

        if (!IsVisible)
            Show();

        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void RefreshItems()
    {
        bool dark = M2MaxRemap.Services.ThemeService.IsCurrentlyDark;
        var items = _app.Config.Profiles
            .Where(p => !p.IsAppSpecific)
            .Select(p =>
            {
                bool active = p.Id == _app.Config.ActiveManualProfileId;
                return new
                {
                    p.Id,
                    p.Name,
                    Background = new SolidColorBrush(active
                        ? (dark ? System.Windows.Media.Color.FromRgb(58, 34, 24) : System.Windows.Media.Color.FromRgb(255, 243, 237))
                        : (dark ? System.Windows.Media.Color.FromRgb(36, 40, 50) : System.Windows.Media.Color.FromRgb(249, 250, 251))),
                    Foreground = new SolidColorBrush(active
                        ? (dark ? System.Windows.Media.Color.FromRgb(251, 146, 60) : System.Windows.Media.Color.FromRgb(194, 65, 12))
                        : (dark ? System.Windows.Media.Color.FromRgb(229, 231, 235) : System.Windows.Media.Color.FromRgb(55, 65, 81))),
                    DotBrush = new SolidColorBrush(active
                        ? System.Windows.Media.Color.FromRgb(217, 83, 30)
                        : (dark ? System.Windows.Media.Color.FromRgb(75, 85, 99) : System.Windows.Media.Color.FromRgb(209, 213, 219))),
                    FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal
                };
            })
            .ToList();

        ProfilesList.ItemsSource = items;
    }

    private void UpdatePosition()
    {
        var workArea = SystemParameters.WorkArea;
        UpdateLayout();
        Left = workArea.Right - ActualWidth - 12;
        Top = workArea.Bottom - ActualHeight - 12;
    }

    private void Window_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        int dir = e.Delta > 0 ? -1 : 1;
        _app.Engine.CycleManualProfile(dir);
        RefreshItems();
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void ProfileItem_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border { Tag: string id })
        {
            _app.Engine.SelectManualProfile(id);
            RefreshItems();
            _hideTimer.Stop();
            _hideTimer.Start();
        }
    }

    private void Window_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _hideTimer.Stop();
    }

    private void Window_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _hideTimer.Start();
    }
}
