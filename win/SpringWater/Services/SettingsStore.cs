using System.IO;
using System.Text.Json;

namespace SpringWater;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public static string FilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpringWater", "settings.json");

    private static string PreviousFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Bethlehem", "settings.json");

    public static AppSettings Load()
    {
        var path = File.Exists(FilePath) ? FilePath
            : File.Exists(PreviousFilePath) ? PreviousFilePath
            : null;
        if (path is null)
        {
            return new AppSettings();
        }

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new AppSettings();
            Repair(settings);
            return settings;
        }
        catch (JsonException)
        {
            // The next save replaces this file, so keep the unreadable one for recovery.
            KeepUnreadable(path);
            return new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Saves the settings. Returns false when the file cannot be written.</summary>
    public static bool Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

            // Replace the file in one step, so an interrupted write cannot leave it unreadable.
            var temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temporary, FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Replaces missing lists and impossible sizes, which would otherwise stop the program from opening.</summary>
    public static void Repair(AppSettings settings)
    {
        settings.History = Present(settings.History);
        foreach (var entry in settings.History)
        {
            entry.Columns = Present(entry.Columns);
        }

        settings.PassageVersionSets = Present(settings.PassageVersionSets);
        settings.SearchVersionSets = Present(settings.SearchVersionSets);
        settings.SearchFindHistory = Present(settings.SearchFindHistory);
        settings.PassageFindHistory = Present(settings.PassageFindHistory);
        settings.PaneTranslations ??= [];
        settings.FontName ??= AppFonts.DefaultName;
        settings.FontSize = double.IsFinite(settings.FontSize) ? Math.Clamp(settings.FontSize, 10, 36) : 16;
        settings.Indent = Math.Clamp(settings.Indent, 0, 100);
    }

    private static List<T> Present<T>(List<T>? items)
        where T : class
    {
        return items?.Where(item => item is not null).ToList() ?? [];
    }

    private static void KeepUnreadable(string path)
    {
        try
        {
            File.Copy(path, path + ".bad", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Opening the program matters more than the copy.
        }
    }
}
