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
        }

        Add("요한1서", Books[61], false);
        Add("요한2서", Books[62], false);
        Add("요한3서", Books[63], false);
        Add("계시록", Books[65], false);
        Add("Psalm", Books[18], true);
        Add("Song of Solomon", Books[21], true);

        list.Sort((left, right) => right.Alias.Length.CompareTo(left.Alias.Length));
        return list;
    }

    public static bool TryParsePassage(string input, out PassageRequest? request, out string error)
    {
        request = null;
        error = "성경절의 입력 형식이 틀렸습니다. 예: 창 12:1-5, 요3:16";
        if (string.IsNullOrWhiteSpace(input))
        {
            error = "성경절을 입력하십시오.";
            return false;
        }

        var text = input.Trim();
        if (text.Length >= 2 && text[0] == '[' && text[^1] == ']')
        {
            text = text[1..^1].Trim();
        }

        var sawBook = false;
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
            if (rest.Length == 0)
            {
                continue;
            }

            sawBook = true;
            var result = TryParseSpec(rest, info, out request, out var specError);
            if (result == SpecResult.Ok)
            {
                error = string.Empty;
                return true;
            }

            if (result == SpecResult.Invalid)
            {
                request = null;
                error = specError;
                return false;
            }
        }

        if (sawBook)
        {
            error = "성경절의 입력 형식이 틀렸습니다. 예: 창 12:1-5, 요3:16";
        }

        return false;
    }

    private static SpecResult TryParseSpec(string rest, BibleBook book, out PassageRequest? request, out string error)
    {
        request = null;
        error = string.Empty;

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

            request = Make(book, spans, $"{fromChapter}:{fromVerse}-{toChapter}:{toVerse}", single: false);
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

            request = Make(
                book,
                [new PassageSpan(chapter, fromVerse, toVerse)],
                $"{chapter}:{fromVerse}-{toVerse}",
                single: fromVerse == toVerse);
            return SpecResult.Ok;
        }

        var colonRange = Regex.Match(rest, @"^(\d+)\s*[:：]\s*-\s*(\d+)\s*[:：]\s*$");
        if (colonRange.Success)
        {
            return ChapterRange(
                book,
                int.Parse(colonRange.Groups[1].Value),
                int.Parse(colonRange.Groups[2].Value),
                out request,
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

            var parts = list.Groups[2].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 5)
            {
                error = "절은 최대 5개까지 입력할 수 있습니다.";
                return SpecResult.Invalid;
            }

            var spans = new List<PassageSpan>();
            var labels = new List<string>();
            foreach (var part in parts)
            {
                if (!int.TryParse(part, out var verse) || verse < 1)
                {
                    error = "절 번호가 맞지 않습니다.";
                    return SpecResult.Invalid;
                }

                spans.Add(new PassageSpan(chapter, verse, verse));
                labels.Add(verse.ToString());
            }

            request = Make(book, spans, $"{chapter}:{string.Join(',', labels)}", single: spans.Count == 1);
            return SpecResult.Ok;
        }

        var range = Regex.Match(rest, @"^(\d+)\s*-\s*(\d+)\s*$");
        if (range.Success)
        {
            return ChapterRange(
                book,
                int.Parse(range.Groups[1].Value),
                int.Parse(range.Groups[2].Value),
                out request,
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

        request = Make(book, [new PassageSpan(wholeChapter, 1, 0)], wholeChapter.ToString(), single: false);
        return SpecResult.Ok;
    }

    private static SpecResult ChapterRange(
        BibleBook book,
        int fromChapter,
        int toChapter,
        out PassageRequest? request,
        out string error)
    {
        request = null;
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
        request = Make(book, spans, label, single: false);
        return SpecResult.Ok;
    }

    private static bool ValidChapter(BibleBook book, int chapter)
    {
        return chapter >= 1 && chapter <= book.Chapters;
    }

    private static PassageRequest Make(BibleBook book, List<PassageSpan> spans, string label, bool single)
    {
        return new PassageRequest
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

public sealed class PassageRequest
{
    public required BibleBook Book { get; init; }

    public required IReadOnlyList<PassageSpan> Spans { get; init; }

    public required string SpanLabel { get; init; }

    public required bool IsSingleVerse { get; init; }
}
