using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace SpringWater;

public partial class MainWindow : Window, IBibleHost
{
    private static readonly string[] PreferredTranslations = ["kornkrv", "kordob", "engNASB", "engNLT", "ENGKJV", "Korhrv"];

    private static string AppTitle
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version is null ? "샘물" : "샘물 " + version.ToString(3);
        }
    }

    private readonly AppSettings _settings;
    private readonly BibleCache _cache = new();
    private readonly List<VersePane> _panes = [];
    private readonly List<TranslationInfo> _translations = [];
    private VersePane? _activePane;
    private bool _suppress;
    private bool _verseSync;
    private bool _searchOpen;
    private bool _passageOpen;
    private bool _fontMenuReady;
    private HelpWindow? _help;

    public MainWindow()
    {
        _settings = SettingsStore.Load();
        NormalizeHistory(_settings);
        InitializeComponent();
        SetModeTitle();
        SearchPanel.StatusChanged += (_, text) => StatusText.Text = text;
        SearchPanel.VerseChosen += (_, hit) =>
        {
            ShowReader();
            ApplyOpenedTranslation(hit.TranslationId);
            NavigateTo(hit.Verse.Book, hit.Verse.Chapter, hit.Verse.Verse);
        };
        PassagePanel.VerseChosen += (_, hit) =>
        {
            ShowReader();
            ApplyOpenedTranslation(hit.TranslationId);
            NavigateTo(hit.Verse.Book, hit.Verse.Chapter, hit.Verse.Verse);
        };
        PassagePanel.ReferenceSubmitted += (_, text) => GoToReference(text);
        PassagePanel.ReaderVersionsRequested += (_, _) => ApplyPassageVersionChoice(ReaderVersionIds());
        PassagePanel.FindHistoryRequested += (_, entry) => ApplyPassageFind(entry);
        SearchPanel.ReaderVersionsRequested += (_, _) => ApplySearchVersionChoice(ReaderVersionIds());
        SearchPanel.FindHistoryRequested += (_, entry) => ApplySearchFind(entry);
        SearchPanel.FindRecorded += (_, entry) => RememberSearchFind(entry);
        OldBookCombo.ItemsSource = BibleCatalog.Books.Where(book => book.Number <= 39).ToList();
        NewBookCombo.ItemsSource = BibleCatalog.Books.Where(book => book.Number >= 40).ToList();

        var folder = DataLocator.FindBibleFolder();
        if (folder is not null)
        {
            _translations.AddRange(TranslationCatalog.Discover(folder));
        }

        if (BibleCatalog.Find(_settings.Book) is null)
        {
            _settings.Book = 1;
            _settings.Chapter = 1;
            _settings.Verse = 1;
        }

        ApplyMenuFromSettings();
        RebuildHistoryMenu();
        RebuildPanes(load: false);
        if (!OpenSavedColumns())
        {
            NavigateTo(_settings.Book, _settings.Chapter, _settings.Verse, recordHistory: false);
        }

        RebuildHistoryMenu();
        StatusText.Text = _translations.Count == 0
            ? "No .bdf files were found next to the program."
            : $"Loaded {_translations.Count} translations from {folder}";
        PassagePanel.EnsureReady(_translations);
        SearchPanel.EnsureReady(_translations);
        RebuildPassageFindMenu();
        RebuildSearchFindMenu();
        UpdateModeButtons();
    }

    public BibleCache Cache => _cache;

    public IReadOnlyList<TranslationInfo> Translations => _translations;

    public string? ActiveTranslationId => ActivePane().SelectedTranslationId;

    public int ActiveBook => ActivePane().Book;

    public int ActiveChapter => ActivePane().Chapter;

    public void NavigateTo(int book, int chapter, int verse)
    {
        NavigateTo(book, chapter, verse, recordHistory: true);
    }

    private void NavigateTo(int book, int chapter, int verse, bool recordHistory)
    {
        // Startup does not record history and is already in the reader.
        if (recordHistory && (_passageOpen || _searchOpen))
        {
            ShowReader();
        }

        var info = BibleCatalog.Find(book);
        if (info is null)
        {
            StatusText.Text = "Unknown book.";
            return;
        }

        if (chapter < 1)
        {
            chapter = 1;
        }

        if (chapter > info.Chapters)
        {
            chapter = info.Chapters;
        }

        if (verse < 1)
        {
            verse = 1;
        }

        _settings.Book = book;
        _settings.Chapter = chapter;
        _settings.Verse = verse;
        SyncToolbar(info, chapter);

        foreach (var pane in TargetPanes())
        {
            pane.SetLocation(book, chapter, verse);
        }

        ReloadPanes();
        if (recordHistory)
        {
            PushHistory();
        }

        SetModeTitle();
        var active = ActivePane();
        StatusText.Text = $"{info.Korean} {chapter}:{verse}  {active.SelectedTranslationName}";
        if (recordHistory)
        {
            SaveSettings();
        }
    }

    private void ApplyMenuFromSettings()
    {
        _suppress = true;
        LinkMenu.IsChecked = _settings.LinkPanes;
        VerticalMenu.IsChecked = _settings.VerticalLayout;
        VersionMenu.IsChecked = _settings.ShowVersionName;
        BookNameMenu.IsChecked = _settings.ShowBookName;
        BlankLineMenu.IsChecked = _settings.BlankLine;
        SetPaneChecks(Math.Clamp(_settings.PaneCount, 1, 4));
        _suppress = false;
    }

    private void RebuildPanes(bool load = true)
    {
        var previous = _panes
            .Select(pane => (pane.SelectedTranslationId, pane.Book, pane.Chapter, pane.Verse))
            .ToList();

        PaneHost.Children.Clear();
        PaneHost.ColumnDefinitions.Clear();
        PaneHost.RowDefinitions.Clear();
        _panes.Clear();

        var count = Math.Clamp(_settings.PaneCount, 1, 4);
        _settings.PaneCount = count;
        for (var index = 0; index < count; index++)
        {
            if (_settings.VerticalLayout)
            {
                PaneHost.ColumnDefinitions.Add(new ColumnDefinition());
            }
            else
            {
                PaneHost.RowDefinitions.Add(new RowDefinition());
            }

            var pane = new VersePane();
            var translationId = index < previous.Count && !string.IsNullOrEmpty(previous[index].SelectedTranslationId)
                ? previous[index].SelectedTranslationId
                : DefaultTranslation(index);
            var book = index < previous.Count && previous[index].Book > 0 ? previous[index].Book : _settings.Book;
            var chapter = index < previous.Count && previous[index].Chapter > 0 ? previous[index].Chapter : _settings.Chapter;
            var verse = index < previous.Count && previous[index].Verse > 0 ? previous[index].Verse : _settings.Verse;

            pane.BindTranslations(_translations, translationId);
            pane.SetColumnAppearance(index, _settings.VerticalLayout, index < count - 1);
            pane.SetLocation(book, chapter, verse);
            pane.TranslationChanged += (_, _) => ReloadPane(pane);
            pane.Activated += (_, _) => SetActivePane(pane);
            pane.VerseSelected += (_, _) => OnVerseSelected(pane);
            if (_settings.VerticalLayout)
            {
                Grid.SetColumn(pane, index);
            }
            else
            {
                Grid.SetRow(pane, index);
            }

            PaneHost.Children.Add(pane);
            _panes.Add(pane);
        }

        _activePane = _panes.FirstOrDefault();
        foreach (var pane in _panes)
        {
            pane.SetColumnActive(ReferenceEquals(pane, _activePane));
        }

        if (load)
        {
            ReloadPanes();
            // The first column becomes the active one, so the toolbar has to follow it.
            SyncToolbarFromActivePane();
            RebuildHistoryMenu();
        }
    }

    private void ReloadPanes()
    {
        foreach (var pane in _panes)
        {
            ReloadPane(pane);
        }
    }

    private void ReloadPane(VersePane pane)
    {
        if (pane.SelectedTranslationId is null)
        {
            pane.ShowMessage("No translation.");
            return;
        }

        var translation = _translations.FirstOrDefault(item =>
            item.Id.Equals(pane.SelectedTranslationId, StringComparison.OrdinalIgnoreCase));
        if (translation is null)
        {
            pane.ShowMessage("Translation was not found.");
            return;
        }

        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            var bible = _cache.Get(translation);
            var verses = bible.GetChapter(pane.Book, pane.Chapter);
            pane.ShowChapter(verses, _settings, translation.ShortName);
            if (verses.Count == 0)
            {
                pane.ShowMessage("No verses in this chapter.");
            }
        }
        catch (Exception ex)
        {
            pane.ShowMessage(ex.Message);
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void MainToolBarTray_OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(FitHistoryCombo, DispatcherPriority.Loaded);
    }

    /// <summary>Gives the history list the room left on the toolbar, so it is not pushed into the overflow menu.</summary>
    private void FitHistoryCombo()
    {
        if (HistoryCombo.Visibility != Visibility.Visible)
        {
            return;
        }

        const double smallest = 120;
        const double chrome = 40;

        // A toolbar only takes an item back from the overflow menu when its overflow mode changes.
        ToolBar.SetOverflowMode(HistoryCombo, OverflowMode.Never);
        HistoryCombo.Width = smallest;
        MainToolBarTray.UpdateLayout();
        var used = MainToolBar.Items.OfType<FrameworkElement>()
            .Where(item => !ReferenceEquals(item, HistoryCombo))
            .Sum(item => item.DesiredSize.Width);
        HistoryCombo.Width = Math.Clamp(MainToolBarTray.ActualWidth - used - chrome, smallest, 420);
        ToolBar.SetOverflowMode(HistoryCombo, OverflowMode.AsNeeded);
    }

    private void SyncToolbar(BibleBook book, int chapter)
    {
        _suppress = true;
        var oldTestament = book.Number <= 39;
        OldBookCombo.SelectedItem = oldTestament ? book : null;
        NewBookCombo.SelectedItem = oldTestament ? null : book;
        MarkBookCombo(OldBookFrame, OldBookCombo, oldTestament);
        MarkBookCombo(NewBookFrame, NewBookCombo, !oldTestament);
        ChapterCombo.ItemsSource = Enumerable.Range(1, book.Chapters).ToList();
        ChapterCombo.SelectedItem = chapter;
        _suppress = false;
    }

    private void BookCombo_OnFocusChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var book = BibleCatalog.Find(ActiveBook);
        if (book is null)
        {
            return;
        }

        var oldTestament = book.Number <= 39;
        MarkBookCombo(OldBookFrame, OldBookCombo, oldTestament);
        MarkBookCombo(NewBookFrame, NewBookCombo, !oldTestament);
    }

    private static void MarkBookCombo(Border frame, ComboBox combo, bool active)
    {
        var fill = new SolidColorBrush(Color.FromRgb(214, 228, 240));
        var blue = new SolidColorBrush(Color.FromRgb(47, 84, 150));
        combo.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        combo.Background = active ? fill : Brushes.White;
        combo.BorderBrush = Brushes.Transparent;
        combo.BorderThickness = new Thickness(0);
        frame.Background = active ? fill : Brushes.Transparent;
        frame.BorderBrush = blue;
        frame.BorderThickness = new Thickness(active ? 2 : 0);
        frame.Padding = new Thickness(active ? 0 : 1);
    }

    private BibleBook? SelectedToolbarBook()
    {
        if (OldBookCombo.SelectedItem is BibleBook oldBook)
        {
            return oldBook;
        }

        if (NewBookCombo.SelectedItem is BibleBook newBook)
        {
            return newBook;
        }

        return null;
    }

    private void SyncToolbarFromActivePane()
    {
        var pane = ActivePane();
        var book = BibleCatalog.Find(pane.Book);
        if (book is null)
        {
            return;
        }

        _settings.Book = pane.Book;
        _settings.Chapter = pane.Chapter;
        _settings.Verse = pane.Verse;
        SyncToolbar(book, pane.Chapter);
        SetModeTitle();
    }

    private IEnumerable<VersePane> TargetPanes()
    {
        if (_settings.LinkPanes)
        {
            return _panes;
        }

        return new[] { ActivePane() };
    }

    private VersePane ActivePane()
    {
        return _activePane ?? _panes.First();
    }

    private void ApplyOpenedTranslation(string translationId)
    {
        if (string.IsNullOrWhiteSpace(translationId) || _panes.Count == 0)
        {
            return;
        }

        // If that version is already a 성경보기 column, keep every column as-is.
        var match = _panes.FirstOrDefault(pane =>
            pane.SelectedTranslationId is string id &&
            id.Equals(translationId, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            SetActivePane(match);
            return;
        }

        // Otherwise put it in the first column.
        var first = _panes[0];
        first.SelectTranslation(translationId);
        SetActivePane(first);
    }

    private void SetActivePane(VersePane pane)
    {
        var changed = !ReferenceEquals(_activePane, pane);
        _activePane = pane;
        foreach (var other in _panes)
        {
            var active = ReferenceEquals(other, pane);
            other.SetColumnActive(active);
            if (changed && !active)
            {
                other.ClearSelection();
            }
        }

        SyncToolbarFromActivePane();
    }

    private void SwitchActiveColumn(bool forward)
    {
        if (_panes.Count <= 1)
        {
            return;
        }

        var index = _panes.IndexOf(ActivePane());
        if (index < 0)
        {
            index = 0;
        }

        var next = forward
            ? (index + 1) % _panes.Count
            : (index - 1 + _panes.Count) % _panes.Count;
        SetActivePane(_panes[next]);
        _panes[next].FocusCurrentVerse();
    }

    private void OnVerseSelected(VersePane pane)
    {
        if (pane.SelectedVerse is not { } verse)
        {
            return;
        }

        _settings.Verse = verse.Verse;
        var book = BibleCatalog.Find(verse.Book);
        StatusText.Text = book is null
            ? verse.Reference
            : $"{book.Korean} {verse.Chapter}:{verse.Verse}  {pane.SelectedTranslationName}";
        if (_verseSync)
        {
            return;
        }

        _verseSync = true;
        try
        {
            foreach (var other in _panes)
            {
                if (!ReferenceEquals(other, pane) && other.Book == verse.Book && other.Chapter == verse.Chapter)
                {
                    other.MatchCurrentVerse(verse.Verse, center: pane.SelectedByClick);
                }
            }
        }
        finally
        {
            _verseSync = false;
        }
    }

    private string? DefaultTranslation(int index)
    {
        if (index < _settings.PaneTranslations.Length)
        {
            var saved = _translations.FirstOrDefault(item =>
                item.Id.Equals(_settings.PaneTranslations[index], StringComparison.OrdinalIgnoreCase));
            if (saved is not null)
            {
                return saved.Id;
            }
        }

        if (index < PreferredTranslations.Length)
        {
            var preferred = _translations.FirstOrDefault(item =>
                item.Id.Equals(PreferredTranslations[index], StringComparison.OrdinalIgnoreCase));
            if (preferred is not null)
            {
                return preferred.Id;
            }
        }

        return _translations.Count == 0 ? null : _translations[Math.Min(index, _translations.Count - 1)].Id;
    }

    private void PushHistory()
    {
        if (_panes.Count == 0)
        {
            return;
        }

        var columns = CurrentColumns();
        var existing = _settings.History.Find(item => SameColumns(EntryColumns(item), columns));
        if (existing is null)
        {
            existing = new HistoryEntry
            {
                Started = DateTime.Now,
            };
        }

        existing.Columns = columns;
        existing.Book = columns[0].Book;
        existing.Chapter = columns[0].Chapter;
        existing.Verse = columns[0].Verse;
        _settings.History.Remove(existing);
        _settings.History.Insert(0, existing);
        if (_settings.History.Count > 100)
        {
            _settings.History.RemoveRange(100, _settings.History.Count - 100);
        }

        RebuildHistoryMenu();
    }

    private bool OpenSavedColumns()
    {
        if (_settings.History.Count == 0 || _panes.Count == 0)
        {
            return false;
        }

        var columns = EntryColumns(_settings.History[0]);
        if (columns.Count != _panes.Count)
        {
            return false;
        }

        ApplyColumns(columns);
        return true;
    }

    private void OpenHistory(HistoryEntry entry)
    {
        var columns = EntryColumns(entry);
        if (columns.Count == 0)
        {
            return;
        }

        if (_passageOpen || _searchOpen)
        {
            ShowReader();
        }

        if (columns.Count == 1)
        {
            var column = columns[0];
            NavigateTo(column.Book, column.Chapter, Math.Max(1, column.Verse));
            ActivePane().FocusCurrentVerse();
            return;
        }

        var count = Math.Clamp(columns.Count, 1, 4);
        if (_panes.Count != count)
        {
            _settings.PaneCount = count;
            _suppress = true;
            SetPaneChecks(count);
            _suppress = false;
            RebuildPanes(load: false);
        }

        ApplyColumns(columns);
        PushHistory();
        SaveSettings();
        ActivePane().FocusCurrentVerse();
    }

    private void ApplyColumns(List<HistoryColumn> columns)
    {
        for (var i = 0; i < _panes.Count && i < columns.Count; i++)
        {
            var column = columns[i];
            _panes[i].SetLocation(column.Book, column.Chapter, Math.Max(1, column.Verse));
        }

        var shown = ActivePane();
        _settings.Book = shown.Book;
        _settings.Chapter = shown.Chapter;
        _settings.Verse = shown.Verse;
        var info = BibleCatalog.Find(shown.Book);
        if (info is not null)
        {
            SyncToolbar(info, shown.Chapter);
            SetModeTitle();
            StatusText.Text = $"{info.Korean} {shown.Chapter}:{shown.Verse}  {shown.SelectedTranslationName}";
        }

        ReloadPanes();
    }

    private List<HistoryColumn> CurrentColumns()
    {
        return _panes.Select(pane => new HistoryColumn
        {
            Book = pane.Book,
            Chapter = pane.Chapter,
            Verse = pane.Verse,
        }).ToList();
    }

    private void RebuildHistoryMenu()
    {
        HistoryMenu.Items.Clear();
        var choices = _settings.History.Select(entry => new HistoryChoice
        {
            Entry = entry,
            Label = FormatHistory(entry),
        }).ToList();
        var current = _panes.Count == 0 ? [] : CurrentColumns();

        _suppress = true;
        HistoryCombo.ItemsSource = choices;
        HistoryCombo.SelectedItem = choices.FirstOrDefault(choice => SameColumns(EntryColumns(choice.Entry), current));
        _suppress = false;

        if (choices.Count == 0)
        {
            HistoryMenu.Items.Add(new MenuItem { Header = "(empty)", IsEnabled = false });
            return;
        }

        foreach (var choice in choices)
        {
            var entry = choice.Entry;
            var item = new MenuItem { Header = choice.Label, Tag = entry };
            item.Click += (_, _) => OpenHistory(entry);
            HistoryMenu.Items.Add(item);
        }
    }

    private void HistoryCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || HistoryCombo.SelectedItem is not HistoryChoice choice)
        {
            return;
        }

        OpenHistory(choice.Entry);
    }

    private static string FormatHistory(HistoryEntry entry)
    {
        var names = EntryColumns(entry).Select(column =>
        {
            var book = BibleCatalog.Find(column.Book);
            return book is null ? "?" : book.Abbr + " " + column.Chapter;
        });
        var name = string.Join(", ", names);
        return entry.Started is DateTime started
            ? name + "  " + started.ToString("yyyy-MM-dd HH:mm")
            : name;
    }

    private static List<HistoryColumn> EntryColumns(HistoryEntry entry)
    {
        entry.Columns ??= [];
        if (entry.Columns.Count > 0)
        {
            return entry.Columns;
        }

        if (entry.Book < 1 || entry.Chapter < 1)
        {
            return [];
        }

        return
        [
            new HistoryColumn
            {
                Book = entry.Book,
                Chapter = entry.Chapter,
                Verse = entry.Verse,
            },
        ];
    }

    private static bool SameColumns(IReadOnlyList<HistoryColumn> left, IReadOnlyList<HistoryColumn> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            if (left[i].Book != right[i].Book || left[i].Chapter != right[i].Chapter)
            {
                return false;
            }
        }

        return true;
    }

    private static void NormalizeHistory(AppSettings settings)
    {
        var ordered = new List<HistoryEntry>();
        for (var i = settings.History.Count - 1; i >= 0; i--)
        {
            var entry = settings.History[i];
            var columns = EntryColumns(entry);
            if (columns.Count == 0)
            {
                continue;
            }

            entry.Columns = columns;
            entry.Book = columns[0].Book;
            entry.Chapter = columns[0].Chapter;
            entry.Verse = columns[0].Verse;
            var match = ordered.Find(item => SameColumns(item.Columns, columns));
            if (match is null)
            {
                ordered.Add(entry);
                continue;
            }

            ordered.Remove(match);
            ordered.Add(match);
        }

        ordered.Reverse();
        if (ordered.Count > 100)
        {
            ordered.RemoveRange(100, ordered.Count - 100);
        }

        settings.History = ordered;
    }

    private sealed class HistoryChoice
    {
        public required HistoryEntry Entry { get; init; }

        public required string Label { get; init; }

        public override string ToString() => Label;
    }

    private void SetPaneChecks(int count)
    {
        Panes1.IsChecked = count == 1;
        Panes2.IsChecked = count == 2;
        Panes3.IsChecked = count == 3;
        Panes4.IsChecked = count == 4;
    }

    private void RememberPaneTranslations()
    {
        // Open columns first, then the saved choices of columns that are not open now.
        _settings.PaneTranslations = _panes
            .Select(pane => pane.SelectedTranslationId ?? string.Empty)
            .Concat(_settings.PaneTranslations.Skip(_panes.Count))
            .ToArray();
        _settings.LinkPanes = LinkMenu.IsChecked == true;
        _settings.VerticalLayout = VerticalMenu.IsChecked == true;
        _settings.ShowVersionName = VersionMenu.IsChecked == true;
        _settings.ShowBookName = BookNameMenu.IsChecked == true;
        _settings.BlankLine = BlankLineMenu.IsChecked == true;
    }

    private void OldBookCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || OldBookCombo.SelectedItem is not BibleBook book)
        {
            return;
        }

        NavigateTo(book.Number, 1, 1);
        ActivePane().FocusCurrentVerse();
    }

    private void NewBookCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || NewBookCombo.SelectedItem is not BibleBook book)
        {
            return;
        }

        NavigateTo(book.Number, 1, 1);
        ActivePane().FocusCurrentVerse();
    }

    private void ChapterCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || SelectedToolbarBook() is not BibleBook book || ChapterCombo.SelectedItem is not int chapter)
        {
            return;
        }

        NavigateTo(book.Number, chapter, 1);
    }

    private void PaneCount_OnClick(object sender, RoutedEventArgs e)
    {
        if (_suppress || sender is not MenuItem item || item.Tag is not string tag)
        {
            return;
        }

        _settings.PaneCount = int.Parse(tag);
        _suppress = true;
        SetPaneChecks(_settings.PaneCount);
        _suppress = false;
        RememberPaneTranslations();
        RebuildPanes();
    }

    private void Link_OnClick(object sender, RoutedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        _settings.LinkPanes = LinkMenu.IsChecked == true;
    }

    private void Vertical_OnClick(object sender, RoutedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        _settings.VerticalLayout = VerticalMenu.IsChecked == true;
        RememberPaneTranslations();
        RebuildPanes();
    }

    private void DisplayOption_OnClick(object sender, RoutedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        _settings.ShowVersionName = VersionMenu.IsChecked == true;
        _settings.ShowBookName = BookNameMenu.IsChecked == true;
        _settings.BlankLine = BlankLineMenu.IsChecked == true;
        ReloadPanes();
        RestyleFindViews();
    }

    private void FontMenu_OnSubmenuOpened(object sender, RoutedEventArgs e)
    {
        // Checking every installed font for Korean takes a moment, so do it only when asked.
        if (!_fontMenuReady)
        {
            _fontMenuReady = true;
            RebuildFontMenu();
        }
    }

    private void RebuildFontMenu()
    {
        FontMenu.Items.Clear();
        var selected = _settings.FontName;
        var fonts = Fonts.SystemFontFamilies
            .Where(SupportsHangul)
            .Select(family => new FontChoice(FontSource(family), FontDisplayName(family)))
            .Where(font => !AppFonts.IsDefault(font.Source) && !AppFonts.IsDefault(font.DisplayName))
            .GroupBy(font => font.Source, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(font => font.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        fonts.Insert(0, new FontChoice(AppFonts.DefaultName, AppFonts.DefaultName));

        if (!AppFonts.IsDefault(selected)
            && fonts.All(font => !string.Equals(font.Source, selected, StringComparison.OrdinalIgnoreCase)))
        {
            fonts.Insert(1, new FontChoice(selected, selected));
        }

        foreach (var font in fonts)
        {
            var item = new MenuItem
            {
                Header = font.DisplayName,
                Tag = font.Source,
                IsCheckable = true,
                IsChecked = IsSelectedFont(font.Source, selected),
            };
            item.Click += Font_OnClick;
            FontMenu.Items.Add(item);
        }
    }

    private static bool IsSelectedFont(string source, string selected)
    {
        if (AppFonts.IsDefault(source) || AppFonts.IsDefault(selected))
        {
            return AppFonts.IsDefault(source) && AppFonts.IsDefault(selected);
        }

        return string.Equals(source, selected, StringComparison.OrdinalIgnoreCase);
    }

    private static bool SupportsHangul(FontFamily family)
    {
        foreach (var typeface in family.GetTypefaces())
        {
            if (typeface.TryGetGlyphTypeface(out var glyph)
                && glyph.CharacterToGlyphMap.ContainsKey('가'))
            {
                return true;
            }
        }

        return false;
    }

    private static string FontSource(FontFamily family)
    {
        var source = family.Source;
        var slash = source.LastIndexOf('/');
        return slash >= 0 ? source[(slash + 1)..] : source;
    }

    private static string FontDisplayName(FontFamily family)
    {
        if (family.FamilyNames.TryGetValue(XmlLanguage.GetLanguage("ko-KR"), out var korean)
            && !string.IsNullOrWhiteSpace(korean))
        {
            return korean;
        }

        if (family.FamilyNames.TryGetValue(XmlLanguage.GetLanguage("en-US"), out var english)
            && !string.IsNullOrWhiteSpace(english))
        {
            return english;
        }

        return FontSource(family);
    }

    private sealed record FontChoice(string Source, string DisplayName);

    private void Font_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string fontName })
        {
            return;
        }

        _settings.FontName = fontName;
        foreach (MenuItem item in FontMenu.Items)
        {
            item.IsChecked = item.Tag is string name && IsSelectedFont(name, fontName);
        }

        ReloadPanes();
        RestyleFindViews();
    }

    /// <summary>Redraws both find screens after a font or heading option changes.</summary>
    private void RestyleFindViews()
    {
        SearchPanel.ApplyStyle(_settings);
        PassagePanel.Restyle(_cache, _settings);
    }

    private void FontBigger_OnClick(object sender, RoutedEventArgs e)
    {
        _settings.FontSize = Math.Min(36, _settings.FontSize + 1);
        ReloadPanes();
        RestyleFindViews();
    }

    private void FontSmaller_OnClick(object sender, RoutedEventArgs e)
    {
        _settings.FontSize = Math.Max(10, _settings.FontSize - 1);
        ReloadPanes();
        RestyleFindViews();
    }

    private void PrevChapter_OnClick(object sender, RoutedEventArgs e)
    {
        MoveChapter(-1);
    }

    private void NextChapter_OnClick(object sender, RoutedEventArgs e)
    {
        MoveChapter(1);
    }

    private void PrevBook_OnClick(object sender, RoutedEventArgs e)
    {
        MoveBook(-1);
    }

    private void NextBook_OnClick(object sender, RoutedEventArgs e)
    {
        MoveBook(1);
    }

    private void MoveChapter(int delta)
    {
        var bookNumber = ActiveBook;
        var chapter = ActiveChapter + delta;
        var book = BibleCatalog.Find(bookNumber);
        if (book is null)
        {
            return;
        }

        if (chapter < 1)
        {
            var previous = BibleCatalog.Find(bookNumber - 1);
            if (previous is null)
            {
                return;
            }

            NavigateTo(previous.Number, previous.Chapters, 1);
            return;
        }

        if (chapter > book.Chapters)
        {
            var next = BibleCatalog.Find(bookNumber + 1);
            if (next is null)
            {
                return;
            }

            NavigateTo(next.Number, 1, 1);
            return;
        }

        NavigateTo(bookNumber, chapter, 1);
    }

    private void MoveToPreviousChapterEnd()
    {
        var book = BibleCatalog.Find(ActiveBook);
        if (book is null)
        {
            return;
        }

        var chapter = ActiveChapter - 1;
        if (chapter < 1)
        {
            book = BibleCatalog.Find(book.Number - 1);
            if (book is null)
            {
                return;
            }

            chapter = book.Chapters;
        }

        NavigateTo(book.Number, chapter, LastVerseNumber(book.Number, chapter));
        ActivePane().FocusCurrentVerse();
    }

    private int LastVerseNumber(int book, int chapter)
    {
        var pane = ActivePane();
        var translation = _translations.FirstOrDefault(item =>
            item.Id.Equals(pane.SelectedTranslationId, StringComparison.OrdinalIgnoreCase));
        if (translation is null)
        {
            return 1;
        }

        var verses = _cache.Get(translation).GetChapter(book, chapter);
        return verses.Count == 0 ? 1 : verses[^1].Verse;
    }

    private void MoveBook(int delta)
    {
        var next = BibleCatalog.Find(ActiveBook + delta);
        if (next is null)
        {
            return;
        }

        NavigateTo(next.Number, 1, 1);
    }

    private void GoToReference(string text)
    {
        if (!BibleCatalog.TryParsePassage(text, out var request, out var error) || request is null)
        {
            StatusText.Text = error;
            return;
        }

        ShowPassage(request);
    }

    private void GoTo_OnClick(object sender, RoutedEventArgs e)
    {
        OpenGoTo();
    }

    private void OpenGoTo()
    {
        if (_translations.Count == 0)
        {
            return;
        }

        ShowReader();
        var dialog = new GoToWindow { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Request is null)
        {
            return;
        }

        // A range opens at its first verse.
        var part = dialog.Request.Parts[0];
        var span = part.Spans[0];
        NavigateTo(part.Book.Number, span.Chapter, span.StartVerse);
        ActivePane().FocusCurrentVerse();
    }

    private PassageRequest? _passageRequest;

    private void ShowPassage(PassageRequest request)
    {
        if (_translations.Count == 0)
        {
            return;
        }

        if (!_passageOpen)
        {
            EnterPassageMode(resetVersions: true);
        }

        var columns = PassagePanel.SelectedTranslations()
            .Select(info => (Info: info, ShortName: info.ShortName))
            .ToList();
        if (columns.Count == 0)
        {
            StatusText.Text = "번역판을 선택하십시오.";
            return;
        }

        _passageRequest = request;
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            StatusText.Text = PassagePanel.Show(_cache, columns, request, _settings);
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }

        RememberPassageFind(PassagePanel.ReferenceText, columns.Select(column => column.Info.Id).ToArray());
    }

    private void PassageMode_OnClick(object sender, RoutedEventArgs e)
    {
        if (_translations.Count == 0)
        {
            UpdateModeButtons();
            return;
        }

        if (_passageOpen)
        {
            UpdateModeButtons();
            PassagePanel.FocusReference();
            return;
        }

        EnterPassageMode(resetVersions: true);
        PassagePanel.FocusReference();
    }

    private void EnterPassageMode(bool resetVersions)
    {
        PassagePanel.EnsureReady(_translations);
        if (resetVersions)
        {
            ApplyPreferredPassageVersions();
        }

        _searchOpen = false;
        SearchPanel.Visibility = Visibility.Collapsed;
        _passageOpen = true;
        PaneHost.Visibility = Visibility.Collapsed;
        PassagePanel.Visibility = Visibility.Visible;
        SetModeTitle();
        UpdateModeButtons();
    }

    private void ApplyPreferredSearchVersions()
    {
        foreach (var set in _settings.SearchVersionSets)
        {
            if (SearchPanel.Describe(set).Length > 0)
            {
                SearchPanel.SetCheckedIds(set);
                return;
            }
        }

        SearchPanel.SetCheckedIds(ReaderVersionIds());
    }

    private void ApplySearchVersionChoice(IReadOnlyList<string> ids)
    {
        if (_translations.Count == 0)
        {
            return;
        }

        var openSearch = _searchOpen;
        if (!openSearch)
        {
            Search_OnClick(this, new RoutedEventArgs());
        }

        SearchPanel.SetCheckedIds(ids);
        if (SearchPanel.HasTerms())
        {
            SearchPanel.SearchAgain();
        }
    }

    private void RememberSearchFind(SearchFindEntry entry)
    {
        var words = entry.Words?.Where(word => word.Length > 0).ToList() ?? [];
        var versions = entry.Versions?.Where(id => id.Length > 0).ToList() ?? [];
        if (words.Count == 0 || versions.Count == 0)
        {
            return;
        }

        _settings.SearchVersionSets ??= [];
        var versionKey = string.Join("\n", versions);
        _settings.SearchVersionSets.RemoveAll(set =>
            string.Join("\n", set).Equals(versionKey, StringComparison.OrdinalIgnoreCase));
        _settings.SearchVersionSets.Insert(0, versions.ToArray());
        if (_settings.SearchVersionSets.Count > 20)
        {
            _settings.SearchVersionSets.RemoveRange(20, _settings.SearchVersionSets.Count - 20);
        }

        _settings.SearchFindHistory ??= [];
        var findKey = string.Join("\n", words) + "\n|\n" + string.Join("\n", versions);
        _settings.SearchFindHistory.RemoveAll(item =>
        {
            var key = string.Join("\n", item.Words ?? []) + "\n|\n" + string.Join("\n", item.Versions ?? []);
            return key.Equals(findKey, StringComparison.OrdinalIgnoreCase);
        });
        _settings.SearchFindHistory.Insert(0, new SearchFindEntry
        {
            Words = words,
            Versions = versions,
            Started = entry.Started ?? DateTime.Now,
        });
        if (_settings.SearchFindHistory.Count > 100)
        {
            _settings.SearchFindHistory.RemoveRange(100, _settings.SearchFindHistory.Count - 100);
        }

        SaveSettings();
        Dispatcher.BeginInvoke(new Action(RebuildSearchFindMenu));
    }

    private void ApplySearchFind(SearchFindEntry entry)
    {
        if (_translations.Count == 0)
        {
            return;
        }

        if (!_searchOpen)
        {
            Search_OnClick(this, new RoutedEventArgs());
        }

        SearchPanel.ApplyFind(entry);
    }

    private void RebuildSearchFindMenu()
    {
        var finds = _settings.SearchFindHistory ?? [];
        SearchPanel.RebuildFindList(finds);
        SearchPanel.FillFindHistoryMenu(SearchVersionMenu.Items, finds);
    }

    private void ApplyPreferredPassageVersions()
    {
        foreach (var set in _settings.PassageVersionSets)
        {
            if (DescribePassageVersions(set).Length > 0)
            {
                PassagePanel.SetCheckedIds(set);
                return;
            }
        }

        PassagePanel.SetCheckedIds(ReaderVersionIds());
    }

    private void ApplyPassageVersionChoice(IReadOnlyList<string> ids)
    {
        if (!_passageOpen)
        {
            EnterPassageMode(resetVersions: false);
        }

        PassagePanel.SetCheckedIds(ids);
        if (_passageRequest is not null)
        {
            ShowPassage(_passageRequest);
        }
    }

    private void RememberPassageFind(string reference, IReadOnlyList<string> ids)
    {
        var trimmed = (reference ?? "").Trim();
        var versions = ids.Where(id => id.Length > 0).ToList();
        if (trimmed.Length == 0 || versions.Count == 0)
        {
            return;
        }

        _settings.PassageVersionSets ??= [];
        var versionKey = string.Join("\n", versions);
        _settings.PassageVersionSets.RemoveAll(set =>
            string.Join("\n", set).Equals(versionKey, StringComparison.OrdinalIgnoreCase));
        _settings.PassageVersionSets.Insert(0, versions.ToArray());
        if (_settings.PassageVersionSets.Count > 20)
        {
            _settings.PassageVersionSets.RemoveRange(20, _settings.PassageVersionSets.Count - 20);
        }

        _settings.PassageFindHistory ??= [];
        var findKey = trimmed + "\n|\n" + string.Join("\n", versions);
        _settings.PassageFindHistory.RemoveAll(item =>
        {
            var key = (item.Reference ?? "").Trim() + "\n|\n" + string.Join("\n", item.Versions ?? []);
            return key.Equals(findKey, StringComparison.OrdinalIgnoreCase);
        });
        _settings.PassageFindHistory.Insert(0, new PassageFindEntry
        {
            Reference = trimmed,
            Versions = versions,
            Started = DateTime.Now,
        });
        if (_settings.PassageFindHistory.Count > 100)
        {
            _settings.PassageFindHistory.RemoveRange(100, _settings.PassageFindHistory.Count - 100);
        }

        SaveSettings();
        Dispatcher.BeginInvoke(new Action(RebuildPassageFindMenu));
    }

    private void ApplyPassageFind(PassageFindEntry entry)
    {
        if (_translations.Count == 0)
        {
            return;
        }

        if (!_passageOpen)
        {
            EnterPassageMode(resetVersions: false);
        }

        PassagePanel.ApplyFind(entry);
    }

    private void RebuildPassageFindMenu()
    {
        var finds = _settings.PassageFindHistory ?? [];
        PassagePanel.RebuildFindList(finds);
        PassagePanel.FillFindHistoryMenu(PassageVersionMenu.Items, finds);
    }

    private string DescribePassageVersions(IReadOnlyList<string> ids)
    {
        return PassagePanel.Describe(ids);
    }

    private string[] ReaderVersionIds()
    {
        return _panes
            .Select(pane => pane.SelectedTranslationId)
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Cast<string>()
            .ToArray();
    }

    private void Copy_OnClick(object sender, RoutedEventArgs e)
    {
        if (_searchOpen)
        {
            CopySearchSelection();
            return;
        }

        if (_passageOpen)
        {
            CopyPassageSelection();
            return;
        }

        var pane = ActivePane();
        var verses = pane.SelectedVerses;
        if (verses.Count == 0)
        {
            StatusText.Text = "성경절을 선택하지 않았습니다.";
            return;
        }

        var lines = verses.Select(verse =>
            VerseFormatter.Heading(verse, _settings.ShowBookName, _settings.ShowVersionName, pane.SelectedShortName)
            + " " + verse.Text);
        if (!TryCopy(lines))
        {
            return;
        }

        StatusText.Text = verses.Count == 1
            ? "Copied " + verses[0].Reference
            : "Copied " + verses.Count + " verses";
    }

    private void CopySearchSelection()
    {
        var lines = SearchPanel.SelectedLines();
        if (lines.Count == 0)
        {
            StatusText.Text = "성경절을 선택하지 않았습니다.";
            return;
        }

        if (!TryCopy(lines))
        {
            return;
        }

        StatusText.Text = lines.Count == 1 ? "Copied 1 verse" : "Copied " + lines.Count + " verses";
    }

    private void CopyPassageSelection()
    {
        var text = PassagePanel.SelectedText;
        if (text.Length == 0)
        {
            StatusText.Text = "성경절을 선택하지 않았습니다.";
            return;
        }

        if (TryCopy([text]))
        {
            StatusText.Text = "선택한 본문을 복사했습니다.";
        }
    }

    private bool TryCopy(IEnumerable<string> lines)
    {
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, lines));
            return true;
        }
        catch (ExternalException)
        {
            // Another program can hold the clipboard open; that must not close this one.
            StatusText.Text = "클립보드를 사용할 수 없습니다. 다시 시도하십시오.";
            return false;
        }
    }

    private void Search_OnClick(object sender, RoutedEventArgs e)
    {
        if (_translations.Count == 0)
        {
            UpdateModeButtons();
            return;
        }

        if (_searchOpen)
        {
            UpdateModeButtons();
            SearchPanel.FocusFirstWord();
            return;
        }

        SearchPanel.UseCache(_cache);
        SearchPanel.EnsureReady(_translations);
        ApplyPreferredSearchVersions();
        SearchPanel.ApplyStyle(_settings);
        _passageOpen = false;
        PassagePanel.Visibility = Visibility.Collapsed;
        _searchOpen = true;
        PaneHost.Visibility = Visibility.Collapsed;
        SearchPanel.Visibility = Visibility.Visible;
        SetModeTitle();
        UpdateModeButtons();
        SearchPanel.FocusFirstWord();
    }

    private void ShowReader_OnClick(object sender, RoutedEventArgs e)
    {
        ShowReader();
    }

    private void ShowReader()
    {
        var wasOpen = _searchOpen || _passageOpen;
        _searchOpen = false;
        _passageOpen = false;
        SearchPanel.Visibility = Visibility.Collapsed;
        PassagePanel.Visibility = Visibility.Collapsed;
        PaneHost.Visibility = Visibility.Visible;
        if (wasOpen && _panes.Count > 0)
        {
            SyncToolbarFromActivePane();
        }

        SetModeTitle();
        UpdateModeButtons();
    }

    private void SetModeTitle()
    {
        var mode = _passageOpen ? "장절로구절찾기" : _searchOpen ? "단어로구절찾기" : "성경보기";
        Title = AppTitle + " - " + mode;
    }

    private void UpdateModeButtons()
    {
        var passage = _passageOpen;
        var search = _searchOpen && !passage;
        var reader = !passage && !search;
        SetModeButton(ReaderModeButton, reader);
        SetModeButton(SearchModeButton, search);
        SetModeButton(PassageModeButton, passage);
        var nav = reader ? Visibility.Visible : Visibility.Collapsed;
        ReaderNavSeparator.Visibility = nav;
        PrevBookButton.Visibility = nav;
        PrevChapterButton.Visibility = nav;
        OldBookLabel.Visibility = nav;
        OldBookFrame.Visibility = nav;
        NewBookLabel.Visibility = nav;
        NewBookFrame.Visibility = nav;
        ChapterCombo.Visibility = nav;
        NextChapterButton.Visibility = nav;
        NextBookButton.Visibility = nav;
        HistoryLabel.Visibility = nav;
        HistoryCombo.Visibility = nav;

        // The buttons just shown have no size until the next layout.
        Dispatcher.BeginInvoke(FitHistoryCombo, DispatcherPriority.Loaded);
    }

    private static void SetModeButton(System.Windows.Controls.Primitives.ToggleButton button, bool on)
    {
        button.IsChecked = on;
        button.FontWeight = on ? FontWeights.Bold : FontWeights.Normal;
    }

    private void FocusGoto_OnClick(object sender, RoutedEventArgs e)
    {
        if (_translations.Count == 0)
        {
            return;
        }

        if (!_passageOpen)
        {
            EnterPassageMode(resetVersions: true);
        }

        PassagePanel.FocusReference();
    }

    private void OpenDataFolder_OnClick(object sender, RoutedEventArgs e)
    {
        var folder = DataLocator.FindBibleFolder();
        if (folder is null)
        {
            MessageBox.Show(this, "No .bdf files were found next to the program.", "샘물");
            return;
        }

        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
    }

    private void Exit_OnClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Help_OnClick(object sender, RoutedEventArgs e)
    {
        if (_help is null)
        {
            _help = new HelpWindow { Owner = this };
            _help.Closed += (_, _) => _help = null;
        }

        _help.Show();
        _help.Activate();
    }

    private void Window_OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_panes.Count > 0)
        {
            RememberPaneTranslations();
            PushHistory();
            var active = ActivePane();
            _settings.Book = active.Book;
            _settings.Chapter = active.Chapter;
            _settings.Verse = active.Verse;
        }

        RememberWindowPlacement();
        SaveSettings();
    }

    private void SaveSettings()
    {
        if (!SettingsStore.Save(_settings))
        {
            StatusText.Text = "설정을 저장하지 못했습니다.";
        }
    }

    private void RememberWindowPlacement()
    {
        var bounds = RestoreBounds;
        if (bounds.IsEmpty || bounds.Width < MinWidth || bounds.Height < MinHeight)
        {
            return;
        }

        _settings.WindowLeft = bounds.Left;
        _settings.WindowTop = bounds.Top;
        _settings.WindowWidth = bounds.Width;
        _settings.WindowHeight = bounds.Height;
        _settings.WindowMaximized = WindowState == WindowState.Maximized;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        RestoreWindowPlacement();
        ApplyForegroundChrome(IsActive);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        ApplyForegroundChrome(true);
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        ApplyForegroundChrome(false);
    }

    private void ApplyForegroundChrome(bool foreground)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var caption = foreground ? ColorRef(255, 255, 255) : ColorRef(188, 188, 188);
        var text = foreground ? ColorRef(48, 32, 0) : ColorRef(90, 90, 90);
        DwmSetWindowAttribute(hwnd, CaptionColor, ref caption, 4);
        DwmSetWindowAttribute(hwnd, TextColor, ref text, 4);
    }

    private static int ColorRef(byte red, byte green, byte blue)
    {
        return red | (green << 8) | (blue << 16);
    }

    private void RestoreWindowPlacement()
    {
        if (_settings.WindowLeft is not double left
            || _settings.WindowTop is not double top
            || _settings.WindowWidth is not double width
            || _settings.WindowHeight is not double height
            || width < MinWidth
            || height < MinHeight
            || !double.IsFinite(left)
            || !double.IsFinite(top))
        {
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        var center = new NativePoint
        {
            X = (int)Math.Round((left + (width / 2)) * dpi.DpiScaleX),
            Y = (int)Math.Round((top + (height / 2)) * dpi.DpiScaleY),
        };
        if (MonitorFromPoint(center, MonitorDefaultToNull) == IntPtr.Zero)
        {
            return;
        }

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = left;
        Top = top;
        Width = width;
        Height = height;
        if (_settings.WindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private const uint MonitorDefaultToNull = 0;
    private const int CaptionColor = 35;
    private const int TextColor = 36;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    private void Window_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (TryMoveFocusedVerse(e))
        {
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }

        if (e.Key is Key.D1 or Key.NumPad1)
        {
            ShowReader();
            e.Handled = true;
            return;
        }

        // The go-to box in the reader, and word search on the other screens.
        if (e.Key == Key.F && !_searchOpen && !_passageOpen)
        {
            e.Handled = true;
            OpenGoTo();
            return;
        }

        if (e.Key is Key.F or Key.D2 or Key.NumPad2)
        {
            Search_OnClick(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (e.Key is Key.G or Key.D3 or Key.NumPad3)
        {
            FocusGoto_OnClick(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (e.Key == Key.C && Keyboard.FocusedElement is not TextBox and not RichTextBox)
        {
            Copy_OnClick(this, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    private bool TryMoveFocusedVerse(KeyEventArgs e)
    {
        if (_searchOpen || _passageOpen || _panes.Count == 0)
        {
            return false;
        }

        if (e.Key == Key.Escape && !IsEditingFocused())
        {
            var cleared = false;
            foreach (var pane in _panes)
            {
                if (pane.HasSelection)
                {
                    pane.ClearSelection();
                    cleared = true;
                }
            }

            if (!cleared)
            {
                return false;
            }

            e.Handled = true;
            return true;
        }

        if (IsEditingFocused())
        {
            return false;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        var alt = (Keyboard.Modifiers & ModifierKeys.Alt) != 0;
        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        if (!ctrl && !alt && key == Key.Tab)
        {
            SwitchActiveColumn(forward: !shift);
            e.Handled = true;
            return true;
        }

        if (!ctrl && !alt && key is Key.Left or Key.Right)
        {
            UsePaneUnderFocus();
            MoveChapter(key == Key.Right ? 1 : -1);
            e.Handled = true;
            return true;
        }

        if (!alt && key is Key.PageDown or Key.PageUp)
        {
            UsePaneUnderFocus().MovePage(key == Key.PageDown ? 1 : -1);
            e.Handled = true;
            return true;
        }

        if (alt && !ctrl && key is Key.Up or Key.Down)
        {
            UsePaneUnderFocus().MoveVerseJump(key == Key.Down ? 10 : -10);
            e.Handled = true;
            return true;
        }

        if (ctrl && !alt && key is Key.Up or Key.Down)
        {
            UsePaneUnderFocus().MoveVerseToEnd(first: key == Key.Up);
            e.Handled = true;
            return true;
        }

        if (ctrl || alt || key is not (Key.Up or Key.Down))
        {
            return false;
        }

        var extend = shift;
        var column = UsePaneUnderFocus();
        if (!column.MoveVerse(key == Key.Down ? 1 : -1, extend, snapToTop: false) && !extend)
        {
            if (key == Key.Up)
            {
                MoveToPreviousChapterEnd();
            }
            else
            {
                column.PulseCurrentVerse();
            }
        }
        e.Handled = true;
        return true;
    }

    private VersePane UsePaneUnderFocus()
    {
        var pane = PaneUnderFocus() ?? ActivePane();
        if (!ReferenceEquals(_activePane, pane))
        {
            SetActivePane(pane);
        }

        return pane;
    }

    private static bool IsEditingFocused()
    {
        return Keyboard.FocusedElement is DependencyObject focused && IsInsideInput(focused);
    }

    private static VersePane? PaneUnderFocus()
    {
        if (Keyboard.FocusedElement is not DependencyObject focused)
        {
            return null;
        }

        for (DependencyObject? node = focused; node is not null; node = NextParent(node))
        {
            if (node is VersePane pane)
            {
                return pane;
            }
        }

        return null;
    }

    private static bool IsInsideInput(DependencyObject start)
    {
        for (DependencyObject? node = start; node is not null; node = NextParent(node))
        {
            if (node is TextBox or RichTextBox or ComboBox or ComboBoxItem or MenuItem or Menu)
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? NextParent(DependencyObject node)
    {
        return VisualTreeHelper.GetParent(node) ?? LogicalTreeHelper.GetParent(node);
    }
}
