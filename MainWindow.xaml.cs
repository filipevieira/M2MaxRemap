using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using M2MaxRemap.Localization;
using M2MaxRemap.Models;
using M2MaxRemap.Services;
using M2MaxRemap.UI;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace M2MaxRemap;

public partial class MainWindow : Window
{
    private readonly App _app;
    private string _selectedProfileId;
    private bool _isLoadingUi;
    private readonly DispatcherTimer _flashTimer;
    private readonly DispatcherTimer _liveStatusTimer;

    public MainWindow(App app)
    {
        InitializeComponent();
        _app = app;
        _selectedProfileId = _app.Config.ActiveManualProfileId;

        _flashTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        _flashTimer.Tick += (_, _) =>
        {
            _flashTimer.Stop();
            ResetVisualHighlights();
        };

        _liveStatusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _liveStatusTimer.Tick += (_, _) =>
        {
            if (!IsVisible) return;
            var (proc, active) = _app.Engine.ResolveCurrentProfile();
            LiveStatusText.Text = $"Em uso: {proc} → {active.Name}";
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) _liveStatusTimer.Start();
            else _liveStatusTimer.Stop();
        };

        _app.Engine.ControlTriggered += OnControlTriggered;
        _app.Engine.CopyPasteTriggered += OnCopyPasteTriggered;
        _app.Engine.ActiveProfileEvaluated += OnActiveProfileEvaluated;
        _app.Engine.ManualProfileChanged += p => Dispatcher.Invoke(() =>
        {
            _selectedProfileId = p.Id;
            SyncFromConfig();
        });
        ThemeService.ThemeChanged += dark => Dispatcher.BeginInvoke(() =>
        {
            WireframeImage.Source = ThemeService.GetWireframeImage(dark);
            RenderProfileTabs();
        });

        WireframeImage.Source = ThemeService.GetWireframeImage(ThemeService.IsCurrentlyDark);
        SyncFromConfig();
    }

    public void SyncFromConfig()
    {
        _isLoadingUi = true;
        try
        {
            Strings.CurrentLanguage = _app.Config.Language;
            ApplyLanguage();

            RemapEnabledToggle.IsChecked = _app.Config.RemappingEnabled;
            AutoSwitchToggle.IsChecked = _app.Config.AutoSwitchByApp;
            StartupToggle.IsChecked = StartupService.IsEnabled();

            if (!_app.Config.Profiles.Any(p => p.Id == _selectedProfileId))
                _selectedProfileId = _app.Config.Profiles[0].Id;

            RenderProfileTabs();
            RenderSelectedProfile();

            var (proc, active) = _app.Engine.ResolveCurrentProfile();
            LiveStatusText.Text = $"Em uso: {proc} → {active.Name}";
        }
        finally
        {
            _isLoadingUi = false;
        }
    }

    private void ApplyLanguage()
    {
        VersionBadgeText.Text = Strings.PortableBadge;
        HeaderTitleText.Text = Strings.HeaderTitle;
        HeaderSubtitleText.Text = Strings.HeaderSubtitle;
        RemapActiveLabel.Text = Strings.RemappingActive;
        AddProfileBtnText.Text = Strings.AddProfileButton;
        SaveProfileButton.Content = Strings.SaveProfileButton;
        EditProfileButton.Content = Strings.EditProfileButton;
        DeleteProfileButton.Content = Strings.DeleteProfileButton;
        StartupLabel.Text = Strings.StartWithWindows;
        StartupDescLabel.Text = Strings.StartWithWindowsDesc;
        AutoSwitchLabel.Text = Strings.AutoSwitchApp;
        AutoSwitchDescLabel.Text = Strings.AutoSwitchAppDesc;
        ResetAllButton.Content = Strings.ResetAllButton;
        FooterNoteLabel.Text = Strings.FooterNote;
    }

    private void RenderProfileTabs()
    {
        bool dark = ThemeService.IsCurrentlyDark;
        var tabs = _app.Config.Profiles.Select(p =>
        {
            bool selected = p.Id == _selectedProfileId;
            return new
            {
                p.Id,
                p.Name,
                Icon = p.IsAppSpecific ? "App:" : "•",
                TabBackground = new SolidColorBrush(selected
                    ? (dark ? Color.FromRgb(58, 34, 24) : Color.FromRgb(255, 243, 237))
                    : (dark ? Color.FromRgb(28, 31, 38) : Color.FromRgb(255, 255, 255))),
                TabBorder = new SolidColorBrush(selected
                    ? Color.FromRgb(217, 83, 30)
                    : (dark ? Color.FromRgb(59, 66, 82) : Color.FromRgb(209, 213, 219))),
                TabForeground = new SolidColorBrush(selected
                    ? (dark ? Color.FromRgb(251, 146, 60) : Color.FromRgb(194, 65, 12))
                    : (dark ? Color.FromRgb(229, 231, 235) : Color.FromRgb(55, 65, 81))),
                TabFontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal
            };
        }).ToList();

        ProfileTabsControl.ItemsSource = tabs;
    }

    private void RenderSelectedProfile()
    {
        var profile = _app.Config.Profiles.First(p => p.Id == _selectedProfileId);

        SelectedProfileTitle.Text = profile.Name;
        if (profile.IsAppSpecific)
        {
            string targetDesc = profile.TargetProcess!.Equals("browsers", StringComparison.OrdinalIgnoreCase)
                ? "qualquer navegador"
                : profile.TargetProcess;
            var extras = new List<string>();
            if (!string.IsNullOrWhiteSpace(profile.TargetTitleContains))
                extras.Add($"título: \"{profile.TargetTitleContains}\"");
            if (profile.RequireMediaPlaying)
                extras.Add("somente com mídia tocando");

            SelectedProfileSubtitle.Text = extras.Count > 0
                ? $"Ativo em {targetDesc} ({string.Join(" • ", extras)})"
                : $"Ativo automaticamente quando {targetDesc} estiver em foco";
        }
        else
        {
            SelectedProfileSubtitle.Text = "Perfil manual — alterne rápido clicando ou rolando no ícone perto do relógio";
        }

        DeleteProfileButton.Visibility = profile.IsDefault ? Visibility.Collapsed : Visibility.Visible;

        var rows = new List<ControlRowViewModel>
        {
            BuildRow(profile, MouseControlId.MiddleClick, "1", "Botão do meio", "Clique na roda principal (Roller)"),
            BuildRow(profile, MouseControlId.BackButton, "2", "Botão Voltar", "Botão inferior traseiro (XButton1)"),
            BuildRow(profile, MouseControlId.ForwardButton, "3", "Botão Avançar", "Botão inferior dianteiro (XButton2)")
        };

        ControlsList.ItemsSource = rows;
    }

    private static ControlRowViewModel BuildRow(MouseProfile profile, MouseControlId id, string num, string title, string subtitle)
    {
        var options = PresetActions.GetPresets(id);
        var current = profile.GetAction(id);

        int idx = options.FindIndex(o =>
            o.Kind == current.Kind &&
            o.VirtualKey == current.VirtualKey &&
            o.Modifiers == current.Modifiers);

        if (idx < 0)
        {
            options.Insert(1, current.Clone());
            idx = 1;
        }

        return new ControlRowViewModel
        {
            ControlId = id,
            Number = num,
            Title = title,
            Subtitle = subtitle,
            Options = options,
            SelectedIndex = idx
        };
    }

    private void ProfileTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string id })
        {
            _selectedProfileId = id;
            var profile = _app.Config.Profiles.FirstOrDefault(p => p.Id == id);
            if (profile is { IsAppSpecific: false })
            {
                _app.Engine.SelectManualProfile(id);
            }
            SyncFromConfig();
        }
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new AddProfileWindow { Owner = this };
        if (dlg.ShowDialog() == true && dlg.CreatedProfile is not null)
        {
            _app.Config.Profiles.Add(dlg.CreatedProfile);
            _selectedProfileId = dlg.CreatedProfile.Id;
            if (!dlg.CreatedProfile.IsAppSpecific)
                _app.Config.ActiveManualProfileId = dlg.CreatedProfile.Id;

            ProfileStore.Save(_app.Config);
            _app.RefreshTrayMenu();
            SyncFromConfig();
        }
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        ProfileStore.Save(_app.Config);
        _app.RefreshTrayMenu();
        SaveProfileButton.Content = Strings.SavedProfileToast;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            SaveProfileButton.Content = Strings.SaveProfileButton;
        };
        t.Start();
    }

    private void EditProfile_Click(object sender, RoutedEventArgs e)
    {
        EditProfileById(_selectedProfileId);
    }

    private void EditProfileTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.MenuItem { Tag: string id })
            EditProfileById(id);
    }

    private void EditProfileById(string profileId)
    {
        var profile = _app.Config.Profiles.FirstOrDefault(p => p.Id == profileId);
        if (profile is null) return;

        var dlg = new AddProfileWindow(profile) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            ProfileStore.Save(_app.Config);
            _app.RefreshTrayMenu();
            SyncFromConfig();
        }
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        DeleteProfileById(_selectedProfileId);
    }

    private void DeleteProfileTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.MenuItem { Tag: string id })
            DeleteProfileById(id);
    }

    private void DeleteProfileById(string profileId)
    {
        var profile = _app.Config.Profiles.FirstOrDefault(p => p.Id == profileId);
        if (profile is null || profile.IsDefault) return;

        _app.Config.Profiles.Remove(profile);
        _selectedProfileId = _app.Config.Profiles[0].Id;
        if (_app.Config.ActiveManualProfileId == profile.Id)
            _app.Config.ActiveManualProfileId = _app.Config.Profiles[0].Id;

        ProfileStore.Save(_app.Config);
        _app.RefreshTrayMenu();
        SyncFromConfig();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SettingsWindow(_app.Config.Language, _app.Config.ThemeMode) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            bool changed = false;
            if (dlg.SelectedLanguage != _app.Config.Language)
            {
                _app.Config.Language = dlg.SelectedLanguage;
                changed = true;
            }
            if (dlg.SelectedTheme != _app.Config.ThemeMode)
            {
                _app.Config.ThemeMode = dlg.SelectedTheme;
                ThemeService.ApplyTheme(dlg.SelectedTheme);
                changed = true;
            }
            if (changed)
            {
                ProfileStore.Save(_app.Config);
                SyncFromConfig();
            }
        }
    }

    private void ActionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || _app is null) return;
        if (sender is System.Windows.Controls.ComboBox { Tag: MouseControlId id, SelectedItem: ButtonAction action })
        {
            var profile = _app.Config.Profiles.FirstOrDefault(p => p.Id == _selectedProfileId);
            if (profile is null) return;

            profile.Actions[id] = action.Clone();
            ProfileStore.Save(_app.Config);
        }
    }

    private void RecordShortcut_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: MouseControlId id }) return;

        _app.Engine.IsRecordingShortcut = true;
        try
        {
            var dlg = new ShortcutRecorderWindow { Owner = this };
            if (dlg.ShowDialog() == true && dlg.RecordedAction is not null)
            {
                var profile = _app.Config.Profiles.FirstOrDefault(p => p.Id == _selectedProfileId);
                if (profile is null) return;

                profile.Actions[id] = dlg.RecordedAction;
                ProfileStore.Save(_app.Config);
                SyncFromConfig();
            }
        }
        finally
        {
            _app.Engine.IsRecordingShortcut = false;
        }
    }

    private void RemapEnabled_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || _app is null) return;
        _app.Config.RemappingEnabled = RemapEnabledToggle.IsChecked == true;
        ProfileStore.Save(_app.Config);
        _app.RefreshTrayMenu();
    }

    private void Startup_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || _app is null) return;
        StartupService.SetEnabled(StartupToggle.IsChecked == true);
    }

    private void AutoSwitch_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || _app is null) return;
        _app.Config.AutoSwitchByApp = AutoSwitchToggle.IsChecked == true;
        ProfileStore.Save(_app.Config);
    }

    private void ResetAll_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ConfirmDialogWindow(
            Strings.ResetConfirmTitle,
            Strings.ResetConfirmMessage,
            Strings.ResetConfirmAction)
        {
            Owner = this
        };

        if (dlg.ShowDialog() != true) return;

        var fresh = AppConfig.CreateInitial();
        _app.Config.RemappingEnabled = fresh.RemappingEnabled;
        _app.Config.ActiveManualProfileId = fresh.ActiveManualProfileId;
        _app.Config.AutoSwitchByApp = fresh.AutoSwitchByApp;
        _app.Config.Profiles.Clear();
        _app.Config.Profiles.AddRange(fresh.Profiles);

        ProfileStore.Save(_app.Config);
        _selectedProfileId = _app.Config.ActiveManualProfileId;
        _app.RefreshTrayMenu();
        SyncFromConfig();
    }

    private void OnControlTriggered(MouseControlId id, string profileName, string actionLabel)
    {
        Dispatcher.BeginInvoke(() =>
        {
            ResetVisualHighlights();
            var activeStroke = new SolidColorBrush(Color.FromRgb(234, 88, 12));
            var activeFill = new SolidColorBrush(Color.FromArgb(120, 234, 88, 12));

            switch (id)
            {
                case MouseControlId.MiddleClick:
                    VisualCtrl1.Stroke = activeStroke;
                    VisualCtrl1.Fill = activeFill;
                    LiveTestLabel.Text = $"1 — Meio → {actionLabel} [{profileName}]";
                    break;
                case MouseControlId.BackButton:
                    VisualCtrl2.Stroke = activeStroke;
                    VisualCtrl2.Fill = activeFill;
                    LiveTestLabel.Text = $"2 — Voltar → {actionLabel} [{profileName}]";
                    break;
                case MouseControlId.ForwardButton:
                    VisualCtrl3.Stroke = activeStroke;
                    VisualCtrl3.Fill = activeFill;
                    LiveTestLabel.Text = $"3 — Avançar → {actionLabel} [{profileName}]";
                    break;
            }

            LiveTestLabel.Foreground = new SolidColorBrush(Color.FromRgb(194, 65, 12));
            _flashTimer.Stop();
            _flashTimer.Start();
        });
    }

    private void OnCopyPasteTriggered(bool isCopy)
    {
        Dispatcher.BeginInvoke(() =>
        {
            ResetVisualHighlights();
            if (isCopy)
            {
                VisualCopyBadge.Background = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                VisualCopySpot.Stroke = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                VisualCopySpot.Fill = new SolidColorBrush(Color.FromArgb(120, 22, 163, 74));
                LiveTestLabel.Text = "Detectado: Botão Copy (Ctrl+C fixo do M2 MAX)";
            }
            else
            {
                VisualPasteBadge.Background = new SolidColorBrush(Color.FromRgb(37, 99, 235));
                VisualPasteSpot.Stroke = new SolidColorBrush(Color.FromRgb(37, 99, 235));
                VisualPasteSpot.Fill = new SolidColorBrush(Color.FromArgb(120, 37, 99, 235));
                LiveTestLabel.Text = "Detectado: Botão Paste (Ctrl+V fixo do M2 MAX)";
            }
            LiveTestLabel.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
            _flashTimer.Stop();
            _flashTimer.Start();
        });
    }

    private void OnActiveProfileEvaluated(string proc, MouseProfile profile)
    {
        Dispatcher.BeginInvoke(() =>
        {
            LiveStatusText.Text = $"Em uso: {proc} → {profile.Name}";
        });
    }

    private void ResetVisualHighlights()
    {
        var copyPasteBg = new SolidColorBrush(Color.FromRgb(55, 65, 81));

        VisualCtrl1.Stroke = System.Windows.Media.Brushes.Transparent;
        VisualCtrl1.Fill = System.Windows.Media.Brushes.Transparent;
        VisualCtrl2.Stroke = System.Windows.Media.Brushes.Transparent;
        VisualCtrl2.Fill = System.Windows.Media.Brushes.Transparent;
        VisualCtrl3.Stroke = System.Windows.Media.Brushes.Transparent;
        VisualCtrl3.Fill = System.Windows.Media.Brushes.Transparent;
        VisualCopySpot.Stroke = System.Windows.Media.Brushes.Transparent;
        VisualCopySpot.Fill = System.Windows.Media.Brushes.Transparent;
        VisualPasteSpot.Stroke = System.Windows.Media.Brushes.Transparent;
        VisualPasteSpot.Fill = System.Windows.Media.Brushes.Transparent;
        VisualCopyBadge.Background = copyPasteBg;
        VisualPasteBadge.Background = copyPasteBg;
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeWindow_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseWindow_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        // Keep running in system tray
        e.Cancel = true;
        Hide();
    }
}

public sealed class ControlRowViewModel
{
    public MouseControlId ControlId { get; set; }
    public string Number { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public List<ButtonAction> Options { get; set; } = new();
    public int SelectedIndex { get; set; }
}
