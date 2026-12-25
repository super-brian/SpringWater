namespace SpringWater;

public sealed class VerseEntry
{
    public required int Book { get; init; }

    public required string Abbr { get; init; }

    public required int Chapter { get; init; }

    public required int Verse { get; init; }

    public required string Text { get; init; }

    public string Reference => $"{Abbr} {Chapter}:{Verse}";
}
