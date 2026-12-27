using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace SpringWater;

public partial class PassageView : UserControl
{
    private const int VerseLimit = 1200;
    private static readonly char[] Marks =
    [
        '\u00B6', '\u00A7', '\u2039', '\u203A', '\u00AB', '\u00BB',
        '\u3008', '\u3009', '\u2329', '\u232A', '\u25B6', '\u25B7',
        '\u25B8', '\u25B9', '\u25BA', '\u25BB', '\u2023', '\uFE3D',
        '\uFE3E', '\uFF1C', '\uFF1E', '\u27E8', '\u27E9',
    ];

    private static readonly Brush HeadingBrush = Freeze(Color.FromRgb(30, 70, 120));

    private readonly Dictionary<Run, PassageHit> _runs = [];
    // In list order, over both language rows.
    private readonly List<CheckBox> _versionBoxes = [];
    private bool _ready;
    private bool _fillingFinds;
    private PassageExampleWindow? _example;
    private IReadOnlyList<(TranslationInfo Info, string ShortName)>? _shownColumns;
    private PassageRequest? _shownRequest;

    public PassageView()
    {
        InitializeComponent();
    }

    public event EventHandler<PassageHit>? VerseChosen;

    public event EventHandler<string>? ReferenceSubmitted;

    public void FocusReference()
    {
        ReferenceBox.Focus();
        ReferenceBox.SelectAll();
    }

    public event EventHandler? ReaderVersionsRequested;

    public event EventHandler<PassageFindEntry>? FindHistoryRequested;

    public string ReferenceText
    {
        get => ReferenceBox.Text;
        set => ReferenceBox.Text = value ?? "";
    }

    public string SelectedText => Body.Selection.Text.Trim();

    public void EnsureReady(IReadOnlyList<TranslationInfo> translations)
    {
        if (_ready)
        {
            return;
        }

        foreach (var info in translations)
        {
            var box = new CheckBox
            {
                Content = info.ShortName,
                Tag = info,
                Margin = new Thickness(0, 0, 4, 2),
                VerticalAlignment = VerticalAlignment.Center,
            };
            _versionBoxes.Add(box);
            (IsEnglish(info) ? EnglishPanel : KoreanPanel).Children.Add(box);
        }

        _ready = true;
    }

    public void SetCheckedIds(IReadOnlyList<string> ids)
    {
        var wanted = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
        foreach (var child in _versionBoxes)
        {
            if (child is CheckBox { Tag: TranslationInfo info } box)
            {
                box.IsChecked = wanted.Contains(info.Id);
            }
        }
    }

    public IReadOnlyList<TranslationInfo> SelectedTranslations()
    {
        var list = new List<TranslationInfo>();
        foreach (var child in _versionBoxes)
        {
            if (child is CheckBox { IsChecked: true, Tag: TranslationInfo info })
            {
                list.Add(info);
            }
        }

        return list;
    }

    public string Describe(IReadOnlyList<string> ids)
    {
        var wanted = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        foreach (var child in _versionBoxes)
        {
            if (child is CheckBox { Tag: TranslationInfo info } && wanted.Contains(info.Id))
            {
                names.Add(info.ShortName);
            }
        }

        return string.Join(", ", names);
    }

    /// <summary>Fills the list of recent lookups. The passage on screen is always the newest one.</summary>
    public void RebuildFindList(IReadOnlyList<PassageFindEntry> finds)
    {
        var choices = finds
            .Select(entry => new FindChoice { Entry = entry, Label = DescribeFind(entry) })
            .Where(choice => choice.Label.Length > 0)
            .ToList();
        _fillingFinds = true;
        FindCombo.ItemsSource = choices;
        FindCombo.SelectedIndex = _shownRequest is null || choices.Count == 0 ? -1 : 0;
        FindCombo.IsEnabled = choices.Count > 0;
        _fillingFinds = false;
    }

    private void FindCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_fillingFinds && FindCombo.SelectedItem is FindChoice choice)
        {
            FindHistoryRequested?.Invoke(this, choice.Entry);
        }
    }

    private sealed class FindChoice
    {
        public required PassageFindEntry Entry { get; init; }

        public required string Label { get; init; }

        public override string ToString() => Label;
    }

    public void FillFindHistoryMenu(ItemCollection items, IReadOnlyList<PassageFindEntry> finds)
    {
        items.Clear();
        var reset = new MenuItem { Header = "성경보기 버전들만" };
        reset.Click += (_, _) => ReaderVersionsRequested?.Invoke(this, EventArgs.Empty);
        items.Add(reset);
        if (finds.Count == 0)
        {
            return;
        }

        items.Add(new Separator());
        foreach (var find in finds.Take(100))
        {
            var label = DescribeFind(find);
            if (label.Length == 0)
            {
                continue;
            }

            var entry = find;
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => FindHistoryRequested?.Invoke(this, entry);
            items.Add(item);
        }
    }

    private void ReaderVersions_OnClick(object sender, RoutedEventArgs e)
    {
        ReaderVersionsRequested?.Invoke(this, EventArgs.Empty);
    }

    public string DescribeFind(PassageFindEntry entry)
    {
        var reference = (entry.Reference ?? "").Trim();
        var versions = Describe(entry.Versions ?? []);
        if (reference.Length == 0 || versions.Length == 0)
        {
            return "";
        }

        return reference + " · " + versions;
    }

    public void ApplyFind(PassageFindEntry entry)
    {
        ReferenceText = entry.Reference ?? "";
        SetCheckedIds(entry.Versions ?? []);
        ReferenceSubmitted?.Invoke(this, ReferenceText);
    }

    /// <summary>Redraws the shown passage with the current font and heading options.</summary>
    public void Restyle(BibleCache cache, AppSettings settings)
    {
        if (_shownColumns is not null && _shownRequest is not null)
        {
            Show(cache, _shownColumns, _shownRequest, settings);
        }
    }

    public string Show(
        BibleCache cache,
        IReadOnlyList<(TranslationInfo Info, string ShortName)> columns,
        PassageRequest request,
        AppSettings settings)
    {
        _runs.Clear();
        var family = AppFonts.Resolve(settings.FontName);
        var document = new FlowDocument
        {
            FontFamily = family,
            FontSize = settings.FontSize,
            PagePadding = new Thickness(12, 8, 12, 16),
            TextAlignment = TextAlignment.Left,
        };

        var totalShown = 0;
        var truncated = false;
        for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
        {
            var column = columns[columnIndex];
            var bible = cache.Get(column.Info);
            PassagePart? previousPart = null;
            Paragraph? openParagraph = null;
            foreach (var part in request.Parts)
            {
                var remaining = Math.Max(0, VerseLimit - totalShown);
                // One extra verse shows whether anything is really left out.
                var verses = Collect(bible, part, remaining + 1);
                if (verses.Count > remaining)
                {
                    truncated = true;
                    verses.RemoveAt(verses.Count - 1);
                    if (verses.Count == 0)
                    {
                        break;
                    }
                }

                totalShown += verses.Count;
                var adjacent = previousPart is not null && AreAdjacent(previousPart, part);
                if (adjacent && openParagraph is not null)
                {
                    AppendVerses(
                        openParagraph,
                        verses,
                        column.Info.Id,
                        column.ShortName,
                        settings,
                        showVersionOnFirst: false);
                }
                else
                {
                    var isFirstInColumn = openParagraph is null;
                    var top = isFirstInColumn && columnIndex > 0 ? 28 : (isFirstInColumn ? 4 : 14);
                    openParagraph = BuildParagraph(
                        verses,
                        column.Info.Id,
                        column.ShortName,
                        part,
                        settings,
                        top,
                        4);
                    document.Blocks.Add(openParagraph);
                }

                previousPart = part;
                if (truncated)
                {
                    break;
                }
            }

            if (truncated)
            {
                break;
            }
        }

        ReferenceBox.FontFamily = family;
        ReferenceBox.FontSize = settings.FontSize;
        Body.Document = document;
        _shownColumns = columns;
        _shownRequest = request;
        FitPageWidth();
        if (columns.Count == 0)
        {
            return "번역판을 선택하십시오.";
        }

        var label = request.DisplayLabel;
        return truncated ? $"{label}  앞부분 {VerseLimit}절만 표시합니다." : label;
    }

    private Paragraph BuildParagraph(
        IReadOnlyList<VerseEntry> verses,
        string translationId,
        string shortName,
        PassagePart part,
        AppSettings settings,
        double marginTop,
        double marginBottom)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0, marginTop, 0, marginBottom) };
        if (verses.Count == 0)
        {
            var placeholder = PlaceholderVerse(part);
            var hit = new PassageHit { Verse = placeholder, TranslationId = translationId };
            var showVersion = settings.ShowVersionName;
            var heading = new Run(VerseHeading(placeholder, shortName, settings, showVersion) + " ")
            {
                Foreground = HeadingBrush,
            };
            _runs[heading] = hit;
            paragraph.Inlines.Add(heading);
            var empty = new Run("해당하는 절이 없습니다.");
            _runs[empty] = hit;
            paragraph.Inlines.Add(empty);
            return paragraph;
        }

        AppendVerses(
            paragraph,
            verses,
            translationId,
            shortName,
            settings,
            showVersionOnFirst: true);
        return paragraph;
    }

    private void AppendVerses(
        Paragraph paragraph,
        IReadOnlyList<VerseEntry> verses,
        string translationId,
        string shortName,
        AppSettings settings,
        bool showVersionOnFirst)
    {
        var hasContent = paragraph.Inlines.Count > 0 &&
            paragraph.Inlines.LastInline is not LineBreak;
        var chapter = 0;
        var versionPending = showVersionOnFirst;
        foreach (var verse in verses)
        {
            if (chapter != 0 && verse.Chapter != chapter)
            {
                paragraph.Inlines.Add(new LineBreak());
                paragraph.Inlines.Add(new LineBreak());
            }
            else if (chapter != 0 || hasContent)
            {
                paragraph.Inlines.Add(new Run(" "));
            }

            chapter = verse.Chapter;
            hasContent = true;
            var hit = new PassageHit { Verse = verse, TranslationId = translationId };
            var showVersion = versionPending && settings.ShowVersionName;
            var heading = new Run(VerseHeading(verse, shortName, settings, showVersion) + " ")
            {
                Foreground = HeadingBrush,
            };
            _runs[heading] = hit;
            paragraph.Inlines.Add(heading);
            var body = new Run(Clean(verse.Text));
            _runs[body] = hit;
            paragraph.Inlines.Add(body);
            versionPending = false;
        }
    }

    private static bool AreAdjacent(PassagePart left, PassagePart right)
    {
        if (left.Book.Number != right.Book.Number)
        {
            return false;
        }

        if (left.Spans.Count == 0 || right.Spans.Count == 0)
        {
            return false;
        }

        var last = left.Spans[^1];
        var first = right.Spans[0];
        if (last.EndVerse <= 0 || first.StartVerse <= 0)
        {
            return false;
        }

        return last.Chapter == first.Chapter && first.StartVerse == last.EndVerse + 1;
    }

    private static List<VerseEntry> Collect(TranslationBible bible, PassagePart part, int limit)
    {
        var verses = new List<VerseEntry>();
        foreach (var span in part.Spans)
        {
            foreach (var verse in bible.GetChapter(part.Book.Number, span.Chapter))
            {
                if (verse.Verse < span.StartVerse)
                {
                    continue;
                }

                if (span.EndVerse > 0 && verse.Verse > span.EndVerse)
                {
                    continue;
                }

                verses.Add(verse);
                if (verses.Count >= limit)
                {
                    return verses;
                }
            }
        }

        return verses;
    }

    private static VerseEntry PlaceholderVerse(PassagePart part)
    {
        var span = part.Spans.Count > 0 ? part.Spans[0] : new PassageSpan(1, 1, 1);
        return new VerseEntry
        {
            Book = part.Book.Number,
            Abbr = part.Book.Abbr,
            Chapter = span.Chapter,
            Verse = Math.Max(1, span.StartVerse),
            Text = string.Empty,
        };
    }

    private static string VerseHeading(
        VerseEntry verse,
        string shortName,
        AppSettings settings,
        bool showVersion)
    {
        return VerseFormatter.Heading(
            verse,
            settings.ShowBookName,
            showVersion,
            showVersion ? shortName : null);
    }

    private static string Clean(string text)
    {
        if (text.IndexOfAny(Marks) < 0)
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (Array.IndexOf(Marks, ch) >= 0)
            {
                continue;
            }

            builder.Append(ch);
        }

        return builder.ToString().Trim();
    }

    private void Body_OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        FitPageWidth();
    }

    private void FitPageWidth()
    {
        if (Body.Document is null)
        {
            return;
        }

        Body.Document.PageWidth = Math.Max(200, Body.ActualWidth - 8);
    }

    private void Body_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        TextPointer? pointer;
        try
        {
            pointer = Body.GetPositionFromPoint(e.GetPosition(Body), true);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (pointer?.Parent is Run run && _runs.TryGetValue(run, out var hit))
        {
            VerseChosen?.Invoke(this, hit);
        }
    }

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private void Go_OnClick(object sender, RoutedEventArgs e)
    {
        ReferenceSubmitted?.Invoke(this, ReferenceBox.Text);
    }

    private void Reference_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        ReferenceSubmitted?.Invoke(this, ReferenceBox.Text);
        e.Handled = true;
    }

    private void Example_OnClick(object sender, RoutedEventArgs e)
    {
        if (_example is null)
        {
            _example = new PassageExampleWindow { Owner = Window.GetWindow(this) };
            _example.Closed += (_, _) => _example = null;
        }

        _example.Show();
        _example.Activate();
    }

    private void AllVersions_OnClick(object sender, RoutedEventArgs e)
    {
        SetVersions(_ => true);
    }

    private void KoreanVersions_OnClick(object sender, RoutedEventArgs e)
    {
        SetVersions(info => !IsEnglish(info));
    }

    private void EnglishVersions_OnClick(object sender, RoutedEventArgs e)
    {
        SetVersions(IsEnglish);
    }

    private void ClearVersions_OnClick(object sender, RoutedEventArgs e)
    {
        SetVersions(_ => false);
    }

    private void SetVersions(Func<TranslationInfo, bool> include)
    {
        foreach (var child in _versionBoxes)
        {
            if (child is CheckBox { Tag: TranslationInfo info } box)
            {
                box.IsChecked = include(info);
            }
        }
    }

    private static bool IsEnglish(TranslationInfo info)
    {
        return info.Id.StartsWith("eng", StringComparison.OrdinalIgnoreCase);
    }
}
