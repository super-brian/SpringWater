using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace SpringWater;

/// <summary>One verse in the word search results.</summary>
public sealed class SearchHitRow : INotifyPropertyChanged
{
    private bool _selected;

    public SearchHitRow(VerseEntry verse, string translationId, string? versionName, IReadOnlyList<string> terms, double gap)
    {
        Verse = verse;
        TranslationId = translationId;
        Heading = VerseFormatter.Heading(verse, showBook: true, versionName is not null, versionName);
        Terms = terms;
        Margin = new Thickness(0, 1, 0, gap);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public VerseEntry Verse { get; }

    public string TranslationId { get; }

    public string Heading { get; }

    public IReadOnlyList<string> Terms { get; }

    public Thickness Margin { get; }

    public string Plain => Heading + " " + Verse.Text;

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }

            _selected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
        }
    }
}

/// <summary>Fills a text block with a search result, so the list can reuse text blocks while it scrolls.</summary>
public static class SearchHitText
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.RegisterAttached(
        "Row",
        typeof(SearchHitRow),
        typeof(SearchHitText),
        new PropertyMetadata(null, OnRowChanged));

    public static SearchHitRow? GetRow(DependencyObject target) => (SearchHitRow?)target.GetValue(RowProperty);

    public static void SetRow(DependencyObject target, SearchHitRow? value) => target.SetValue(RowProperty, value);

    private static void OnRowChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is TextBlock block && e.NewValue is SearchHitRow row)
        {
            VerseFormatter.Fill(block, row.Heading, row.Verse.Text, row.Terms);
        }
    }
}
