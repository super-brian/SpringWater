using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Bethlehem;

public partial class SearchView : UserControl
{
    private const int HitLimit = 3000;

    private BibleCache? _cache;
    private bool _ready;
    private FontFamily _fontFamily = new("Malgun Gothic");
    private double _fontSize = 15;

    public SearchView()
    {
        InitializeComponent();
        FromBook.ItemsSource = BibleCatalog.Books;
        ToBook.ItemsSource = BibleCatalog.Books;
        FromBook.SelectedIndex = 0;
        ToBook.SelectedIndex = BibleCatalog.Books.Count - 1;
    }

    public event EventHandler<string>? StatusChanged;

    public event EventHandler<VerseEntry>? VerseChosen;

    public void EnsureReady(IReadOnlyList<TranslationInfo> translations, IReadOnlyList<string> selectedIds)
    {
        if (_ready)
        {
            return;
        }

        var selected = new HashSet<string>(selectedIds, StringComparer.OrdinalIgnoreCase);
        var any = false;
        foreach (var info in translations)
        {
            var box = new CheckBox
            {
                Content = info.ShortName,
                Tag = info,
                Margin = new Thickness(0, 0, 10, 2),
                VerticalAlignment = VerticalAlignment.Center,
                IsChecked = selected.Contains(info.Id),
            };
            if (box.IsChecked == true)
            {
                any = true;
            }

            VersionPanel.Children.Add(box);
        }

        if (!any && VersionPanel.Children.Count > 0 && VersionPanel.Children[0] is CheckBox first)
        {
            first.IsChecked = true;
        }

        _ready = true;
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
                    ResultsPanel.Children.Add(CreateHit(hit, info.ShortName, showVersion, terms, gap));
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
    }

    private TextBlock CreateHit(VerseEntry hit, string shortName, bool showVersion, IReadOnlyList<string> terms, double gap)
    {
        var block = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 1, 0, gap),
            Cursor = Cursors.Hand,
            FontFamily = _fontFamily,
            FontSize = _fontSize,
        };
        VerseFormatter.Fill(
            block,
            VerseFormatter.Heading(hit, showBook: true, showVersion, showVersion ? shortName : null),
            hit.Text,
            terms);
        block.MouseLeftButtonUp += (_, _) => VerseChosen?.Invoke(this, hit);
        return block;
    }

    private List<string> ReadTerms()
    {
        var boxes = new[] { Word1.Text, Word2.Text, Word3.Text };
        var terms = new List<string>();
        foreach (var text in boxes)
        {
            if (text.Length == 0)
            {
                break;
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
