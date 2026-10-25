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
    private static readonly Brush NumberBrush = Freeze(Color.FromRgb(26, 58, 138));

    private readonly Dictionary<Run, VerseEntry> _runs = [];
    private bool _ready;
    private PassageExampleWindow? _example;

    public PassageView()
    {
        InitializeComponent();
    }

    public event EventHandler<VerseEntry>? VerseChosen;

    public event EventHandler<string>? ReferenceSubmitted;

    public void FocusReference()
    {
        ReferenceBox.Focus();
        ReferenceBox.SelectAll();
    }

    public event EventHandler? ReaderVersionsRequested;

    public event EventHandler<IReadOnlyList<string>>? VersionSetRequested;

    public void EnsureReady(IReadOnlyList<TranslationInfo> translations)
    {
        if (_ready)
        {
            return;
        }

        foreach (var info in translations)
        {
            VersionPanel.Children.Add(new CheckBox
            {
                Content = info.ShortName,
                Tag = info,
                Margin = new Thickness(0, 0, 10, 2),
                VerticalAlignment = VerticalAlignment.Center,
            });
        }

        _ready = true;
    }

    public void SetCheckedIds(IReadOnlyList<string> ids)
    {
        var wanted = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
        foreach (var child in VersionPanel.Children)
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
        foreach (var child in VersionPanel.Children)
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
        foreach (var child in VersionPanel.Children)
        {
            if (child is CheckBox { Tag: TranslationInfo info } && wanted.Contains(info.Id))
            {
                names.Add(info.ShortName);
            }
        }

        return string.Join(", ", names);
    }

    public void RebuildVersionMenu(IReadOnlyList<string[]> sets)
    {
        FillVersionMenu(VersionMenu.Items, sets);
    }

    public void FillVersionMenu(ItemCollection items, IReadOnlyList<string[]> sets)
    {
        items.Clear();
        var reset = new MenuItem { Header = "성경보기 버전들만" };
        reset.Click += (_, _) => ReaderVersionsRequested?.Invoke(this, EventArgs.Empty);
        items.Add(reset);
        if (sets.Count == 0)
        {
            return;
        }

        items.Add(new Separator());
        foreach (var set in sets.Take(20))
        {
            var label = Describe(set);
            if (label.Length == 0)
            {
                continue;
            }

            var ids = set;
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => VersionSetRequested?.Invoke(this, ids);
            items.Add(item);
        }
    }

    public string Show(
        BibleCache cache,
        IReadOnlyList<(TranslationInfo Info, string ShortName)> columns,
        PassageRequest request,
        AppSettings settings)
    {
        _runs.Clear();
        var family = new FontFamily(settings.FontName);
        var document = new FlowDocument
        {
            FontFamily = family,
            FontSize = settings.FontSize,
            PagePadding = new Thickness(12, 8, 12, 16),
            TextAlignment = TextAlignment.Left,
        };

        var shown = 0;
        var truncated = false;
        foreach (var column in columns)
        {
            var verses = Collect(cache.Get(column.Info), request);
            if (verses.Count >= VerseLimit)
            {
                truncated = true;
            }

            shown += verses.Count;
            document.Blocks.Add(BuildParagraph(verses, column.ShortName, request, settings));
        }

        ReferenceBox.FontFamily = family;
        ReferenceBox.FontSize = settings.FontSize;
        Body.Document = document;
        FitPageWidth();
        if (columns.Count == 0)
        {
            return "번역판을 선택하십시오.";
        }

        var label = $"{request.Book.Korean} {request.SpanLabel}";
        return truncated ? $"{label}  앞부분 {VerseLimit}절만 표시합니다." : label;
    }

    private Paragraph BuildParagraph(
        IReadOnlyList<VerseEntry> verses,
        string shortName,
        PassageRequest request,
        AppSettings settings)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0, 4, 0, 16) };
        paragraph.Inlines.Add(new Run(Heading(request, shortName, settings) + " ")
        {
            Foreground = HeadingBrush,
        });

        if (verses.Count == 0)
        {
            paragraph.Inlines.Add(new Run("해당하는 절이 없습니다."));
            return paragraph;
        }

        var chapter = 0;
        foreach (var verse in verses)
        {
            if (chapter != 0 && verse.Chapter != chapter)
            {
                paragraph.Inlines.Add(new LineBreak());
                paragraph.Inlines.Add(new LineBreak());
            }
            else if (chapter != 0)
            {
                paragraph.Inlines.Add(new Run(" "));
            }

            chapter = verse.Chapter;
            var number = new Run("[" + verse.Verse + "]") { Foreground = NumberBrush };
            var body = new Run(Clean(verse.Text));
            _runs[number] = verse;
            _runs[body] = verse;
            paragraph.Inlines.Add(number);
            paragraph.Inlines.Add(body);
        }

        return paragraph;
    }

    private static List<VerseEntry> Collect(TranslationBible bible, PassageRequest request)
    {
        var verses = new List<VerseEntry>();
        foreach (var span in request.Spans)
        {
            foreach (var verse in bible.GetChapter(request.Book.Number, span.Chapter))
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
                if (verses.Count >= VerseLimit)
                {
                    return verses;
                }
            }
        }

        return verses;
    }

    private static string Heading(PassageRequest request, string shortName, AppSettings settings)
    {
        var body = settings.ShowBookName
            ? request.Book.Abbr + " " + request.SpanLabel
            : request.SpanLabel;
        if (settings.ShowVersionName && !string.IsNullOrWhiteSpace(shortName))
        {
            return "(" + body + ", " + shortName + ")";
        }

        return "(" + body + ")";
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

        if (pointer?.Parent is Run run && _runs.TryGetValue(run, out var verse))
        {
            VerseChosen?.Invoke(this, verse);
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
        foreach (var child in VersionPanel.Children)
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
