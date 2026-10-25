namespace SpringWater;

public sealed class TranslationInfo
{
    public required string Id { get; init; }

    public required string DisplayName { get; init; }

    public required string ShortName { get; init; }

    public required IReadOnlyList<string> Files { get; init; }

    public override string ToString() => DisplayName;
}
