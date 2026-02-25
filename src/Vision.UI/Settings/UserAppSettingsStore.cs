using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vision.Core;

namespace Vision.UI.Settings;

public static class UserAppSettingsStore
{
    // Windows: C:\Users\<user>\AppData\Roaming\KERN\VisionSystem\appsettings.user.json
    // Linux:   ~/.config/KERN/VisionSystem/appsettings.user.json
    public static string GetUserSettingsPath()
    {
        var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(baseDir, "KERN", "VisionSystem");
        return Path.Combine(dir, "appsettings.user.json");
    }

    /// <summary>
    /// Returns a likely path of appsettings.json used as factory defaults.
    /// Prefer output directory (AppContext.BaseDirectory).
    /// </summary>
    public static string GetDefaultAppsettingsPath()
    {
        var p1 = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(p1)) return p1;

        var p2 = Path.Combine(Environment.CurrentDirectory, "appsettings.json");
        if (File.Exists(p2)) return p2;

        // fallback (may not exist)
        return p1;
    }

    /// <summary>
    /// Loads "factory defaults" from appsettings.json (if present). If missing, falls back to code defaults.
    /// This is used for UI "Reset to defaults".
    /// </summary>
    public static UserAppSettings LoadDefaultsFromAppsettingsJson(string? appsettingsJsonPath = null)
    {
        var path = appsettingsJsonPath ?? GetDefaultAppsettingsPath();
        try
        {
            if (!File.Exists(path))
                return Normalize(new UserAppSettings());

            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<UserAppSettings>(json, JsonOptions());
            return Normalize(loaded ?? new UserAppSettings());
        }
        catch
        {
            return Normalize(new UserAppSettings());
        }
    }

    /// <summary>
    /// Loads user settings (current) from appsettings.user.json. If missing/corrupt, returns code defaults.
    /// </summary>
    public static UserAppSettings LoadOrDefault(string? path = null)
    {
        path ??= GetUserSettingsPath();
        try
        {
            if (!File.Exists(path))
                return Normalize(new UserAppSettings());

            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<UserAppSettings>(json, JsonOptions());
            return Normalize(loaded ?? new UserAppSettings());
        }
        catch
        {
            return Normalize(new UserAppSettings());
        }
    }

    public static void Save(UserAppSettings settings, string? path = null)
    {
        path ??= GetUserSettingsPath();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(Normalize(settings), JsonOptions());
        File.WriteAllText(path, json);
    }

    private static UserAppSettings Normalize(UserAppSettings s)
    {
        s.Plc ??= new UserAppSettings.PlcSection();
        s.Vision ??= new UserAppSettings.VisionSection();

        s.Vision.Left ??= new VisionSideSettings();
        s.Vision.Right ??= new VisionSideSettings();

        s.Vision.Left.Thresholds ??= new ThresholdSettings();
        s.Vision.Right.Thresholds ??= new ThresholdSettings();

        s.Vision.Left.RoiBorder1 ??= new RoiRect(200, 400, 1100, 450);
        s.Vision.Right.RoiBorder1 ??= new RoiRect(200, 400, 1100, 450);

        s.Vision.Left.MaxPos ??= new MaxPosSettings();
        s.Vision.Right.MaxPos ??= new MaxPosSettings();

        s.Vision.Left.TmpRect ??= new TmpRectSettings();
        s.Vision.Right.TmpRect ??= new TmpRectSettings();

        s.Vision.Left.Regression ??= new RegressionSettings();
        s.Vision.Right.Regression ??= new RegressionSettings();

        s.Vision.Left.Settlement ??= new SettlementSettings();
        s.Vision.Right.Settlement ??= new SettlementSettings();

        s.Plc.Timings ??= new PlcHandshakeTimings();

        // sanitize
        s.Vision.SelectedSideDefault = string.IsNullOrWhiteSpace(s.Vision.SelectedSideDefault) ? "Left" : s.Vision.SelectedSideDefault;
        if (s.Vision.UiRefreshMs < 20) s.Vision.UiRefreshMs = 100;

        return s;
    }

    private static JsonSerializerOptions JsonOptions()
        => new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = null // keep C# property names (Plc, Ip, DbNumber...)
        };
}
