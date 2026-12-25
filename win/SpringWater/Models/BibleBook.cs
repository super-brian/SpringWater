using System.Text.RegularExpressions;

namespace SpringWater;

public sealed record BibleBook(
    int Number,
    string Abbr,
    string English,
    string ShortEnglish,
    string Korean,
    int Chapters)
{
    public string Label => $"{Number:00}  {Abbr}  {Korean}";
}

public static class BibleCatalog
{
    public static IReadOnlyList<BibleBook> Books { get; } =
    [
        new(1, "창", "Genesis", "Gen", "창세기", 50),
        new(2, "출", "Exodus", "Exod", "출애굽기", 40),
        new(3, "레", "Leviticus", "Lev", "레위기", 27),
        new(4, "민", "Numbers", "Num", "민수기", 36),
        new(5, "신", "Deuteronomy", "Deut", "신명기", 34),
        new(6, "수", "Joshua", "Josh", "여호수아", 24),
        new(7, "삿", "Judges", "Judg", "사사기", 21),
        new(8, "룻", "Ruth", "Ruth", "룻기", 4),
        new(9, "삼상", "1 Samuel", "1Sam", "사무엘상", 31),
        new(10, "삼하", "2 Samuel", "2Sam", "사무엘하", 24),
        new(11, "왕상", "1 Kings", "1Kgs", "열왕기상", 22),
        new(12, "왕하", "2 Kings", "2Kgs", "열왕기하", 25),
        new(13, "대상", "1 Chronicles", "1Chr", "역대상", 29),
        new(14, "대하", "2 Chronicles", "2Chr", "역대하", 36),
        new(15, "라", "Ezra", "Ezra", "에스라", 10),
        new(16, "느", "Nehemiah", "Neh", "느헤미야", 13),
        new(17, "더", "Esther", "Esth", "에스더", 10),
        new(18, "욥", "Job", "Job", "욥기", 42),
        new(19, "시", "Psalms", "Ps", "시편", 150),
        new(20, "잠", "Proverbs", "Prov", "잠언", 31),
        new(21, "전", "Ecclesiastes", "Eccl", "전도서", 12),
        new(22, "아", "Song of Songs", "Song", "아가", 8),
        new(23, "사", "Isaiah", "Isa", "이사야", 66),
        new(24, "렘", "Jeremiah", "Jer", "예레미야", 52),
        new(25, "애", "Lamentations", "Lam", "예레미야애가", 5),
        new(26, "겔", "Ezekiel", "Ezek", "에스겔", 48),
        new(27, "단", "Daniel", "Dan", "다니엘", 12),
        new(28, "호", "Hosea", "Hos", "호세아", 14),
        new(29, "욜", "Joel", "Joel", "요엘", 3),
        new(30, "암", "Amos", "Amos", "아모스", 9),
        new(31, "옵", "Obadiah", "Obad", "오바댜", 1),
        new(32, "욘", "Jonah", "Jonah", "요나", 4),
        new(33, "미", "Micah", "Mic", "미가", 7),
        new(34, "나", "Nahum", "Nah", "나훔", 3),
        new(35, "합", "Habakkuk", "Hab", "하박국", 3),
        new(36, "습", "Zephaniah", "Zeph", "스바냐", 3),
        new(37, "학", "Haggai", "Hag", "학개", 2),
        new(38, "슥", "Zechariah", "Zech", "스가랴", 14),
        new(39, "말", "Malachi", "Mal", "말라기", 4),
        new(40, "마", "Matthew", "Matt", "마태복음", 28),
        new(41, "막", "Mark", "Mark", "마가복음", 16),
        new(42, "눅", "Luke", "Luke", "누가복음", 24),
        new(43, "요", "John", "John", "요한복음", 21),
        new(44, "행", "Acts", "Acts", "사도행전", 28),
        new(45, "롬", "Romans", "Rom", "로마서", 16),
        new(46, "고전", "1 Corinthians", "1Cor", "고린도전서", 16),
        new(47, "고후", "2 Corinthians", "2Cor", "고린도후서", 13),
        new(48, "갈", "Galatians", "Gal", "갈라디아서", 6),
        new(49, "엡", "Ephesians", "Eph", "에베소서", 6),
        new(50, "빌", "Philippians", "Phil", "빌립보서", 4),
        new(51, "골", "Colossians", "Col", "골로새서", 4),
        new(52, "살전", "1 Thessalonians", "1Thess", "데살로니가전서", 5),
        new(53, "살후", "2 Thessalonians", "2Thess", "데살로니가후서", 3),
        new(54, "딤전", "1 Timothy", "1Tim", "디모데전서", 6),
        new(55, "딤후", "2 Timothy", "2Tim", "디모데후서", 4),
        new(56, "딛", "Titus", "Titus", "디도서", 3),
        new(57, "몬", "Philemon", "Phlm", "빌레몬서", 1),
        new(58, "히", "Hebrews", "Heb", "히브리서", 13),
        new(59, "약", "James", "Jas", "야고보서", 5),
        new(60, "벧전", "1 Peter", "1Pet", "베드로전서", 5),
        new(61, "벧후", "2 Peter", "2Pet", "베드로후서", 3),
        new(62, "요일", "1 John", "1John", "요한일서", 5),
        new(63, "요이", "2 John", "2John", "요한이서", 1),
        new(64, "요삼", "3 John", "3John", "요한삼서", 1),
        new(65, "유", "Jude", "Jude", "유다서", 1),
        new(66, "계", "Revelation", "Rev", "요한계시록", 22),
    ];

    private static readonly List<(string Alias, BibleBook Book, bool IgnoreCase)> Aliases = BuildAliases();

    public static BibleBook? Find(int number)
    {
        if (number < 1 || number > Books.Count)
        {
            return null;
        }

        return Books[number - 1];
    }

    public static bool TryParseReference(string input, out int book, out int chapter, out int verse)
    {
        book = 0;
        chapter = 0;
        verse = 1;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var text = input.Trim();
        foreach (var (alias, info, ignoreCase) in Aliases)
        {
            if (alias.Length > text.Length)
            {
                continue;
            }

            var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!text.StartsWith(alias, comparison))
            {
                continue;
            }

            if (alias.Length < text.Length && char.IsLetter(text[alias.Length]))
            {
                continue;
            }

            var rest = text[alias.Length..].TrimStart();
            if (!TryChapterVerse(rest, out chapter, out verse))
            {
                continue;
            }

            if (chapter < 1 || chapter > info.Chapters)
            {
                continue;
            }

            if (verse < 1)
            {
                verse = 1;
            }

            book = info.Number;
            return true;
        }

        return false;
    }

    private static bool TryChapterVerse(string rest, out int chapter, out int verse)
    {
        chapter = 0;
        verse = 1;
        var match = System.Text.RegularExpressions.Regex.Match(rest, @"^(\d+)\s*[:：장]\s*(\d+)");
        if (match.Success)
        {
            chapter = int.Parse(match.Groups[1].Value);
            verse = int.Parse(match.Groups[2].Value);
            return true;
        }

        match = System.Text.RegularExpressions.Regex.Match(rest, @"^(\d+)\s*$");
        if (!match.Success)
        {
            return false;
        }

        chapter = int.Parse(match.Groups[1].Value);
        verse = 1;
        return true;
    }

    private static List<(string Alias, BibleBook Book, bool IgnoreCase)> BuildAliases()
    {
        var list = new List<(string Alias, BibleBook Book, bool IgnoreCase)>();

        void Add(string alias, BibleBook book, bool ignoreCase)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                return;
            }

            var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (list.Any(item => item.IgnoreCase == ignoreCase && string.Equals(item.Alias, alias, comparison)))
            {
                return;
            }

            list.Add((alias, book, ignoreCase));
        }

        foreach (var book in Books)
        {
            Add(book.Abbr, book, false);
            Add(book.Korean, book, false);
            Add(book.English, book, true);
            Add(book.ShortEnglish, book, true);
            if (!book.ShortEnglish.EndsWith('.'))
            {
                Add(book.ShortEnglish + ".", book, true);
            }
        }

        Add("요한1서", Books[61], false);
        Add("요한2서", Books[62], false);
        Add("요한3서", Books[63], false);
        Add("계시록", Books[65], false);
        Add("Psalm", Books[18], true);
        Add("Song of Solomon", Books[21], true);

        (int Number, string[] Names)[] englishExtras =
        [
            (40, ["Mt", "Mat"]),
            (41, ["Mk", "Mrk"]),
            (42, ["Lk", "Luk"]),
            (43, ["Jn", "Jhn"]),
            (45, ["Ro", "Rom"]),
            (46, ["1Co", "1 Cor"]),
            (47, ["2Co", "2 Cor"]),
            (52, ["1Th", "1 Thess"]),
            (53, ["2Th", "2 Thess"]),
            (54, ["1Ti", "1 Tim"]),
            (55, ["2Ti", "2 Tim"]),
            (60, ["1Pe", "1 Pet"]),
            (61, ["2Pe", "2 Pet"]),
            (62, ["1Jn", "1 John"]),
            (63, ["2Jn", "2 John"]),
            (64, ["3Jn", "3 John"]),
            (66, ["Apoc"]),
        ];
        foreach (var (number, names) in englishExtras)
        {
            var book = Find(number);
            if (book is null)
            {
                continue;
            }

            foreach (var name in names)
            {
                Add(name, book, true);
                if (!name.EndsWith('.'))
                {
                    Add(name + ".", book, true);
                }
            }
        }

        list.Sort((left, right) => right.Alias.Length.CompareTo(left.Alias.Length));
        return list;
    }

    private const int MaxPassageParts = 10;
    private const string FormatHint = "성경절의 입력 형식이 틀렸습니다. 예: 요3:16, Matt. 11:12, 12:28, Luke 17:21";

    public static bool TryParsePassage(string input, out PassageRequest? request, out string error)
    {
        request = null;
        error = FormatHint;
        if (string.IsNullOrWhiteSpace(input))
        {
            error = "성경절을 입력하십시오.";
            return false;
        }

        var text = TrimStray(NormalizePassageText(input));
        if (text.Length >= 2 && text[0] == '[' && text[^1] == ']')
        {
            text = text[1..^1].Trim();
        }

        // No chapter or verse is this long, and int.Parse would throw on it.
        if (Regex.IsMatch(text, "[0-9]{6}") || text.Any(ch => char.IsDigit(ch) && !char.IsAsciiDigit(ch)))
        {
            return false;
        }

        var chunks = SplitPassageChunks(text);
        if (chunks.Count == 0)
        {
            return false;
        }

        if (chunks.Count > MaxPassageParts)
        {
            error = $"성경절은 최대 {MaxPassageParts}개까지 입력할 수 있습니다.";
            return false;
        }

        var parts = new List<PassagePart>();
        BibleBook? lastBook = null;
        foreach (var chunk in chunks)
        {
            if (!TryParseOnePassage(chunk, lastBook, out var part, out error) || part is null)
            {
                request = null;
                return false;
            }

            parts.Add(part);
            lastBook = part.Book;
        }

        request = new PassageRequest { Parts = parts };
        error = string.Empty;
        return true;
    }

    private static bool TryParseOnePassage(string input, BibleBook? defaultBook, out PassagePart? part, out string error)
    {
        part = null;
        error = FormatHint;
        var text = TrimStray(input);
        if (text.Length == 0)
        {
            return false;
        }

        foreach (var (alias, info, ignoreCase) in Aliases)
        {
            if (alias.Length > text.Length)
            {
                continue;
            }

            var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!text.StartsWith(alias, comparison))
            {
                continue;
            }

            if (alias.Length < text.Length && char.IsLetter(text[alias.Length]))
            {
                continue;
            }

            var rest = StripAliasTrailer(text[alias.Length..]);
            if (rest.Length == 0)
            {
                continue;
            }

            var result = TryParseSpec(rest, info, out part, out var specError);
            if (result == SpecResult.Ok)
            {
                error = string.Empty;
                return true;
            }

            if (result == SpecResult.Invalid)
            {
                part = null;
                error = specError;
                return false;
            }
        }

        if (defaultBook is not null)
        {
            var result = TryParseSpec(text, defaultBook, out part, out var specError);
            if (result == SpecResult.Ok)
            {
                error = string.Empty;
                return true;
            }

            if (result == SpecResult.Invalid)
            {
                part = null;
                error = specError;
                return false;
            }
        }

        return false;
    }

    /// <summary>Drops punctuation left at either end, as in "빌 2:12-13," copied from a sentence.</summary>
    private static string TrimStray(string text)
    {
        return Regex.Replace(text, @"^[\s,.;、。]+|[\s,.;、。]+$", string.Empty);
    }

    private static string NormalizePassageText(string text)
    {
        // Copy/paste and smart punctuation often use en/em dashes instead of '-',
        // and a Korean keyboard can produce full-width digits and commas.
        var plain = string.Concat(text.Select(ch => ch is (>= '\uFF10' and <= '\uFF19') or '\uFF0C' ? (char)(ch - 0xFEE0) : ch))
            .Replace('\u2013', '-')
            .Replace('\u2014', '-')
            .Replace('\u2212', '-')
            .Replace('\uFF0D', '-');

        // "5장 18절부터 21절까지" reads as "5:18절-21절". The verse word stays
        // until the book is known, so "창 5절" is not taken for a chapter.
        plain = Regex.Replace(plain, @"([0-9])\s*[장편]\s*", "$1:");
        plain = Regex.Replace(plain, @"([0-9:절])\s*(?:부터|에서|[~\uFF5E\u301C])\s*(?=[0-9])", "$1-");
        return Regex.Replace(plain, @"([0-9:절])\s*까지", "$1");
    }

    /// <summary>Drops the verse word: "5:18절" is "5:18", and "3절" in a one-chapter book is "1:3".</summary>
    private static string? DropVerseWord(string text, BibleBook book)
    {
        var plain = Regex.Replace(text, @"([0-9])\s*절", "$1");
        if (plain == text || plain.Contains(':') || plain.Contains('：'))
        {
            return plain;
        }

        return book.Chapters == 1 ? "1:" + plain : null;
    }

    private static string StripAliasTrailer(string text)
    {
        var rest = text.TrimStart();
        while (rest.StartsWith('.'))
        {
            rest = rest[1..].TrimStart();
        }

        return rest;
    }

    private static List<string> SplitPassageChunks(string text)
    {
        var chunks = new List<string>();
        var start = 0;
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] != ',')
            {
                continue;
            }

            var after = index + 1;
            while (after < text.Length && char.IsWhiteSpace(text[after]))
            {
                after++;
            }

            if (after < text.Length &&
                (StartsWithBookAlias(text[after..]) || StartsWithChapterSpec(text[after..])))
            {
                var piece = text[start..index].Trim();
                if (piece.Length > 0)
                {
                    chunks.Add(piece);
                }

                start = after;
                index = after - 1;
            }
        }

        var last = text[start..].Trim();
        if (last.Length > 0)
        {
            chunks.Add(last);
        }

        return chunks;
    }

    private static bool StartsWithBookAlias(string text)
    {
        foreach (var (alias, _, ignoreCase) in Aliases)
        {
            if (alias.Length > text.Length)
            {
                continue;
            }

            var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!text.StartsWith(alias, comparison))
            {
                continue;
            }

            if (alias.Length < text.Length && char.IsLetter(text[alias.Length]))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool StartsWithChapterSpec(string text)
    {
        return Regex.IsMatch(text, @"^\d+\s*[:：]");
    }

    private static SpecResult TryParseSpec(string input, BibleBook book, out PassagePart? part, out string error)
    {
        part = null;
        error = string.Empty;
        if (DropVerseWord(input, book) is not { } rest)
        {
            return SpecResult.NoMatch;
        }

        var cross = Regex.Match(rest, @"^(\d+)\s*[:：]\s*(\d+)\s*-\s*(\d+)\s*[:：]\s*(\d+)\s*$");
        if (cross.Success)
        {
            var fromChapter = int.Parse(cross.Groups[1].Value);
            var fromVerse = int.Parse(cross.Groups[2].Value);
            var toChapter = int.Parse(cross.Groups[3].Value);
            var toVerse = int.Parse(cross.Groups[4].Value);
            if (!ValidChapter(book, fromChapter) || !ValidChapter(book, toChapter))
            {
                error = "장 번호가 맞지 않습니다.";
                return SpecResult.Invalid;
            }

            if (fromVerse < 1 || toVerse < 1 || toChapter < fromChapter || (toChapter == fromChapter && toVerse < fromVerse))
            {
                error = "절 범위가 맞지 않습니다.";
                return SpecResult.Invalid;
            }

            var spans = new List<PassageSpan>();
            if (fromChapter == toChapter)
            {
                spans.Add(new PassageSpan(fromChapter, fromVerse, toVerse));
            }
            else
            {
                spans.Add(new PassageSpan(fromChapter, fromVerse, 0));
                for (var chapter = fromChapter + 1; chapter < toChapter; chapter++)
                {
                    spans.Add(new PassageSpan(chapter, 1, 0));
                }

                spans.Add(new PassageSpan(toChapter, 1, toVerse));
            }

            part = Make(book, spans, $"{fromChapter}:{fromVerse}-{toChapter}:{toVerse}", single: false);
            return SpecResult.Ok;
        }

        var verseRange = Regex.Match(rest, @"^(\d+)\s*[:：]\s*(\d+)\s*-\s*(\d+)\s*$");
        if (verseRange.Success)
        {
            var chapter = int.Parse(verseRange.Groups[1].Value);
            var fromVerse = int.Parse(verseRange.Groups[2].Value);
            var toVerse = int.Parse(verseRange.Groups[3].Value);
            if (!ValidChapter(book, chapter))
            {
                error = "장 번호가 맞지 않습니다.";
                return SpecResult.Invalid;
            }

            if (fromVerse < 1 || toVerse < fromVerse)
            {
                error = "절 범위가 맞지 않습니다.";
                return SpecResult.Invalid;
            }

            part = Make(
                book,
                [new PassageSpan(chapter, fromVerse, toVerse)],
                $"{chapter}:{fromVerse}-{toVerse}",
                single: fromVerse == toVerse);
            return SpecResult.Ok;
        }

        var colonRange = Regex.Match(rest, @"^(\d+)\s*[:：]\s*-\s*(\d+)\s*[:：]?\s*$");
        if (colonRange.Success)
        {
            return ChapterRange(
                book,
                int.Parse(colonRange.Groups[1].Value),
                int.Parse(colonRange.Groups[2].Value),
                out part,
                out error);
        }

        var list = Regex.Match(rest, @"^(\d+)\s*[:：]\s*(\d+(?:\s*,\s*\d+)*)\s*$");
        if (list.Success)
        {
            var chapter = int.Parse(list.Groups[1].Value);
            if (!ValidChapter(book, chapter))
            {
                error = "장 번호가 맞지 않습니다.";
                return SpecResult.Invalid;
            }

            var verseParts = list.Groups[2].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (verseParts.Length > 5)
            {
                error = "절은 최대 5개까지 입력할 수 있습니다.";
                return SpecResult.Invalid;
            }

            var spans = new List<PassageSpan>();
            var labels = new List<string>();
            foreach (var versePart in verseParts)
            {
                if (!int.TryParse(versePart, out var verse) || verse < 1)
                {
                    error = "절 번호가 맞지 않습니다.";
                    return SpecResult.Invalid;
                }

                spans.Add(new PassageSpan(chapter, verse, verse));
                labels.Add(verse.ToString());
            }

            part = Make(book, spans, $"{chapter}:{string.Join(',', labels)}", single: spans.Count == 1);
            return SpecResult.Ok;
        }

        var range = Regex.Match(rest, @"^(\d+)\s*-\s*(\d+)\s*[:：]?\s*$");
        if (range.Success)
        {
            return ChapterRange(
                book,
                int.Parse(range.Groups[1].Value),
                int.Parse(range.Groups[2].Value),
                out part,
                out error);
        }

        var whole = Regex.Match(rest, @"^(\d+)\s*[:：]?\s*$");
        if (!whole.Success)
        {
            return SpecResult.NoMatch;
        }

        var wholeChapter = int.Parse(whole.Groups[1].Value);
        if (!ValidChapter(book, wholeChapter))
        {
            error = "장 번호가 맞지 않습니다.";
            return SpecResult.Invalid;
        }

        part = Make(book, [new PassageSpan(wholeChapter, 1, 0)], wholeChapter.ToString(), single: false);
        return SpecResult.Ok;
    }

    private static SpecResult ChapterRange(
        BibleBook book,
        int fromChapter,
        int toChapter,
        out PassagePart? part,
        out string error)
    {
        part = null;
        error = string.Empty;
        if (!ValidChapter(book, fromChapter) || !ValidChapter(book, toChapter))
        {
            error = "장 번호가 맞지 않습니다.";
            return SpecResult.Invalid;
        }

        if (toChapter < fromChapter)
        {
            error = "장 범위가 맞지 않습니다.";
            return SpecResult.Invalid;
        }

        var spans = new List<PassageSpan>();
        for (var chapter = fromChapter; chapter <= toChapter; chapter++)
        {
            spans.Add(new PassageSpan(chapter, 1, 0));
        }

        var label = fromChapter == toChapter ? fromChapter.ToString() : $"{fromChapter}-{toChapter}";
        part = Make(book, spans, label, single: false);
        return SpecResult.Ok;
    }

    private static bool ValidChapter(BibleBook book, int chapter)
    {
        return chapter >= 1 && chapter <= book.Chapters;
    }

    private static PassagePart Make(BibleBook book, List<PassageSpan> spans, string label, bool single)
    {
        return new PassagePart
        {
            Book = book,
            Spans = spans,
            SpanLabel = label,
            IsSingleVerse = single,
        };
    }

    private enum SpecResult
    {
        NoMatch,
        Invalid,
        Ok,
    }
}

public readonly record struct PassageSpan(int Chapter, int StartVerse, int EndVerse);

public sealed class PassagePart
{
    public required BibleBook Book { get; init; }

    public required IReadOnlyList<PassageSpan> Spans { get; init; }

    public required string SpanLabel { get; init; }

    public required bool IsSingleVerse { get; init; }
}

public sealed class PassageRequest
{
    public required IReadOnlyList<PassagePart> Parts { get; init; }

    public bool IsSingleVerse => Parts.Count == 1 && Parts[0].IsSingleVerse;

    public string DisplayLabel => string.Join(", ", Parts.Select(part => $"{part.Book.Korean} {part.SpanLabel}"));
}

public sealed class PassageHit
{
    public required VerseEntry Verse { get; init; }

    public required string TranslationId { get; init; }
}
