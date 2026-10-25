namespace SpringWater;

public interface IBibleHost
{
    void NavigateTo(int book, int chapter, int verse);

    BibleCache Cache { get; }

    IReadOnlyList<TranslationInfo> Translations { get; }

    string? ActiveTranslationId { get; }

    int ActiveBook { get; }

    int ActiveChapter { get; }
}
