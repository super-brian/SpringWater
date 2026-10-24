using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Bethlehem;

public partial class MainWindow : Window, IBibleHost
{
    private static readonly string[] PreferredTranslations = ["kornkrv", "kordob", "engNASB", "engNLT", "ENGKJV", "Korhrv"];

    private readonly AppSettings _settings;
    private readonly BibleCache _cache = new();
    private readonly List<VersePane> _panes = [];
    private readonly List<TranslationInfo> _translations = [];
    private VersePane? _activePane;
    private bool _suppress;
    private bool _scrollSync;
    private bool _searchOpen;

    public MainWindow()
    {
        _settings = SettingsStore.Load();
        InitializeComponent();
        SearchPanel.StatusChanged += (_, text) => StatusText.Text = text;
        SearchPanel.VerseChosen += (_, verse) =>
        {
            ShowReader();
            NavigateTo(verse.Book, verse.Chapter, verse.Verse);
        };
        BookCombo.ItemsSource = BibleCatalog.Books;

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
        NavigateTo(_settings.Book, _settings.Chapter, _settings.Verse, recordHistory: false);
        StatusText.Text = _translations.Count == 0
            ? "BethlehemOld folder with .bdf files was not found."
            : $"Loaded {_translations.Count} translations from {folder}";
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
            PushHistory(book, chapter, verse);
        }

        Title = $"Bethlehem - {info.Abbr} {chapter}";
        var active = ActivePane();
        StatusText.Text = $"{info.Korean} {chapter}:{verse}  {active.SelectedTranslationName}";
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
            pane.TopVerseChanged += (_, verse) => SyncScroll(pane, verse);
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
        if (load)
        {
            ReloadPanes();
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

    private void SyncToolbar(BibleBook book, int chapter)
    {
        _suppress = true;
        BookCombo.SelectedItem = book;
        ChapterCombo.ItemsSource = Enumerable.Range(1, book.Chapters).ToList();
        ChapterCombo.SelectedItem = chapter;
        _suppress = false;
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
        Title = $"Bethlehem - {book.Abbr} {pane.Chapter}";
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

    private void SetActivePane(VersePane pane)
    {
        _activePane = pane;
        SyncToolbarFromActivePane();
    }

    private void SyncScroll(VersePane source, int verse)
    {
        if (_scrollSync || _panes.Count < 2)
        {
            return;
        }

        _scrollSync = true;
        try
        {
            foreach (var pane in _panes)
            {
                if (!ReferenceEquals(pane, source))
                {
                    pane.AlignTopVerse(verse);
                }
            }
        }
        finally
        {
            _scrollSync = false;
        }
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

    private void PushHistory(int book, int chapter, int verse)
    {
        _settings.History.RemoveAll(item => item.Book == book && item.Chapter == chapter && item.Verse == verse);
        _settings.History.Insert(0, new HistoryEntry { Book = book, Chapter = chapter, Verse = verse });
        if (_settings.History.Count > 30)
        {
            _settings.History.RemoveRange(30, _settings.History.Count - 30);
        }

        RebuildHistoryMenu();
    }

    private void RebuildHistoryMenu()
    {
        HistoryMenu.Items.Clear();
        if (_settings.History.Count == 0)
        {
            HistoryMenu.Items.Add(new MenuItem { Header = "(empty)", IsEnabled = false });
            return;
        }

        foreach (var entry in _settings.History.Take(20))
        {
            var book = BibleCatalog.Find(entry.Book);
            var item = new MenuItem
            {
                Header = book is null ? "?" : $"{book.Abbr} {entry.Chapter}:{entry.Verse}",
                Tag = entry,
            };
            item.Click += (_, _) => NavigateTo(entry.Book, entry.Chapter, entry.Verse);
            HistoryMenu.Items.Add(item);
        }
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
        _settings.PaneTranslations = _panes
            .Select(pane => pane.SelectedTranslationId ?? string.Empty)
            .ToArray();
        _settings.LinkPanes = LinkMenu.IsChecked == true;
        _settings.VerticalLayout = VerticalMenu.IsChecked == true;
        _settings.ShowVersionName = VersionMenu.IsChecked == true;
        _settings.ShowBookName = BookNameMenu.IsChecked == true;
        _settings.BlankLine = BlankLineMenu.IsChecked == true;
    }

    private void BookCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || BookCombo.SelectedItem is not BibleBook book)
        {
            return;
        }

        NavigateTo(book.Number, 1, 1);
    }

    private void ChapterCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || BookCombo.SelectedItem is not BibleBook book || ChapterCombo.SelectedItem is not int chapter)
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
    }

    private void Font_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string fontName })
        {
            return;
        }

        _settings.FontName = fontName;
        ReloadPanes();
    }

    private void FontBigger_OnClick(object sender, RoutedEventArgs e)
    {
        _settings.FontSize = Math.Min(36, _settings.FontSize + 1);
        ReloadPanes();
    }

    private void FontSmaller_OnClick(object sender, RoutedEventArgs e)
    {
        _settings.FontSize = Math.Max(10, _settings.FontSize - 1);
        ReloadPanes();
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

    private void MoveBook(int delta)
    {
        var next = BibleCatalog.Find(ActiveBook + delta);
        if (next is null)
        {
            return;
        }

        NavigateTo(next.Number, 1, 1);
    }

    private void Goto_OnClick(object sender, RoutedEventArgs e)
    {
        GoToReference();
    }

    private void GotoBox_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        GoToReference();
        e.Handled = true;
    }

    private void GoToReference()
    {
        if (!BibleCatalog.TryParseReference(GotoBox.Text, out var book, out var chapter, out var verse))
        {
            StatusText.Text = "성경절의 입력 형식이 틀렸습니다. 예: 요3:16, 창 1:1, John 3:16";
            return;
        }

        NavigateTo(book, chapter, verse);
    }

    private void Copy_OnClick(object sender, RoutedEventArgs e)
    {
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
        Clipboard.SetText(string.Join(Environment.NewLine, lines));
        StatusText.Text = verses.Count == 1
            ? "Copied " + verses[0].Reference
            : "Copied " + verses.Count + " verses";
    }

    private void Search_OnClick(object sender, RoutedEventArgs e)
    {
        if (_translations.Count == 0)
        {
            return;
        }

        if (_searchOpen)
        {
            SearchPanel.FocusFirstWord();
            return;
        }

        var selected = _panes
            .Select(pane => pane.SelectedTranslationId)
            .Where(id => !string.IsNullOrEmpty(id))
            .Cast<string>()
            .ToArray();
        SearchPanel.UseCache(_cache);
        SearchPanel.EnsureReady(_translations, selected);
        SearchPanel.ApplyStyle(_settings);
        _searchOpen = true;
        PaneHost.Visibility = Visibility.Collapsed;
        SearchPanel.Visibility = Visibility.Visible;
        Title = "Bethlehem - 성구찾기";
        SearchPanel.FocusFirstWord();
    }

    private void ShowReader_OnClick(object sender, RoutedEventArgs e)
    {
        ShowReader();
    }

    private void ShowReader()
    {
        if (!_searchOpen)
        {
            return;
        }

        _searchOpen = false;
        SearchPanel.Visibility = Visibility.Collapsed;
        PaneHost.Visibility = Visibility.Visible;
        if (_panes.Count > 0)
        {
            SyncToolbarFromActivePane();
        }
    }

    private void FocusGoto_OnClick(object sender, RoutedEventArgs e)
    {
        GotoBox.Focus();
        GotoBox.SelectAll();
    }

    private void OpenDataFolder_OnClick(object sender, RoutedEventArgs e)
    {
        var folder = DataLocator.FindBibleFolder();
        if (folder is null)
        {
            MessageBox.Show(this, "BethlehemOld folder was not found.", "Bethlehem");
            return;
        }

        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
    }

    private void Exit_OnClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_panes.Count > 0)
        {
            RememberPaneTranslations();
            var active = ActivePane();
            _settings.Book = active.Book;
            _settings.Chapter = active.Chapter;
            _settings.Verse = active.Verse;
        }

        SettingsStore.Save(_settings);
    }

    private void Window_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }

        if (e.Key == Key.F)
        {
            Search_OnClick(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (e.Key == Key.G)
        {
            FocusGoto_OnClick(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (e.Key == Key.C && Keyboard.FocusedElement is not TextBox)
        {
            Copy_OnClick(this, new RoutedEventArgs());
            e.Handled = true;
        }
    }
}
