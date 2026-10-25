using System.IO;

namespace SpringWater;

public static class DataLocator
{
    public static string? FindBibleFolder()
    {
        var folder = AppContext.BaseDirectory;
        if (Directory.EnumerateFiles(folder, "*.bdf").Any())
        {
            return folder;
        }

        return null;
    }
}
