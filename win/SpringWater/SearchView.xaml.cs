using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SpringWater;

public partial class SearchView : UserControl
{
    private const int HitLimit = 3000;

    private readonly List<SearchHitRow> _hits = [];
    private BibleCache? _cache;
    // In list order, over both language rows.
    private readonly List<CheckBox> _versionBoxes = [];
    private bool _ready;
    private bool _fillingFinds;
    private bool _searched;
    private bool _adjustingScope;
    private int _anchorIndex;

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

    /// <summary>Fills the list of recent finds. The result on screen is always the newest one.</summary>
    public void RebuildFindList(IReadOnlyList<SearchFindEntry> finds)
    {
        var choices = finds
            .Select(entry => new FindChoice { Entry = entry, Label = DescribeFind(entry) })
            .Where(choice => choice.Label.Length > 0)
            .ToList();
        _fillingFinds = true;
        FindCombo.ItemsSource = choices;
        FindCombo.SelectedIndex = _searched && choices.Count > 0 ? 0 : -1;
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

    private void ReaderVersions_OnClick(object sender, RoutedEventArgs e)
    {
        ReaderVersionsRequested?.Invoke(this, EventArgs.Empty);
    }

    private sealed class FindChoice
    {
        public required SearchFindEntry Entry { get; init; }

        public required string Label { get; init; }

        public override string ToString() => Label;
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
        var family = AppFonts.Resolve(settings.FontName);
        Word1.FontFamily = family;
        Word2.FontFamily = family;
        Word3.FontFamily = family;
        Word1.FontSize = settings.FontSize;
        Word2.FontSize = settings.FontSize;
        Word3.FontSize = settings.FontSize;
        ResultsList.FontFamily = family;
        ResultsList.FontSize = settings.FontSize;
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
                    _hits.Add(new SearchHitRow(hit, info.Id, showVersion ? info.ShortName : null, terms, gap));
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
            ShowHits();
        }

        StatusChanged?.Invoke(this, remaining <= 0
            ? $"Showing the first {HitLimit} verses."
            : $"{found} verses.");
        _searched = true;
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

    private void ShowHits()
    {
        // The list is replaced as a whole, because one search can add thousands of rows.
        ResultsList.ItemsSource = null;
        ResultsList.ItemsSource = _hits;
        ResultScroll()?.ScrollToTop();
    }

    private ScrollViewer? ResultScroll()
    {
        ResultsList.ApplyTemplate();
        return ResultsList.Template.FindName("ResultScroll", ResultsList) as ScrollViewer;
    }

    private void Hit_OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBlock { DataContext: SearchHitRow row })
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
        ResultScroll()?.Focus();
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
        foreach (var child in _versionBoxes)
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
