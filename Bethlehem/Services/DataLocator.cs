using System.IO;

namespace Bethlehem;

public static class DataLocator
{
    public static string? FindBibleFolder()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "BethlehemOld");
            if (Directory.Exists(candidate) && Directory.EnumerateFiles(candidate, "*.bdf").Any())
            {
                return candidate;
            }
        }

        return null;
    }
}
