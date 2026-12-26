namespace M2MaxRemap.Localization;

public static class Strings
{
    public static string CurrentLanguage { get; set; } = "pt-BR";
    private static bool IsEn => CurrentLanguage.Equals("en", StringComparison.OrdinalIgnoreCase);

    public static string PortableBadge => IsEn ? "v1.1.0-beta.1 • Portable" : "v1.1.0-beta.1 • Portátil";
    public static string HeaderTitle => IsEn ? "Remap mouse buttons" : "Remapear botões do mouse";
    public static string HeaderSubtitle => IsEn
        ? "Customize middle and side buttons (Back / Forward) — with tray profiles or automatic per-app rules."
        : "Personalize os botões do meio e laterais (Voltar / Avançar) — com perfis na bandeja ou automáticos por app.";
    public static string RemappingActive => IsEn ? "Remapping active" : "Remapeamento ativo";
    public static string AddProfileButton => IsEn ? "+ New profile / app" : "+ Novo perfil / app";
    public static string SaveProfileButton => IsEn ? "Save profile" : "Salvar perfil";
    public static string SavedProfileToast => IsEn ? "✓ Saved!" : "✓ Salvo!";
    public static string EditProfileButton => IsEn ? "Edit profile" : "Editar perfil";
    public static string DeleteProfileButton => IsEn ? "Delete profile" : "Excluir perfil";
    public static string RecordButton => IsEn ? "Record" : "Gravar";
    public static string ResetAllButton => IsEn ? "Reset all" : "Resetar tudo";
    public static string ResetConfirmTitle => IsEn ? "Reset settings" : "Resetar configurações";
    public static string ResetConfirmMessage => IsEn
        ? "Reset all profiles and shortcuts back to the initial defaults?"
        : "Deseja resetar todos os perfis e atalhos para o padrão inicial?";
    public static string ResetConfirmAction => IsEn ? "Yes, reset" : "Sim, resetar";
    public static string StartWithWindows => IsEn ? "Start with Windows" : "Iniciar com o Windows";
    public static string StartWithWindowsDesc => IsEn
        ? "Launches minimized in the system tray on sign-in"
        : "Abre minimizado na bandeja ao entrar na conta";
    public static string AutoSwitchApp => IsEn ? "Auto-switch by app" : "Troca automática por aplicativo";
    public static string AutoSwitchAppDesc => IsEn
        ? "Uses per-.exe / browser profiles when focused"
        : "Usa perfis por .exe / navegador quando em foco";
    public static string LiveTestIdle => IsEn
        ? "Press a button (1, 2, 3, Copy or Paste) to test"
        : "Pressione um botão (1, 2, 3, Copy ou Paste) para testar";
    public static string FooterNote => IsEn
        ? "ℹ Windows does not allow remapping buttons in apps running as Administrator. Copy/Paste buttons on M2 MAX are hardware-fixed and light up when pressed. Closing this window keeps the app in the tray."
        : "ℹ O Windows não permite remapear botões em janelas executadas como Administrador. Os botões Copy/Paste do M2 MAX são fixos em hardware e acendem na ilustração ao serem pressionados. Fechar esta janela mantém o app ativo na bandeja.";
}
