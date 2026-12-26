using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using M2MaxRemap.Models;

namespace M2MaxRemap.UI;

public partial class AddProfileWindow : Window
{
    private const string AnyBrowserLabel = "Qualquer navegador (Chrome, Edge, Brave, Firefox)";
    private readonly MouseProfile? _editingProfile;

    public MouseProfile? CreatedProfile { get; private set; }

    public AddProfileWindow(MouseProfile? existingProfile = null)
    {
        InitializeComponent();
        _editingProfile = existingProfile;
        LoadRunningApps();

        if (_editingProfile is not null)
        {
            HeaderTitleText.Text = "Editar perfil";
            SaveProfileBtn.Content = "Salvar";
            ProfileNameBox.Text = _editingProfile.Name;

            if (_editingProfile.IsAppSpecific)
            {
                AppRadio.IsChecked = true;
                RunningAppsCombo.Text = _editingProfile.TargetProcess!.Equals("browsers", StringComparison.OrdinalIgnoreCase)
                    ? AnyBrowserLabel
                    : _editingProfile.TargetProcess;
                TitleFilterBox.Text = _editingProfile.TargetTitleContains ?? "";
                RequireMediaCheckBox.IsChecked = _editingProfile.RequireMediaPlaying;
            }
            else
            {
                ManualRadio.IsChecked = true;
            }
        }
    }

    private void LoadRunningApps()
    {
        var procs = Process.GetProcesses()
            .Where(p => p.MainWindowHandle != IntPtr.Zero)
            .Select(p =>
            {
                try { return p.ProcessName + ".exe"; }
                catch { return null; }
            })
            .Where(n => !string.IsNullOrWhiteSpace(n) &&
                        !n.Equals("M2MaxRemap.exe", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n)
            .ToList();

        procs.Insert(0, AnyBrowserLabel);
        RunningAppsCombo.ItemsSource = procs!;
        RunningAppsCombo.SelectedIndex = 0;
    }

    private void Mode_Changed(object sender, RoutedEventArgs e)
    {
        if (AppSelectorPanel is null) return;
        bool isApp = AppRadio.IsChecked == true;
        AppSelectorPanel.Visibility = isApp ? Visibility.Visible : Visibility.Collapsed;

        if (isApp && !string.IsNullOrWhiteSpace(RunningAppsCombo.Text) && _editingProfile is null)
        {
            ProfileNameBox.Text = RunningAppsCombo.Text == AnyBrowserLabel
                ? "Navegadores (Streaming)"
                : RunningAppsCombo.Text.Replace(".exe", "", StringComparison.OrdinalIgnoreCase);
        }
    }

    private void RunningAppsCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AppRadio.IsChecked == true && RunningAppsCombo.SelectedItem is string exe && _editingProfile is null)
        {
            ProfileNameBox.Text = exe == AnyBrowserLabel
                ? "Navegadores (Streaming)"
                : exe.Replace(".exe", "", StringComparison.OrdinalIgnoreCase);
        }
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        string name = ProfileNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            System.Windows.MessageBox.Show("Informe um nome para o perfil.", "M2MaxRemap");
            return;
        }

        string? targetProc = null;
        string? titleContains = null;
        bool requireMedia = false;

        if (AppRadio.IsChecked == true)
        {
            string raw = RunningAppsCombo.Text.Trim();
            if (string.IsNullOrWhiteSpace(raw))
            {
                System.Windows.MessageBox.Show("Informe o nome do executável (ex.: chrome.exe).", "M2MaxRemap");
                return;
            }

            if (raw == AnyBrowserLabel)
            {
                targetProc = "browsers";
            }
            else
            {
                targetProc = raw.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? raw : raw + ".exe";
            }

            titleContains = string.IsNullOrWhiteSpace(TitleFilterBox.Text) ? null : TitleFilterBox.Text.Trim();
            requireMedia = RequireMediaCheckBox.IsChecked == true;
        }

        if (_editingProfile is not null)
        {
            _editingProfile.Name = name;
            _editingProfile.TargetProcess = targetProc;
            _editingProfile.TargetTitleContains = titleContains;
            _editingProfile.RequireMediaPlaying = requireMedia;
            CreatedProfile = _editingProfile;
        }
        else
        {
            CreatedProfile = new MouseProfile
            {
                Name = name,
                TargetProcess = targetProc,
                TargetTitleContains = titleContains,
                RequireMediaPlaying = requireMedia,
                IsDefault = false,
                Actions = MouseProfile.CreateDefaultActions()
            };
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
