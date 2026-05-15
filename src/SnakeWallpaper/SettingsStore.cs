using System.Drawing;
using System.Text.Json;

namespace SnakeWallpaper;

internal sealed class AppSettings
{
    public int Fps { get; set; } = 12;
    public int MaxFps { get; set; } = 24;
    public double FpsStepPerFood { get; set; } = 0.18;
    public int AutoTurnChancePercent { get; set; } = 12;
    public int AutoTurnCooldownTicks { get; set; } = 5;
    public int CellSize { get; set; } = 18;
    public bool PauseWhenFullscreenApp { get; set; } = true;
    public string BackgroundColorHex { get; set; } = "#0B1220";
    public string GridColorHex { get; set; } = "#111A2E";
    public string SnakeColorHex { get; set; } = "#2BC866";
    public string HeadColorHex { get; set; } = "#6CFF8D";
    public string FoodColorHex { get; set; } = "#FF7043";
    public string TextColorHex { get; set; } = "#D7E3FF";

    public Color BackgroundColor => ParseColor(BackgroundColorHex, Color.FromArgb(11, 18, 32));
    public Color GridColor => ParseColor(GridColorHex, Color.FromArgb(17, 26, 46));
    public Color SnakeColor => ParseColor(SnakeColorHex, Color.FromArgb(43, 200, 102));
    public Color HeadColor => ParseColor(HeadColorHex, Color.FromArgb(108, 255, 141));
    public Color FoodColor => ParseColor(FoodColorHex, Color.FromArgb(255, 112, 67));
    public Color TextColor => ParseColor(TextColorHex, Color.FromArgb(215, 227, 255));

    private static Color ParseColor(string hex, Color fallback)
    {
        try
        {
            return ColorTranslator.FromHtml(hex);
        }
        catch
        {
            return fallback;
        }
    }
}

internal sealed class SaveData
{
    public int HighScore { get; set; }
}

internal static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string SettingsPath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            string json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void EnsureExists()
    {
        if (File.Exists(SettingsPath))
        {
            return;
        }

        var defaults = new AppSettings();
        string json = JsonSerializer.Serialize(defaults, JsonOptions);
        File.WriteAllText(SettingsPath, json);
    }
}

internal static class SaveStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static string SaveDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnakeWallpaper");

    public static string SavePath => Path.Combine(SaveDirectory, "save.json");

    public static SaveData Load()
    {
        try
        {
            string json = File.ReadAllText(SavePath);
            return JsonSerializer.Deserialize<SaveData>(json, JsonOptions) ?? new SaveData();
        }
        catch
        {
            return new SaveData();
        }
    }

    public static void Save(SaveData saveData)
    {
        Directory.CreateDirectory(SaveDirectory);
        string json = JsonSerializer.Serialize(saveData, JsonOptions);
        File.WriteAllText(SavePath, json);
    }

    public static void EnsureExists()
    {
        if (File.Exists(SavePath))
        {
            return;
        }

        Save(new SaveData());
    }
}
