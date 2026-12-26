using System.Windows;
using System.Windows.Controls;
using M2MaxRemap.Services;

namespace M2MaxRemap.UI;

public partial class SettingsWindow : Window
{
    private bool _loading = true;
    public string SelectedLanguage { get; private set; }
    public string SelectedTheme { get; private set; }

    public SettingsWindow(string currentLanguage, string currentTheme)
    {
        InitializeComponent();
        SelectedLanguage = currentLanguage;
        SelectedTheme = currentTheme;

        LanguageCombo.SelectedIndex = currentLanguage.Equals("en", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        ThemeCombo.SelectedIndex = currentTheme.ToLowerInvariant() switch
        {
            "light" => 1,
            "dark" => 2,
            _ => 0
        };

        ApplyTexts();
        _loading = false;
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (LanguageCombo.SelectedItem is ComboBoxItem { Tag: string lang })
        {
            SelectedLanguage = lang;
            ApplyTexts();
        }
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (ThemeCombo.SelectedItem is ComboBoxItem { Tag: string theme })
        {
            SelectedTheme = theme;
            ThemeService.ApplyTheme(theme);
        }
    }

    private void ApplyTexts()
    {
        bool isEn = SelectedLanguage.Equals("en", StringComparison.OrdinalIgnoreCase);
        TitleText.Text = isEn ? "Settings & About" : "Configurações e Sobre";
        LangLabel.Text = isEn ? "Language / Idioma" : "Idioma / Language";
        ThemeLabel.Text = isEn ? "Theme" : "Tema";
        ThemeAutoItem.Content = isEn ? "Automatic (Windows)" : "Automático (Windows)";
        ThemeLightItem.Content = isEn ? "Light" : "Claro";
        ThemeDarkItem.Content = isEn ? "Dark" : "Escuro";
        AboutDesc.Text = isEn
            ? "Portable C# / .NET 8 + WPF utility for the Monster Airmars M2 MAX mouse, featuring per-app auto-switching, active-tab media detection, and tray controls."
            : "Utilitário portátil em C# / .NET 8 + WPF para o mouse Monster Airmars M2 MAX, com troca automática por app, detecção de vídeo na aba ativa e controle pela bandeja.";
        DoneBtn.Content = isEn ? "Done" : "Fechar";
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
