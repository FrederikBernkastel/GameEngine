using System.Text.Json;

namespace Engine.Editor;

public static class SettingsManager
{
    private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "editor_settings.json");

    public static EditorSettings Current { get; private set; } = new();

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                Current = JsonSerializer.Deserialize<EditorSettings>(json) ?? new EditorSettings();
                Logger.Info("Settings loaded from disk.");
            }
            else
            {
                Current = new EditorSettings();
                Logger.Info("Default settings created.");
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to load settings: {ex.Message}");
            Current = new EditorSettings();
        }
    }

    public static void Save()
    {
        try
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(Current, options);
            File.WriteAllText(FilePath, json);
            Logger.Info("Settings saved successfully.");
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to save settings: {ex.Message}");
        }
    }
}
