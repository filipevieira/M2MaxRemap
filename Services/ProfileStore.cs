using System.IO;
using System.Text.Json;
using M2MaxRemap.Models;

namespace M2MaxRemap.Services;

public static class ProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string ConfigPath =>
        Path.Combine(AppContext.BaseDirectory, "profiles.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
                if (cfg is { Profiles.Count: > 0 })
                {
                    // Ensure all profiles have all 5 control keys populated
                    foreach (var p in cfg.Profiles)
                    {
                        foreach (MouseControlId id in Enum.GetValues<MouseControlId>())
                        {
                            if (!p.Actions.ContainsKey(id))
                                p.Actions[id] = ButtonAction.Default(id);
                        }
                    }
                    return cfg;
                }
            }
        }
        catch
        {
            // Fallback to default config if file is corrupted
        }

        var initial = AppConfig.CreateInitial();
        Save(initial);
        return initial;
    }

    public static void Save(AppConfig config)
    {
        string json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }
}
