using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bethlehem;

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

    private readonly List<VerseRow> _rows = [];
    private VerseEntry? _current;
    private int _anchorIndex;
    private int _suspendScroll;
    private int _scrollHookTries;
    private bool _scrollHooked;
    private bool _suppress;

    public VersePane()
    {
        InitializeComponent();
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

    public VerseEntry? SelectedVerse => _current;

    public IReadOnlyList<VerseEntry> SelectedVerses =>
        _rows.Where(row => row.Entry is not null && VerseList.SelectedItems.Contains(row))
            .Select(row => row.Entry!)
            .ToList();

    public void SetColumnAppearance(int index, bool verticalSplit, bool showDivider)
    {
        var color = PaneColors[index % PaneColors.Length];
        Background = Freeze(color);
        ColumnHeader.Background = Freeze(Darken(color, 0.08));
        BorderBrush = Freeze(Color.FromArgb(48, 60, 60, 60));
        BorderThickness = showDivider
            ? verticalSplit ? new Thickness(0, 0, 1, 0) : new Thickness(0, 0, 0, 1)
            : new Thickness(0);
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

    public void SetLocation(int book, int chapter, int verse)
    {
        Book = book;
        Chapter = chapter;
        Verse = verse;
        var info = BibleCatalog.Find(book);
        LocationText.Text = info is null ? string.Empty : $"{info.Abbr} {chapter}";
    }

    public void ApplyStyle(AppSettings settings)
    {
        VerseList.FontFamily = new FontFamily(settings.FontName);
        VerseList.FontSize = settings.FontSize;
        VerseList.Padding = new Thickness(settings.Indent, 4, 8, 4);
        var style = new Style(typeof(ListBoxItem));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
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
            _current = null;
            _anchorIndex = 0;
            Dispatcher.BeginInvoke(ReleaseScrollSuspend, DispatcherPriority.Background);
            return;
        }

        Verse = entry.Verse;
        _current = entry;
        _anchorIndex = _rows.IndexOf(match);
        VerseList.SelectedItems.Clear();
        VerseList.SelectedItems.Add(match);
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                VerseList.ScrollIntoView(match);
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
        _current = null;
        _anchorIndex = 0;
        VerseList.ItemsSource = null;
        VerseList.ItemsSource = new[] { new VerseRow(null, message) };
        Dispatcher.BeginInvoke(ReleaseScrollSuspend, DispatcherPriority.Background);
    }

    public void AlignTopVerse(int verse)
    {
        var row = RowForVerse(verse);
        if (row is null || IsRowAtTop(row))
        {
            return;
        }

        _suspendScroll++;
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                SnapRowToTop(row);
            }
            finally
            {
                ReleaseScrollSuspend();
            }
        }, DispatcherPriority.ContextIdle);
    }

    private void TranslationCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        TranslationChanged?.Invoke(this, EventArgs.Empty);
    }

    private void VerseList_OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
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
        _current = row.Entry;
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

    public void MoveVerse(int delta, bool extendRange, bool snapToTop)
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

        if (_rows[index].Entry is null)
        {
            return;
        }

        var next = index + delta;
        if (next < 0 || next >= _rows.Count || _rows[next].Entry is not { } entry)
        {
            return;
        }

        var row = _rows[next];
        if (extendRange)
        {
            AddRange(_anchorIndex, next);
        }
        else
        {
            VerseList.SelectedItems.Clear();
            VerseList.SelectedItems.Add(row);
            _anchorIndex = next;
        }

        Verse = entry.Verse;
        _current = entry;
        if (snapToTop)
        {
            VerseList.ScrollIntoView(row);
            VerseList.UpdateLayout();
            SnapRowToTop(row);
        }
        else
        {
            VerseList.ScrollIntoView(row);
        }

        FocusRow(row);
        VerseSelected?.Invoke(this, EventArgs.Empty);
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

    private void FocusRow(VerseRow row)
    {
        if (VerseList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem item)
        {
            VerseList.ScrollIntoView(row);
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
            VerseList.ScrollIntoView(row);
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

    private bool IsRowAtTop(VerseRow row)
    {
        if (FindScrollViewer(VerseList) is not ScrollViewer viewer)
        {
            return false;
        }

        if (VerseList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem item)
        {
            return false;
        }

        return TryOffsetInViewer(item, viewer, out var y) && Math.Abs(y) < 1.5;
    }

    private VerseRow? RowForVerse(int verse)
    {
        VerseRow? floor = null;
        foreach (var row in _rows)
        {
            if (row.Entry is null)
            {
                continue;
            }

            if (row.Entry.Verse == verse)
            {
                return row;
            }

            if (row.Entry.Verse < verse)
            {
                floor = row;
            }
        }

        return floor ?? _rows.FirstOrDefault(row => row.Entry is not null);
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

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Color Darken(Color color, double amount)
    {
        static byte Mix(byte channel, double amount) => (byte)Math.Round(channel * (1 - amount));
        return Color.FromRgb(Mix(color.R, amount), Mix(color.G, amount), Mix(color.B, amount));
    }

    private sealed class VerseRow(VerseEntry? entry, string display)
    {
        public VerseEntry? Entry { get; } = entry;

        public string Display { get; } = display;
    }
}
