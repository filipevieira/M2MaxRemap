using System.Text.Json.Serialization;

namespace M2MaxRemap.Models;

public enum MouseControlId
{
    MiddleClick = 1,
    BackButton = 2,
    ForwardButton = 3,
    ThumbWheelUp = 4,
    ThumbWheelDown = 5
}

public enum ActionKind
{
    Default = 0,
    Disable = 1,
    KeyCombo = 2
}

[Flags]
public enum KeyModifiers : uint
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4,
    Win = 8
}

public sealed class ButtonAction
{
    public ActionKind Kind { get; set; } = ActionKind.Default;
    public string Label { get; set; } = "Padrão";
    public KeyModifiers Modifiers { get; set; } = KeyModifiers.None;
    public ushort VirtualKey { get; set; }

    public ButtonAction Clone() => new()
    {
        Kind = Kind,
        Label = Label,
        Modifiers = Modifiers,
        VirtualKey = VirtualKey
    };

    public static ButtonAction Default(MouseControlId control) => new()
    {
        Kind = ActionKind.Default,
        Label = control is MouseControlId.ThumbWheelUp or MouseControlId.ThumbWheelDown
            ? "Scroll normal"
            : "Clique normal"
    };

    public static ButtonAction Disable() => new()
    {
        Kind = ActionKind.Disable,
        Label = "Desativar botão"
    };

    public static ButtonAction Key(string label, ushort vk, KeyModifiers modifiers = KeyModifiers.None) => new()
    {
        Kind = ActionKind.KeyCombo,
        Label = label,
        VirtualKey = vk,
        Modifiers = modifiers
    };
}

public sealed class MouseProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Novo perfil";
    public string? TargetProcess { get; set; }
    public string? TargetTitleContains { get; set; }
    public bool RequireMediaPlaying { get; set; }
    public bool IsDefault { get; set; }

    public Dictionary<MouseControlId, ButtonAction> Actions { get; set; } = CreateDefaultActions();

    [JsonIgnore]
    public bool IsAppSpecific => !string.IsNullOrWhiteSpace(TargetProcess);

    private static readonly HashSet<string> BrowserProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome.exe", "msedge.exe", "brave.exe", "firefox.exe", "opera.exe", "vivaldi.exe", "arc.exe"
    };

    private static readonly string[] StreamingSiteKeywords =
    {
        "YouTube", "Twitch", "Netflix", "Prime Video", "Disney+", "Vimeo", "Crunchyroll", "Globoplay", "Kick"
    };

    public int MatchScore(string procName, string windowTitle, bool isMediaPlaying, IReadOnlyList<string> playingMediaTitles)
    {
        if (string.IsNullOrWhiteSpace(TargetProcess)) return 0;

        bool isBrowsers = TargetProcess.Equals("browsers", StringComparison.OrdinalIgnoreCase);
        bool procMatches = isBrowsers
            ? BrowserProcesses.Contains(procName)
            : TargetProcess.Equals(procName, StringComparison.OrdinalIgnoreCase);

        if (!procMatches) return 0;

        if (RequireMediaPlaying)
        {
            if (isBrowsers)
            {
                if (string.IsNullOrWhiteSpace(windowTitle))
                    return 0;

                bool matchesMediaTitle = isMediaPlaying && playingMediaTitles.Any(t =>
                    t.Length >= 3 && windowTitle.Contains(t, StringComparison.OrdinalIgnoreCase));

                bool matchesStreamingSite = StreamingSiteKeywords.Any(site =>
                    windowTitle.Contains(site, StringComparison.OrdinalIgnoreCase));

                if (!matchesMediaTitle && !matchesStreamingSite)
                    return 0;
            }
            else if (!isMediaPlaying)
            {
                return 0;
            }
        }

        int score = isBrowsers ? 10 : 20;

        if (!string.IsNullOrWhiteSpace(TargetTitleContains))
        {
            var keywords = TargetTitleContains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            bool titleHit = keywords.Any(k => windowTitle.Contains(k, StringComparison.OrdinalIgnoreCase));
            if (!titleHit) return 0;
            score += 30;
        }

        if (RequireMediaPlaying)
            score += 15;

        return score;
    }

    public static Dictionary<MouseControlId, ButtonAction> CreateDefaultActions() => new()
    {
        [MouseControlId.MiddleClick] = ButtonAction.Default(MouseControlId.MiddleClick),
        [MouseControlId.BackButton] = ButtonAction.Default(MouseControlId.BackButton),
        [MouseControlId.ForwardButton] = ButtonAction.Default(MouseControlId.ForwardButton),
        [MouseControlId.ThumbWheelUp] = ButtonAction.Default(MouseControlId.ThumbWheelUp),
        [MouseControlId.ThumbWheelDown] = ButtonAction.Default(MouseControlId.ThumbWheelDown),
    };

    public ButtonAction GetAction(MouseControlId id)
    {
        if (Actions.TryGetValue(id, out var action))
            return action;
        return ButtonAction.Default(id);
    }
}

public sealed class AppConfig
{
    public bool RemappingEnabled { get; set; } = true;
    public string ActiveManualProfileId { get; set; } = "perfil-1";
    public bool AutoSwitchByApp { get; set; } = true;
    public string Language { get; set; } = "pt-BR";
    public string ThemeMode { get; set; } = "auto";
    public List<MouseProfile> Profiles { get; set; } = new();

    public static AppConfig CreateInitial()
    {
        var perfil1 = new MouseProfile
        {
            Id = "perfil-1",
            Name = "Automático (Padrão)",
            IsDefault = true,
            Actions = MouseProfile.CreateDefaultActions()
        };

        var perfil2 = new MouseProfile
        {
            Id = "perfil-2",
            Name = "Perfil 2 (Vídeo)",
            IsDefault = false,
            Actions = new Dictionary<MouseControlId, ButtonAction>
            {
                [MouseControlId.MiddleClick] = ButtonAction.Key("Espaço (Play/Pause)", 0x20),
                [MouseControlId.BackButton] = ButtonAction.Key("Seta Esquerda (←)", 0x25),
                [MouseControlId.ForwardButton] = ButtonAction.Key("Seta Direita (→)", 0x27),
            }
        };

        var explorer = new MouseProfile
        {
            Id = "app-explorer",
            Name = "explorer",
            TargetProcess = "explorer.exe",
            IsDefault = false,
            Actions = new Dictionary<MouseControlId, ButtonAction>
            {
                [MouseControlId.MiddleClick] = ButtonAction.Default(MouseControlId.MiddleClick),
                [MouseControlId.BackButton] = ButtonAction.Key("Alt+Seta Esquerda (Voltar pasta)", 0x25, KeyModifiers.Alt),
                [MouseControlId.ForwardButton] = ButtonAction.Key("Alt+Seta Direita (Avançar pasta)", 0x27, KeyModifiers.Alt),
            }
        };

        var streaming = new MouseProfile
        {
            Id = "stream-01",
            Name = "Streaming (Navegadores)",
            TargetProcess = "browsers",
            RequireMediaPlaying = true,
            IsDefault = false,
            Actions = new Dictionary<MouseControlId, ButtonAction>
            {
                [MouseControlId.MiddleClick] = ButtonAction.Key("Espaço (Play/Pause)", 0x20),
                [MouseControlId.BackButton] = ButtonAction.Key("Seta Esquerda (←)", 0x25),
                [MouseControlId.ForwardButton] = ButtonAction.Key("Seta Direita (→)", 0x27),
            }
        };

        return new AppConfig
        {
            RemappingEnabled = true,
            ActiveManualProfileId = perfil1.Id,
            AutoSwitchByApp = true,
            Profiles = new List<MouseProfile> { perfil1, perfil2, explorer, streaming }
        };
    }
}

public static class PresetActions
{
    public static List<ButtonAction> GetPresets(MouseControlId control) => new()
    {
        ButtonAction.Default(control),
        ButtonAction.Key("Enter", 0x0D),
        ButtonAction.Key("Seta Esquerda (←)", 0x25),
        ButtonAction.Key("Seta Direita (→)", 0x27),
        ButtonAction.Key("Espaço (Play/Pause)", 0x20),
        ButtonAction.Key("Esc", 0x1B),
        ButtonAction.Key("Delete", 0x2E),
        ButtonAction.Key("Ctrl+C", 0x43, KeyModifiers.Ctrl),
        ButtonAction.Key("Ctrl+V", 0x56, KeyModifiers.Ctrl),
        ButtonAction.Key("Ctrl+Z", 0x5A, KeyModifiers.Ctrl),
        ButtonAction.Key("Ctrl+Y", 0x59, KeyModifiers.Ctrl),
        ButtonAction.Key("Ctrl+Tab", 0x09, KeyModifiers.Ctrl),
        ButtonAction.Key("Ctrl+Shift+Tab", 0x09, KeyModifiers.Ctrl | KeyModifiers.Shift),
        ButtonAction.Key("Alt+Tab", 0x09, KeyModifiers.Alt),
        ButtonAction.Key("Alt+Seta Cima (Subir pasta)", 0x26, KeyModifiers.Alt),
        ButtonAction.Key("Alt+Seta Esquerda (Voltar pasta)", 0x25, KeyModifiers.Alt),
        ButtonAction.Key("Alt+Seta Direita (Avançar pasta)", 0x27, KeyModifiers.Alt),
        ButtonAction.Key("Volume +", 0xAF),
        ButtonAction.Key("Volume -", 0xAE),
        ButtonAction.Key("Mudo", 0xAD),
        ButtonAction.Disable()
    };
}
