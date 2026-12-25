using System.Windows.Media;

namespace SpringWater;

public static class AppFonts
{
    public const string DefaultName = "Pretendard";

    private const string EmbeddedFamily = "./Resources/#Pretendard";

    public static FontFamily Default { get; } = CreateEmbedded();

    public static FontFamily Resolve(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || IsDefault(name))
        {
            return Default;
        }

        return new FontFamily(name);
    }

    public static bool IsDefault(string name)
    {
        return name.Equals(DefaultName, StringComparison.OrdinalIgnoreCase)
            || name.Contains("Pretendard", StringComparison.OrdinalIgnoreCase);
    }

    private static FontFamily CreateEmbedded()
    {
        return new FontFamily(new Uri("pack://application:,,,/"), EmbeddedFamily);
    }
}
