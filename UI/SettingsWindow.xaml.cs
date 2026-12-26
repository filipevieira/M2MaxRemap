using System.Windows;
using System.Windows.Controls;

namespace M2MaxRemap.UI;

public partial class SettingsWindow : Window
{
    private bool _loading = true;
    public string SelectedLanguage { get; private set; }

    public SettingsWindow(string currentLanguage)
    {
        InitializeComponent();
        SelectedLanguage = currentLanguage;
        LanguageCombo.SelectedIndex = currentLanguage.Equals("en", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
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

    private void ApplyTexts()
    {
        bool isEn = SelectedLanguage.Equals("en", StringComparison.OrdinalIgnoreCase);
        TitleText.Text = isEn ? "Settings & About" : "Configurações e Sobre";
        LangLabel.Text = isEn ? "Language / Idioma" : "Idioma / Language";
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
