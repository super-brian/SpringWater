using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace SpringWater;

public static class VerseFormatter
{
    private static readonly Brush[] TermBrushes =
    [
        Brushes.Firebrick,
        Brushes.DodgerBlue,
        Brushes.DarkOrchid,
    ];

    public static string Heading(VerseEntry verse, bool showBook, bool showVersion, string? versionName)
    {
        var body = showBook ? verse.Reference : $"{verse.Chapter}:{verse.Verse}";
        if (showVersion && !string.IsNullOrWhiteSpace(versionName))
        {
            return $"({body}, {versionName})";
        }

        return $"({body})";
    }

    public static void Fill(TextBlock target, string heading, string text, IReadOnlyList<string> terms)
    {
        target.Inlines.Clear();
        target.Inlines.Add(new Run(heading + " ")
        {
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(30, 70, 120)),
        });

        if (terms.Count == 0)
        {
            target.Inlines.Add(new Run(text));
            return;
        }

        var index = 0;
        while (index < text.Length)
        {
            var bestAt = -1;
            var bestLength = 0;
            var bestTerm = 0;
            var limit = Math.Min(terms.Count, TermBrushes.Length);
            for (var termIndex = 0; termIndex < limit; termIndex++)
            {
                var term = terms[termIndex];
                if (term.Length == 0)
                {
                    continue;
                }

                var at = text.IndexOf(term, index, StringComparison.OrdinalIgnoreCase);
                if (at < 0)
                {
                    continue;
                }

                if (bestAt >= 0 && (at > bestAt || (at == bestAt && term.Length <= bestLength)))
                {
                    continue;
                }

                bestAt = at;
                bestLength = term.Length;
                bestTerm = termIndex;
            }

            if (bestAt < 0)
            {
                target.Inlines.Add(new Run(text[index..]));
                break;
            }

            if (bestAt > index)
            {
                target.Inlines.Add(new Run(text.Substring(index, bestAt - index)));
            }

            target.Inlines.Add(new Run(text.Substring(bestAt, bestLength))
            {
                Background = TermBrushes[bestTerm],
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
            });
            index = bestAt + bestLength;
        }
    }
}
