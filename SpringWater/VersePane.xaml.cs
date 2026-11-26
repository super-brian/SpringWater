using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SpringWater;

public partial class VersePane : UserControl
{
    // Pane backgrounds from BethlehemOld bthlhm.opt, values 0 through 3.
    private static readonly Color[] PaneColors =
    [
        Color.FromRgb(0xF3, 0xFD, 0xEE),
        Color.FromRgb(0xEA, 0xFB, 0xFD),
        Color.FromRgb(0xFD, 0xF1, 0xE1),
        Color.FromRgb(0xFE, 0xEF, 0xFC),
    ];

    private static readonly SolidColorBrush CurrentHeaderBrush = Freeze(Color.FromRgb(255, 239, 176));

    private readonly List<VerseRow> _rows = [];
    private VerseRow? _currentRow;
    private int _pulseVersion;
    private VerseEntry? _current;
    private int _anchorIndex;
    private int _suspendScroll;
    private bool _allowBringIntoView;
    private int _scrollHookTries;
    private bool _scrollHooked;
    private bool _suppress;
    private bool _blankLine;
    private SolidColorBrush _columnBrush = Freeze(PaneColors[0]);

    public VersePane()
    {
        InitializeComponent();
        VerseList.SelectionChanged += (_, _) => MarkGrouped();
        VerseList.PreviewMouseWheel += VerseList_OnPreviewMouseWheel;
        VerseList.RequestBringIntoView += VerseList_OnRequestBringIntoView;
        Loaded += (_, _) => HookScroll();
    }

    public event EventHandler? TranslationChanged;

    public event EventHandler? Activated;

    public event EventHandler? VerseSelected;

    public event EventHandler<int>? TopVerseChanged;

    public int Book { get; private set; } = 1;

    public int Chapter { get; private set; } = 1;

    public int Verse { get; private set; } = 1;

    public string? SelectedTranslationId =>
        TranslationCombo.SelectedItem is TranslationInfo info ? info.Id : null;

    public string SelectedTranslationName =>
        TranslationCombo.SelectedItem is TranslationInfo info ? info.DisplayName : string.Empty;

    public string SelectedShortName =>
        TranslationCombo.SelectedItem is TranslationInfo info ? info.ShortName : string.Empty;

    public bool HasSelection => VerseList.SelectedItems.Count > 0;

    public VerseEntry? SelectedVerse => _current;

    public IReadOnlyList<VerseEntry> SelectedVerses =>
        _rows.Where(row => row.Entry is not null && VerseList.SelectedItems.Contains(row))
            .Select(row => row.Entry!)
            .ToList();

    public void SetColumnAppearance(int index, bool verticalSplit, bool showDivider)
    {
        var color = PaneColors[index % PaneColors.Length];
        _columnBrush = Freeze(color);
        Background = _columnBrush;
        ColumnHeader.Background = _columnBrush;
        BorderBrush = Freeze(Color.FromArgb(48, 60, 60, 60));
        BorderThickness = new Thickness(0, 1, verticalSplit && showDivider ? 1 : 0, 1);
    }

    public void BindTranslations(IReadOnlyList<TranslationInfo> translations, string? selectedId)
    {
        _suppress = true;
        TranslationCombo.ItemsSource = translations;
        TranslationCombo.SelectedItem = translations.FirstOrDefault(item =>
            item.Id.Equals(selectedId, StringComparison.OrdinalIgnoreCase))
            ?? translations.FirstOrDefault();
        _suppress = false;
    }

    public bool SelectTranslation(string translationId)
    {
        if (TranslationCombo.ItemsSource is not IEnumerable<TranslationInfo> translations)
        {
            return false;
        }

        var match = translations.FirstOrDefault(item =>
            item.Id.Equals(translationId, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            return false;
        }

        if (ReferenceEquals(TranslationCombo.SelectedItem, match))
        {
            return false;
        }

        TranslationCombo.SelectedItem = match;
        return true;
    }

    public void SetLocation(int book, int chapter, int verse)
    {
        Book = book;
        Chapter = chapter;
        Verse = verse;
        var info = BibleCatalog.Find(book);
        LocationText.Text = info is null ? string.Empty : $"{info.Abbr} {chapter}";
    }

    public void SetColumnActive(bool active)
    {
        ColumnHeader.Background = active ? CurrentHeaderBrush : _columnBrush;
    }

    public void ApplyStyle(AppSettings settings)
    {
        _blankLine = settings.BlankLine;
        VerseList.FontFamily = new FontFamily(settings.FontName);
        VerseList.FontSize = settings.FontSize;
        VerseList.Padding = new Thickness(settings.Indent, 4, 8, 4);
        var style = new Style(typeof(ListBoxItem), (Style)FindResource("VerseItem"));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, settings.BlankLine ? 10 : 0)));
        VerseList.ItemContainerStyle = style;
    }

    public void ShowChapter(IReadOnlyList<VerseEntry> verses, AppSettings settings, string versionName)
    {
        ApplyStyle(settings);
        _suspendScroll++;
        _rows.Clear();
        foreach (var verse in verses)
        {
            _rows.Add(new VerseRow(
                verse,
                VerseFormatter.Heading(verse, settings.ShowBookName, settings.ShowVersionName, versionName) + " " + verse.Text));
        }

        VerseList.ItemsSource = null;
        VerseList.ItemsSource = _rows;

        var match = _rows.FirstOrDefault(row => row.Entry?.Verse == Verse)
            ?? _rows.LastOrDefault();
        if (match?.Entry is not { } entry)
        {
            SetCurrentRow(null);
            _anchorIndex = 0;
            Dispatcher.BeginInvoke(ReleaseScrollSuspend, DispatcherPriority.Background);
            return;
        }

        Verse = entry.Verse;
        VerseList.SelectedItems.Clear();
        SetCurrentRow(match);
        _anchorIndex = _rows.IndexOf(match);
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                EnsureRowFullyVisible(match);
            }
            finally
            {
                ReleaseScrollSuspend();
            }
        }, DispatcherPriority.Loaded);
    }

    public void ShowMessage(string message)
    {
        _suspendScroll++;
        _rows.Clear();
        SetCurrentRow(null);
        _anchorIndex = 0;
        VerseList.ItemsSource = null;
        VerseList.ItemsSource = new[] { new VerseRow(null, message) };
        Dispatcher.BeginInvoke(ReleaseScrollSuspend, DispatcherPriority.Background);
    }

    private void TranslationCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        TranslationChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Pane_OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
    }

    private void VerseList_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(VerseList, source) is not ListBoxItem item)
        {
            return;
        }

        if (item.DataContext is not VerseRow row || row.Entry is null)
        {
            return;
        }

        var index = _rows.IndexOf(row);
        if (index < 0)
        {
            return;
        }

        var modifiers = Keyboard.Modifiers;
        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            AddRange(_anchorIndex, index);
        }
        else if ((modifiers & ModifierKeys.Control) != 0)
        {
            AddRow(row);
            _anchorIndex = index;
        }
        else
        {
            VerseList.SelectedItems.Clear();
            VerseList.SelectedItems.Add(row);
            _anchorIndex = index;
        }

        Verse = row.Entry.Verse;
        SetCurrentRow(row);
        FocusRow(row);
        VerseSelected?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    public void MovePage(int direction)
    {
        if (direction == 0 || _rows.Count == 0)
        {
            return;
        }

        var index = IndexOfVerse(Verse);
        if (index < 0)
        {
            index = Math.Clamp(_anchorIndex, 0, _rows.Count - 1);
        }

        if (index < 0 || _rows[index].Entry is null)
        {
            return;
        }

        var next = Math.Clamp(index + (direction < 0 ? -1 : 1) * VisibleVerseCount(), 0, _rows.Count - 1);
        while (next > 0 && _rows[next].Entry is null)
        {
            next--;
        }

        if (next == index || _rows[next].Entry is null)
        {
            return;
        }

        MoveVerse(next - index, extendRange: false, snapToTop: true);
    }

    public bool MoveVerse(int delta, bool extendRange, bool snapToTop)
    {
        if (delta == 0 || _rows.Count == 0)
        {
            return false;
        }

        var index = IndexOfVerse(Verse);
        if (index < 0)
        {
            index = Math.Clamp(_anchorIndex, 0, _rows.Count - 1);
        }

        if (index < 0 || _rows[index].Entry is null)
        {
            return false;
        }

        var next = index + delta;
        if (next < 0 || next >= _rows.Count || _rows[next].Entry is not { } entry)
        {
            return false;
        }

        var row = _rows[next];
        if (extendRange)
        {
            AddRange(_anchorIndex, next);
        }

        Verse = entry.Verse;
        SetCurrentRow(row);
        if (snapToTop)
        {
            ScrollRowIntoView(row);
            VerseList.UpdateLayout();
            SnapRowToTop(row);
        }
        else
        {
            EnsureRowFullyVisible(row);
        }

        FocusRow(row);
        VerseSelected?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void MoveVerseJump(int delta)
    {
        if (delta == 0 || _rows.Count == 0)
        {
            return;
        }

        var index = IndexOfVerse(Verse);
        if (index < 0)
        {
            index = Math.Clamp(_anchorIndex, 0, _rows.Count - 1);
        }

        if (index < 0 || _rows[index].Entry is null)
        {
            return;
        }

        var next = Math.Clamp(index + delta, 0, _rows.Count - 1);
        while (next > 0 && _rows[next].Entry is null)
        {
            next--;
        }

        if (next == index || _rows[next].Entry is null)
        {
            return;
        }

        MoveVerse(next - index, extendRange: false, snapToTop: false);
    }

    public void MoveVerseToEnd(bool first)
    {
        if (_rows.Count == 0)
        {
            return;
        }

        var index = IndexOfVerse(Verse);
        if (index < 0)
        {
            index = Math.Clamp(_anchorIndex, 0, _rows.Count - 1);
        }

        if (index < 0 || _rows[index].Entry is null)
        {
            return;
        }

        var next = first ? 0 : _rows.Count - 1;
        while (next > 0 && _rows[next].Entry is null)
        {
            next--;
        }

        if (next == index || _rows[next].Entry is null)
        {
            return;
        }

        MoveVerse(next - index, extendRange: false, snapToTop: false);
    }

    public void PulseCurrentVerse()
    {
        if (_currentRow is null)
        {
            return;
        }

        if (VerseList.ItemContainerGenerator.ContainerFromItem(_currentRow) is not ListBoxItem item)
        {
            ScrollRowIntoView(_currentRow);
            VerseList.UpdateLayout();
            if (VerseList.ItemContainerGenerator.ContainerFromItem(_currentRow) is not ListBoxItem generated)
            {
                return;
            }

            item = generated;
        }

        if (item.Template.FindName("RowFill", item) is not Border fill)
        {
            return;
        }

        var grouped = _currentRow.IsGrouped;
        var from = grouped ? Color.FromRgb(122, 58, 150) : Color.FromRgb(196, 138, 0);
        var to = grouped ? Color.FromRgb(232, 210, 246) : Color.FromRgb(255, 239, 176);
        var brush = new SolidColorBrush(from);
        fill.Background = brush;
        var version = ++_pulseVersion;
        var animation = new ColorAnimation(from, to, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop,
        };
        animation.Completed += (_, _) =>
        {
            if (version == _pulseVersion)
            {
                fill.ClearValue(Border.BackgroundProperty);
            }
        };
        brush.BeginAnimation(SolidColorBrush.ColorProperty, animation);
    }

    private int VisibleVerseCount()
    {
        if (FindScrollViewer(VerseList) is not ScrollViewer viewer || viewer.ViewportHeight <= 1)
        {
            return 1;
        }

        var count = 0;
        foreach (var row in _rows)
        {
            if (row.Entry is null)
            {
                continue;
            }

            if (VerseList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem item)
            {
                continue;
            }

            if (!TryOffsetInViewer(item, viewer, out var y))
            {
                continue;
            }

            if (y + item.ActualHeight <= 1 || y >= viewer.ViewportHeight - 1)
            {
                continue;
            }

            count++;
        }

        return Math.Max(1, count);
    }

    private int IndexOfVerse(int verse)
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Entry?.Verse == verse)
            {
                return i;
            }
        }

        return -1;
    }

    public void FocusCurrentVerse()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_currentRow is null)
            {
                VerseList.Focus();
                return;
            }

            FocusRow(_currentRow);
        }, DispatcherPriority.ContextIdle);
    }

    private void FocusRow(VerseRow row)
    {
        var item = VerseList.ItemContainerGenerator.ContainerFromItem(row) as ListBoxItem;
        if (item is null)
        {
            ScrollRowIntoView(row);
            VerseList.UpdateLayout();
            item = VerseList.ItemContainerGenerator.ContainerFromItem(row) as ListBoxItem;
        }

        if (item is not null)
        {
            item.Focus();
            return;
        }

        VerseList.Focus();
    }

    private void HookScroll()
    {
        if (_scrollHooked)
        {
            return;
        }

        VerseList.ApplyTemplate();
        if (FindScrollViewer(VerseList) is not ScrollViewer viewer)
        {
            if (_scrollHookTries++ < 5)
            {
                Dispatcher.BeginInvoke(HookScroll, DispatcherPriority.Loaded);
            }

            return;
        }

        _scrollHooked = true;
        viewer.ScrollChanged += (_, e) =>
        {
            if (_suspendScroll > 0 || e.VerticalChange == 0)
            {
                return;
            }

            if (TopVerseNumber() is not int verse)
            {
                return;
            }

            TopVerseChanged?.Invoke(this, verse);
        };
    }

    private void VerseList_OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || FindScrollViewer(VerseList) is not ScrollViewer viewer)
        {
            return;
        }

        var lines = SystemParameters.WheelScrollLines;
        if (lines == 0 || e.Delta == 0)
        {
            return;
        }

        var notches = e.Delta / 120.0;
        var distance = lines < 0
            ? notches * viewer.ViewportHeight
            : notches * lines * Math.Max(16, VerseList.FontSize);
        var target = viewer.VerticalOffset - distance;
        var max = Math.Max(0, viewer.ExtentHeight - viewer.ViewportHeight);
        target = Math.Clamp(target, 0, max);
        e.Handled = true;
        if (Math.Abs(viewer.VerticalOffset - target) < 0.5)
        {
            return;
        }

        _suspendScroll++;
        viewer.ScrollToVerticalOffset(target);
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                if (Math.Abs(viewer.VerticalOffset - target) > 0.5)
                {
                    viewer.ScrollToVerticalOffset(target);
                }
            }
            finally
            {
                ReleaseScrollSuspend();
                if (TopVerseNumber() is int verse)
                {
                    TopVerseChanged?.Invoke(this, verse);
                }
            }
        }, DispatcherPriority.ContextIdle);
    }

    private void VerseList_OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        if (!_allowBringIntoView)
        {
            e.Handled = true;
        }
    }

    private void EnsureRowFullyVisible(VerseRow row)
    {
        RevealRow(row);
        Dispatcher.BeginInvoke(() =>
        {
            if (ReferenceEquals(_currentRow, row))
            {
                RevealRow(row);
            }
        }, DispatcherPriority.Loaded);
    }

    private void RevealRow(VerseRow row)
    {
        var item = VerseList.ItemContainerGenerator.ContainerFromItem(row) as ListBoxItem;
        if (item is null)
        {
            ScrollRowIntoView(row);
            VerseList.UpdateLayout();
            item = VerseList.ItemContainerGenerator.ContainerFromItem(row) as ListBoxItem;
        }

        if (item is null
            || FindScrollViewer(VerseList) is not ScrollViewer viewer
            || !TryOffsetInViewer(item, viewer, out var y)
            || !TryVisibleBand(viewer, out var top, out var bottom))
        {
            return;
        }

        var height = item.ActualHeight;
        if (height <= 0 || bottom - top <= 1)
        {
            return;
        }

        double delta;
        if (height >= bottom - top || y < top)
        {
            delta = y - top;
        }
        else if (y + height > bottom)
        {
            delta = y + height - bottom;
        }
        else
        {
            return;
        }

        if (Math.Abs(delta) < 0.5)
        {
            return;
        }

        viewer.ScrollToVerticalOffset(Math.Max(0, viewer.VerticalOffset + delta));
    }

    private static bool TryVisibleBand(ScrollViewer viewer, out double top, out double bottom)
    {
        const double edge = 2;
        if (FindPresenter(viewer) is ScrollContentPresenter presenter
            && presenter.ActualHeight > 1
            && TryOffsetInViewer(presenter, viewer, out var origin))
        {
            top = origin + edge;
            bottom = origin + presenter.ActualHeight - edge;
            return bottom > top;
        }

        top = viewer.Padding.Top + edge;
        bottom = viewer.Padding.Top + viewer.ViewportHeight - edge;
        return bottom > top;
    }

    private void ScrollRowIntoView(VerseRow row)
    {
        _allowBringIntoView = true;
        try
        {
            VerseList.ScrollIntoView(row);
            VerseList.UpdateLayout();
            if (VerseList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem item
                || FindScrollViewer(VerseList) is not ScrollViewer viewer
                || !TryOffsetInViewer(item, viewer, out var y)
                || y >= 2
                || viewer.VerticalOffset <= 0)
            {
                return;
            }

            viewer.ScrollToVerticalOffset(Math.Max(0, viewer.VerticalOffset - (2 - y)));
        }
        finally
        {
            _allowBringIntoView = false;
        }
    }

    private void ReleaseScrollSuspend()
    {
        if (_suspendScroll > 0)
        {
            _suspendScroll--;
        }
    }

    private int? TopVerseNumber()
    {
        if (FindScrollViewer(VerseList) is not ScrollViewer viewer)
        {
            return null;
        }

        VerseRow? best = null;
        var bestY = double.PositiveInfinity;
        foreach (var row in _rows)
        {
            if (row.Entry is null)
            {
                continue;
            }

            if (VerseList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem item)
            {
                continue;
            }

            if (!TryOffsetInViewer(item, viewer, out var y) || y + item.ActualHeight <= 1 || y >= bestY)
            {
                continue;
            }

            bestY = y;
            best = row;
        }

        return best?.Entry?.Verse;
    }

    private void SnapRowToTop(VerseRow row)
    {
        if (VerseList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem item)
        {
            ScrollRowIntoView(row);
            VerseList.UpdateLayout();
            if (VerseList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem realized)
            {
                return;
            }

            item = realized;
        }

        if (FindScrollViewer(VerseList) is not ScrollViewer viewer || !TryOffsetInViewer(item, viewer, out var y))
        {
            return;
        }

        if (Math.Abs(y) < 1.5)
        {
            return;
        }

        viewer.ScrollToVerticalOffset(viewer.VerticalOffset + y);
    }

    private static bool TryOffsetInViewer(Visual item, Visual viewer, out double y)
    {
        try
        {
            y = item.TransformToAncestor(viewer).Transform(new Point(0, 0)).Y;
            return true;
        }
        catch (InvalidOperationException)
        {
            y = 0;
            return false;
        }
    }

    private static ScrollContentPresenter? FindPresenter(DependencyObject root)
    {
        if (root is ScrollContentPresenter presenter)
        {
            return presenter;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var found = FindPresenter(VisualTreeHelper.GetChild(root, i));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        if (root is ScrollViewer viewer)
        {
            return viewer;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var found = FindScrollViewer(VisualTreeHelper.GetChild(root, i));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private void AddRow(VerseRow row)
    {
        if (!VerseList.SelectedItems.Contains(row))
        {
            VerseList.SelectedItems.Add(row);
        }
    }

    private void AddRange(int from, int to)
    {
        if (_rows.Count == 0)
        {
            return;
        }

        var start = Math.Clamp(Math.Min(from, to), 0, _rows.Count - 1);
        var end = Math.Clamp(Math.Max(from, to), 0, _rows.Count - 1);
        for (var i = start; i <= end; i++)
        {
            if (_rows[i].Entry is not null)
            {
                AddRow(_rows[i]);
            }
        }
    }

    public void ClearSelection()
    {
        if (VerseList.SelectedItems.Count == 0)
        {
            return;
        }

        VerseList.SelectedItems.Clear();
        MarkGrouped();
    }

    public void MatchCurrentVerse(int verse)
    {
        VerseRow? row = null;
        for (var i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Entry?.Verse == verse)
            {
                row = _rows[i];
                break;
            }
        }

        if (row is null)
        {
            return;
        }

        ClearSelection();
        Verse = verse;
        SetCurrentRow(row);
        EnsureRowFullyVisible(row);
    }

    private void SetCurrentRow(VerseRow? row)
    {
        if (!ReferenceEquals(_currentRow, row) && _currentRow is not null)
        {
            _currentRow.IsCurrent = false;
            _currentRow.IsGrouped = false;
        }

        _currentRow = row;
        _current = row?.Entry;
        if (row is not null)
        {
            row.IsCurrent = true;
        }

        MarkGrouped();
    }

    private void MarkGrouped()
    {
        if (_currentRow is not null)
        {
            _currentRow.IsGrouped = VerseList.SelectedItems.Contains(_currentRow);
        }

        RefreshJoins();
    }

    private void RefreshJoins()
    {
        var chosen = new HashSet<VerseRow>();
        foreach (var item in VerseList.SelectedItems)
        {
            if (item is VerseRow selected && selected.Entry is not null)
            {
                chosen.Add(selected);
            }
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            var selected = chosen.Contains(row);
            row.JoinAbove = selected && !_blankLine && i > 0 && chosen.Contains(_rows[i - 1]);
            row.JoinBelow = selected && !_blankLine && i + 1 < _rows.Count && chosen.Contains(_rows[i + 1]);
        }
    }

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private sealed class VerseRow : INotifyPropertyChanged
    {
        private bool _isCurrent;
        private bool _isGrouped;
        private bool _joinAbove;
        private bool _joinBelow;

        public VerseRow(VerseEntry? entry, string display)
        {
            Entry = entry;
            Display = display;
        }

        public VerseEntry? Entry { get; }

        public string Display { get; }

        public bool IsCurrent
        {
            get => _isCurrent;
            set
            {
                if (_isCurrent == value)
                {
                    return;
                }

                _isCurrent = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCurrent)));
            }
        }

        public bool IsGrouped
        {
            get => _isGrouped;
            set
            {
                if (_isGrouped == value)
                {
                    return;
                }

                _isGrouped = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsGrouped)));
            }
        }

        public bool JoinAbove
        {
            get => _joinAbove;
            set => SetFlag(ref _joinAbove, value, nameof(JoinAbove));
        }

        public bool JoinBelow
        {
            get => _joinBelow;
            set => SetFlag(ref _joinBelow, value, nameof(JoinBelow));
        }

        private void SetFlag(ref bool field, bool value, string name)
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
