using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SpringWater;

public sealed class TranslationBible
{
    private static readonly Regex LinePattern = new(
        @"^(\d{2})(\S+)\s+(\d+)\s*[:：]\s*(\d+)\s?(.*)$",
        RegexOptions.Compiled);

    private readonly Dictionary<(int Book, int Chapter), List<VerseEntry>> _chapters = new();

    private TranslationBible(TranslationInfo info)
    {
        Info = info;
    }

    public TranslationInfo Info { get; }

    public static TranslationBible Load(TranslationInfo info)
    {
        var bible = new TranslationBible(info);
        foreach (var file in info.Files)
        {
            foreach (var line in File.ReadLines(file, DetectEncoding(file)))
            {
                var match = LinePattern.Match(line);
                if (!match.Success)
                {
                    continue;
                }

                var book = int.Parse(match.Groups[1].Value);
                var chapter = int.Parse(match.Groups[3].Value);
                var verse = int.Parse(match.Groups[4].Value);
                var entry = new VerseEntry
                {
                    Book = book,
                    Abbr = match.Groups[2].Value,
                    Chapter = chapter,
                    Verse = verse,
                    Text = match.Groups[5].Value.Trim(),
                };

                var key = (book, chapter);
                if (!bible._chapters.TryGetValue(key, out var list))
                {
                    list = [];
                    bible._chapters[key] = list;
                }

                list.Add(entry);
            }
        }

        return bible;
    }

    public IReadOnlyList<VerseEntry> GetChapter(int book, int chapter)
    {
        return _chapters.TryGetValue((book, chapter), out var list)
            ? list.OrderBy(verse => verse.Verse).ToList()
            : [];
    }

    public IReadOnlyList<VerseEntry> Search(
        IReadOnlyList<string> terms,
        bool matchAll,
        int fromBook,
        int toBook,
        int limit)
    {
        if (terms.Count == 0 || limit <= 0)
        {
            return [];
        }

        var start = Math.Min(fromBook, toBook);
        var end = Math.Max(fromBook, toBook);
        var hits = new List<VerseEntry>();
        foreach (var key in _chapters.Keys.OrderBy(item => item.Book).ThenBy(item => item.Chapter))
        {
            if (key.Book < start || key.Book > end)
            {
                continue;
            }

            foreach (var verse in _chapters[key])
            {
                var matched = matchAll
                    ? terms.All(term => verse.Text.Contains(term, StringComparison.OrdinalIgnoreCase))
                    : terms.Any(term => verse.Text.Contains(term, StringComparison.OrdinalIgnoreCase));
                if (!matched)
                {
                    continue;
                }

                hits.Add(verse);
                if (hits.Count >= limit)
                {
                    return hits;
                }
            }
        }

        return hits;
    }

    private static Encoding DetectEncoding(string path)
    {
        using var stream = File.OpenRead(path);
        Span<byte> bom = stackalloc byte[3];
        var read = stream.Read(bom);
        if (read >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        }

        if (read >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
        {
            return Encoding.Unicode;
        }

        // Allow replacement so one illegal byte (seen in engNASB3.bdf) does not fail the file.
        return Encoding.GetEncoding(949, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback);
    }
}

public sealed class BibleCache
{
    private readonly Dictionary<string, TranslationBible> _loaded = new(StringComparer.OrdinalIgnoreCase);

    public TranslationBible Get(TranslationInfo info)
    {
        if (_loaded.TryGetValue(info.Id, out var bible))
        {
            return bible;
        }

        bible = TranslationBible.Load(info);
        _loaded[info.Id] = bible;
        return bible;
    }
}

public static class TranslationCatalog
{
    private static readonly Dictionary<string, string> DisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Korhrv"] = "개역한글",
        ["kornkrv"] = "개역개정",
        ["kornrsv"] = "새번역",
        ["kornkcb"] = "공동번역",
        ["korHChV"] = "개역한글 국한문",
        ["korKTV"] = "바른성경",
        ["kchKTV"] = "바른성경 국한문",
        ["korcath"] = "가톨릭",
        ["kordob"] = "우리말성경",
        ["koreasy"] = "쉬운성경",
        ["korHKJV"] = "킹제임스흠정역",
        ["korkkjv"] = "한글킹제임스",
        ["KORKLB"] = "현대인의성경",
        ["KORTKV"] = "현대어성경",
        ["engESV"] = "ESV",
        ["engGNT"] = "GNT",
        ["engHCSB"] = "HCSB",
        ["engISV"] = "ISV",
        ["ENGKJV"] = "KJV",
        ["engMSG"] = "MSG",
        ["engNASB"] = "NASB",
        ["engNIV"] = "NIV",
        ["Engnkjv"] = "NKJV",
        ["engNLT"] = "NLT",
        ["Engnrsv"] = "NRSV",
        ["engTNIV"] = "TNIV",
    };

    private static readonly Dictionary<string, string> ShortNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["kornkrv"] = "개정",
        ["kchNKRV"] = "改訂",
        ["Korhrv"] = "개역",
        ["korHChV"] = "改譯",
        ["kchHRV"] = "改譯",
        ["korKTV"] = "바른",
        ["kchKTV"] = "바漢",
        ["kornrsv"] = "새번역",
        ["kornkcb"] = "공동",
        ["koreasy"] = "쉬운",
        ["kordob"] = "우리말",
        ["korHKJV"] = "킹흠정",
        ["korkkjv"] = "한글킹",
        ["KORKLB"] = "현대인",
        ["KORTKV"] = "현대어",
        ["korcath"] = "가톨릭",
        ["engISV"] = "ISV",
        ["engHCSB"] = "HCSB",
        ["engESV"] = "ESV",
        ["engNIV"] = "NIV",
        ["engTNIV"] = "TNIV",
        ["engNLT"] = "NLT",
        ["Engnrsv"] = "NRSV",
        ["engNASB"] = "NASB",
        ["ENGKJV"] = "KJV",
        ["Engnkjv"] = "NKJV",
        ["engGNT"] = "GNT",
        ["engMSG"] = "MSG",
    };

    private static readonly string[] PreferredOrder =
    [
        "Korhrv", "kornkrv", "kornrsv", "kornkcb", "korHChV",
        "korKTV", "kchKTV", "korcath", "kordob", "koreasy",
        "korHKJV", "korkkjv", "KORKLB", "KORTKV",
        "engESV", "engGNT", "engHCSB", "engISV", "ENGKJV", "engMSG",
        "engNASB", "engNIV", "Engnkjv", "engNLT", "Engnrsv", "engTNIV",
    ];

    public static IReadOnlyList<TranslationInfo> Discover(string folder)
    {
        var groups = new Dictionary<string, List<(int Number, string Path)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.EnumerateFiles(folder, "*.bdf"))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var match = Regex.Match(name, @"^(.*?)(\d+)$");
            if (!match.Success || !int.TryParse(match.Groups[2].Value, out var number))
            {
                continue;
            }

            var id = match.Groups[1].Value;
            if (!groups.TryGetValue(id, out var files))
            {
                files = [];
                groups[id] = files;
            }

            files.Add((number, path));
        }

        var list = new List<TranslationInfo>();
        foreach (var pair in groups)
        {
            var prefix = pair.Key;
            var files = pair.Value
                .OrderBy(item => item.Number)
                .Select(item => item.Path)
                .ToArray();
            var display = DisplayNames.TryGetValue(prefix, out var known) ? known : prefix;
            list.Add(new TranslationInfo
            {
                Id = prefix,
                DisplayName = display,
                ShortName = ShortNames.TryGetValue(prefix, out var shortName) ? shortName : display,
                Files = files,
            });
        }

        return list
            .OrderBy(item =>
            {
                var index = Array.FindIndex(PreferredOrder, name => name.Equals(item.Id, StringComparison.OrdinalIgnoreCase));
                return index < 0 ? int.MaxValue : index;
            })
            .ThenBy(item => item.DisplayName, StringComparer.CurrentCulture)
            .ToList();
    }
}
