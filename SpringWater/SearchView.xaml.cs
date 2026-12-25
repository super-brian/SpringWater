using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SpringWater;

public partial class SearchView : UserControl
{
    private const int HitLimit = 3000;

    private static readonly Brush SelectedBrush = Freeze(Color.FromRgb(214, 228, 240));

    private readonly List<HitRow> _hits = [];
    private BibleCache? _cache;
    private bool _ready;
    private bool _adjustingScope;
    private int _anchorIndex;
    private FontFamily _fontFamily = new("Malgun Gothic");
    private double _fontSize = 15;

    public SearchView()
    {
        InitializeComponent();
        FromBook.ItemsSource = BibleCatalog.Books;
        ToBook.ItemsSource = BibleCatalog.Books;
        FromBook.SelectedIndex = 0;
        ToBook.SelectedIndex = BibleCatalog.Books.Count - 1;
        SyncScope();
    }

    public event EventHandler<string>? StatusChanged;

    public event EventHandler<PassageHit>? VerseChosen;

    public event EventHandler? ReaderVersionsRequested;

    public event EventHandler<IReadOnlyList<string>>? VersionSetRequested;

    public event EventHandler<SearchFindEntry>? FindHistoryRequested;

    public event EventHandler<SearchFindEntry>? FindRecorded;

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

    public void RebuildVersionMenu(IReadOnlyList<SearchFindEntry> finds)
    {
        FillFindHistoryMenu(VersionMenu.Items, finds);
    }

    public void FillFindHistoryMenu(ItemCollection items, IReadOnlyList<SearchFindEntry> finds)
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
        foreach (var find in finds.Take(20))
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

    public string DescribeFind(SearchFindEntry entry)
    {
        var words = string.Join(", ", (entry.Words ?? []).Where(word => word.Length > 0));
        var versions = Describe(entry.Versions ?? []);
        if (words.Length == 0 || versions.Length == 0)
        {
            return "";
        }

        return words + " · " + versions;
    }

    public void ApplyFind(SearchFindEntry entry)
    {
        var words = entry.Words ?? [];
        Word1.Text = words.Count > 0 ? words[0] : "";
        Word2.Text = words.Count > 1 ? words[1] : "";
        Word3.Text = words.Count > 2 ? words[2] : "";
        SetCheckedIds(entry.Versions ?? []);
        RunSearch();
    }

    public bool HasTerms()
    {
        return ReadTerms().Count > 0;
    }

    public void SearchAgain()
    {
        RunSearch();
    }

    public void UseCache(BibleCache cache)
    {
        _cache = cache;
    }

    public void ApplyStyle(AppSettings settings)
    {
        _fontFamily = new FontFamily(settings.FontName);
        _fontSize = settings.FontSize;
        Word1.FontFamily = _fontFamily;
        Word2.FontFamily = _fontFamily;
        Word3.FontFamily = _fontFamily;
        Word1.FontSize = _fontSize;
        Word2.FontSize = _fontSize;
        Word3.FontSize = _fontSize;
        foreach (var child in ResultsPanel.Children)
        {
            if (child is TextBlock block)
            {
                block.FontFamily = _fontFamily;
                block.FontSize = _fontSize;
            }
        }
    }

    public void FocusFirstWord()
    {
        Word1.Focus();
        Word1.SelectAll();
    }

    private void Scope_OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Keep normal radio behavior. If the range is still 창-계, unchecking
        // 전체 would leave a full-Bible range with no scope selected.
        if (sender is RadioButton { IsChecked: true })
        {
            e.Handled = true;
        }
    }

    private void Scope_OnChecked(object sender, RoutedEventArgs e)
    {
        if (_adjustingScope)
        {
            return;
        }

        var fromNumber = 1;
        var toNumber = BibleCatalog.Books.Count;
        if (sender == ScopeOld)
        {
            toNumber = 39;
        }
        else if (sender == ScopeNew)
        {
            fromNumber = 40;
        }

        _adjustingScope = true;
        FromBook.SelectedItem = BibleCatalog.Find(fromNumber);
        ToBook.SelectedItem = BibleCatalog.Find(toNumber);
        _adjustingScope = false;
    }

    private void BookRange_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_adjustingScope)
        {
            return;
        }

        SyncScope();
    }

    private void SyncScope()
    {
        if (FromBook.SelectedItem is not BibleBook from || ToBook.SelectedItem is not BibleBook to)
        {
            return;
        }

        var start = Math.Min(from.Number, to.Number);
        var end = Math.Max(from.Number, to.Number);
        var last = BibleCatalog.Books.Count;
        RadioButton? match = null;
        if (start == 1 && end == 39)
        {
            match = ScopeOld;
        }
        else if (start == 40 && end == last)
        {
            match = ScopeNew;
        }
        else if (start == 1 && end == last)
        {
            match = ScopeAll;
        }

        _adjustingScope = true;
        ScopeOld.IsChecked = match == ScopeOld;
        ScopeNew.IsChecked = match == ScopeNew;
        ScopeAll.IsChecked = match == ScopeAll;
        _adjustingScope = false;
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

    private void Word_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        RunSearch();
        e.Handled = true;
    }

    private void Search_OnClick(object sender, RoutedEventArgs e)
    {
        RunSearch();
    }

    private void RunSearch()
    {
        if (_cache is null)
        {
            StatusChanged?.Invoke(this, "Bible data is not loaded.");
            return;
        }

        var terms = ReadTerms();
        if (terms.Count == 0)
        {
            StatusChanged?.Invoke(this, "찾을 낱말을 입력하십시오.");
            return;
        }

        var selected = SelectedTranslations();
        if (selected.Count == 0)
        {
            StatusChanged?.Invoke(this, "번역판을 선택하십시오.");
            return;
        }

        if (FromBook.SelectedItem is not BibleBook fromBook || ToBook.SelectedItem is not BibleBook toBook)
        {
            return;
        }

        if (ClearFirst.IsChecked == true)
        {
            ResultsPanel.Children.Clear();
            _hits.Clear();
            _anchorIndex = 0;
        }

        var showVersion = ShowVersion.IsChecked == true;
        var gap = BlankLine.IsChecked == true ? 12 : 2;
        var matchAll = ModeAnd.IsChecked == true;
        var remaining = HitLimit;
        var found = 0;

        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            foreach (var info in selected)
            {
                if (remaining <= 0)
                {
                    break;
                }

                var hits = _cache.Get(info).Search(terms, matchAll, fromBook.Number, toBook.Number, remaining);
                foreach (var hit in hits)
                {
                    ResultsPanel.Children.Add(CreateHit(hit, info.Id, info.ShortName, showVersion, terms, gap));
                }

                found += hits.Count;
                remaining -= hits.Count;
            }
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(this, ex.Message);
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }

        ResultScroll.ScrollToTop();
        StatusChanged?.Invoke(this, remaining <= 0
            ? $"Showing the first {HitLimit} verses."
            : $"{found} verses.");
        FindRecorded?.Invoke(this, new SearchFindEntry
        {
            Words = terms.ToList(),
            Versions = selected.Select(info => info.Id).ToList(),
            Started = DateTime.Now,
        });
    }

    public IReadOnlyList<string> SelectedLines()
    {
        return _hits.Where(hit => hit.Selected).Select(hit => hit.Plain).ToList();
    }

    private TextBlock CreateHit(VerseEntry hit, string translationId, string shortName, bool showVersion, IReadOnlyList<string> terms, double gap)
    {
        var heading = VerseFormatter.Heading(hit, showBook: true, showVersion, showVersion ? shortName : null);
        var row = new HitRow
        {
            Verse = hit,
            TranslationId = translationId,
            Plain = heading + " " + hit.Text,
        };
        var block = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 1, 0, gap),
            Padding = new Thickness(2, 0, 2, 0),
            FontFamily = _fontFamily,
            FontSize = _fontSize,
            Tag = row,
            Background = Brushes.Transparent,
        };
        row.Block = block;
        VerseFormatter.Fill(block, heading, hit.Text, terms);
        block.PreviewMouseLeftButtonDown += Hit_OnMouseDown;
        _hits.Add(row);
        return block;
    }

    private void Hit_OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBlock { Tag: HitRow row })
        {
            return;
        }

        var index = _hits.IndexOf(row);
        if (index < 0)
        {
            return;
        }

        if (e.ClickCount >= 2)
        {
            VerseChosen?.Invoke(this, new PassageHit
            {
                Verse = row.Verse,
                TranslationId = row.TranslationId,
            });
            e.Handled = true;
            return;
        }

        // Leave the word box, so Ctrl+C copies the selected verses and not the search word.
        ResultScroll.Focus();
        var modifiers = Keyboard.Modifiers;
        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            SelectRange(_anchorIndex, index);
        }
        else if ((modifiers & ModifierKeys.Control) != 0)
        {
            if (!row.Selected)
            {
                row.Selected = true;
            }

            _anchorIndex = index;
        }
        else
        {
            foreach (var hit in _hits)
            {
                hit.Selected = false;
            }

            row.Selected = true;
            _anchorIndex = index;
        }

        PaintSelection();
        e.Handled = true;
    }

    private void SelectRange(int from, int to)
    {
        if (_hits.Count == 0)
        {
            return;
        }

        var start = Math.Clamp(Math.Min(from, to), 0, _hits.Count - 1);
        var end = Math.Clamp(Math.Max(from, to), 0, _hits.Count - 1);
        for (var i = start; i <= end; i++)
        {
            _hits[i].Selected = true;
        }
    }

    private void PaintSelection()
    {
        foreach (var hit in _hits)
        {
            hit.Block.Background = hit.Selected ? SelectedBrush : Brushes.Transparent;
        }
    }

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private sealed class HitRow
    {
        public required VerseEntry Verse { get; init; }

        public required string TranslationId { get; init; }

        public required string Plain { get; init; }

        public TextBlock Block { get; set; } = null!;

        public bool Selected { get; set; }
    }

    private List<string> ReadTerms()
    {
        var boxes = new[] { Word1.Text, Word2.Text, Word3.Text };
        var terms = new List<string>();
        foreach (var text in boxes)
        {
            // Use every filled box, even when an earlier one is empty.
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            terms.Add(text);
        }

        return terms;
    }

    private List<TranslationInfo> SelectedTranslations()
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
