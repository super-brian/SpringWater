import Foundation

struct BibleBook: Identifiable, Hashable {
    let number: Int
    let abbr: String
    let english: String
    let shortEnglish: String
    let korean: String
    let chapters: Int

    var id: Int { number }

    var label: String {
        String(format: "%02d  %@  %@", number, abbr, korean)
    }
}

struct PassageSpan: Hashable {
    var chapter: Int
    var startVerse: Int
    var endVerse: Int
}

struct PassagePart: Hashable {
    var book: BibleBook
    var spans: [PassageSpan]
    var spanLabel: String
    var isSingleVerse: Bool
}

struct PassageRequest: Hashable {
    var parts: [PassagePart]

    var isSingleVerse: Bool {
        parts.count == 1 && parts[0].isSingleVerse
    }

    var displayLabel: String {
        parts.map { "\($0.book.korean) \($0.spanLabel)" }.joined(separator: ", ")
    }
}

enum PassageParse {
    case ok(PassageRequest)
    case failed(String)
}

enum BibleCatalog {
    static let books: [BibleBook] = [
        BibleBook(number: 1, abbr: "창", english: "Genesis", shortEnglish: "Gen", korean: "창세기", chapters: 50),
        BibleBook(number: 2, abbr: "출", english: "Exodus", shortEnglish: "Exod", korean: "출애굽기", chapters: 40),
        BibleBook(number: 3, abbr: "레", english: "Leviticus", shortEnglish: "Lev", korean: "레위기", chapters: 27),
        BibleBook(number: 4, abbr: "민", english: "Numbers", shortEnglish: "Num", korean: "민수기", chapters: 36),
        BibleBook(number: 5, abbr: "신", english: "Deuteronomy", shortEnglish: "Deut", korean: "신명기", chapters: 34),
        BibleBook(number: 6, abbr: "수", english: "Joshua", shortEnglish: "Josh", korean: "여호수아", chapters: 24),
        BibleBook(number: 7, abbr: "삿", english: "Judges", shortEnglish: "Judg", korean: "사사기", chapters: 21),
        BibleBook(number: 8, abbr: "룻", english: "Ruth", shortEnglish: "Ruth", korean: "룻기", chapters: 4),
        BibleBook(number: 9, abbr: "삼상", english: "1 Samuel", shortEnglish: "1Sam", korean: "사무엘상", chapters: 31),
        BibleBook(number: 10, abbr: "삼하", english: "2 Samuel", shortEnglish: "2Sam", korean: "사무엘하", chapters: 24),
        BibleBook(number: 11, abbr: "왕상", english: "1 Kings", shortEnglish: "1Kgs", korean: "열왕기상", chapters: 22),
        BibleBook(number: 12, abbr: "왕하", english: "2 Kings", shortEnglish: "2Kgs", korean: "열왕기하", chapters: 25),
        BibleBook(number: 13, abbr: "대상", english: "1 Chronicles", shortEnglish: "1Chr", korean: "역대상", chapters: 29),
        BibleBook(number: 14, abbr: "대하", english: "2 Chronicles", shortEnglish: "2Chr", korean: "역대하", chapters: 36),
        BibleBook(number: 15, abbr: "라", english: "Ezra", shortEnglish: "Ezra", korean: "에스라", chapters: 10),
        BibleBook(number: 16, abbr: "느", english: "Nehemiah", shortEnglish: "Neh", korean: "느헤미야", chapters: 13),
        BibleBook(number: 17, abbr: "더", english: "Esther", shortEnglish: "Esth", korean: "에스더", chapters: 10),
        BibleBook(number: 18, abbr: "욥", english: "Job", shortEnglish: "Job", korean: "욥기", chapters: 42),
        BibleBook(number: 19, abbr: "시", english: "Psalms", shortEnglish: "Ps", korean: "시편", chapters: 150),
        BibleBook(number: 20, abbr: "잠", english: "Proverbs", shortEnglish: "Prov", korean: "잠언", chapters: 31),
        BibleBook(number: 21, abbr: "전", english: "Ecclesiastes", shortEnglish: "Eccl", korean: "전도서", chapters: 12),
        BibleBook(number: 22, abbr: "아", english: "Song of Songs", shortEnglish: "Song", korean: "아가", chapters: 8),
        BibleBook(number: 23, abbr: "사", english: "Isaiah", shortEnglish: "Isa", korean: "이사야", chapters: 66),
        BibleBook(number: 24, abbr: "렘", english: "Jeremiah", shortEnglish: "Jer", korean: "예레미야", chapters: 52),
        BibleBook(number: 25, abbr: "애", english: "Lamentations", shortEnglish: "Lam", korean: "예레미야애가", chapters: 5),
        BibleBook(number: 26, abbr: "겔", english: "Ezekiel", shortEnglish: "Ezek", korean: "에스겔", chapters: 48),
        BibleBook(number: 27, abbr: "단", english: "Daniel", shortEnglish: "Dan", korean: "다니엘", chapters: 12),
        BibleBook(number: 28, abbr: "호", english: "Hosea", shortEnglish: "Hos", korean: "호세아", chapters: 14),
        BibleBook(number: 29, abbr: "욜", english: "Joel", shortEnglish: "Joel", korean: "요엘", chapters: 3),
        BibleBook(number: 30, abbr: "암", english: "Amos", shortEnglish: "Amos", korean: "아모스", chapters: 9),
        BibleBook(number: 31, abbr: "옵", english: "Obadiah", shortEnglish: "Obad", korean: "오바댜", chapters: 1),
        BibleBook(number: 32, abbr: "욘", english: "Jonah", shortEnglish: "Jonah", korean: "요나", chapters: 4),
        BibleBook(number: 33, abbr: "미", english: "Micah", shortEnglish: "Mic", korean: "미가", chapters: 7),
        BibleBook(number: 34, abbr: "나", english: "Nahum", shortEnglish: "Nah", korean: "나훔", chapters: 3),
        BibleBook(number: 35, abbr: "합", english: "Habakkuk", shortEnglish: "Hab", korean: "하박국", chapters: 3),
        BibleBook(number: 36, abbr: "습", english: "Zephaniah", shortEnglish: "Zeph", korean: "스바냐", chapters: 3),
        BibleBook(number: 37, abbr: "학", english: "Haggai", shortEnglish: "Hag", korean: "학개", chapters: 2),
        BibleBook(number: 38, abbr: "슥", english: "Zechariah", shortEnglish: "Zech", korean: "스가랴", chapters: 14),
        BibleBook(number: 39, abbr: "말", english: "Malachi", shortEnglish: "Mal", korean: "말라기", chapters: 4),
        BibleBook(number: 40, abbr: "마", english: "Matthew", shortEnglish: "Matt", korean: "마태복음", chapters: 28),
        BibleBook(number: 41, abbr: "막", english: "Mark", shortEnglish: "Mark", korean: "마가복음", chapters: 16),
        BibleBook(number: 42, abbr: "눅", english: "Luke", shortEnglish: "Luke", korean: "누가복음", chapters: 24),
        BibleBook(number: 43, abbr: "요", english: "John", shortEnglish: "John", korean: "요한복음", chapters: 21),
        BibleBook(number: 44, abbr: "행", english: "Acts", shortEnglish: "Acts", korean: "사도행전", chapters: 28),
        BibleBook(number: 45, abbr: "롬", english: "Romans", shortEnglish: "Rom", korean: "로마서", chapters: 16),
        BibleBook(number: 46, abbr: "고전", english: "1 Corinthians", shortEnglish: "1Cor", korean: "고린도전서", chapters: 16),
        BibleBook(number: 47, abbr: "고후", english: "2 Corinthians", shortEnglish: "2Cor", korean: "고린도후서", chapters: 13),
        BibleBook(number: 48, abbr: "갈", english: "Galatians", shortEnglish: "Gal", korean: "갈라디아서", chapters: 6),
        BibleBook(number: 49, abbr: "엡", english: "Ephesians", shortEnglish: "Eph", korean: "에베소서", chapters: 6),
        BibleBook(number: 50, abbr: "빌", english: "Philippians", shortEnglish: "Phil", korean: "빌립보서", chapters: 4),
        BibleBook(number: 51, abbr: "골", english: "Colossians", shortEnglish: "Col", korean: "골로새서", chapters: 4),
        BibleBook(number: 52, abbr: "살전", english: "1 Thessalonians", shortEnglish: "1Thess", korean: "데살로니가전서", chapters: 5),
        BibleBook(number: 53, abbr: "살후", english: "2 Thessalonians", shortEnglish: "2Thess", korean: "데살로니가후서", chapters: 3),
        BibleBook(number: 54, abbr: "딤전", english: "1 Timothy", shortEnglish: "1Tim", korean: "디모데전서", chapters: 6),
        BibleBook(number: 55, abbr: "딤후", english: "2 Timothy", shortEnglish: "2Tim", korean: "디모데후서", chapters: 4),
        BibleBook(number: 56, abbr: "딛", english: "Titus", shortEnglish: "Titus", korean: "디도서", chapters: 3),
        BibleBook(number: 57, abbr: "몬", english: "Philemon", shortEnglish: "Phlm", korean: "빌레몬서", chapters: 1),
        BibleBook(number: 58, abbr: "히", english: "Hebrews", shortEnglish: "Heb", korean: "히브리서", chapters: 13),
        BibleBook(number: 59, abbr: "약", english: "James", shortEnglish: "Jas", korean: "야고보서", chapters: 5),
        BibleBook(number: 60, abbr: "벧전", english: "1 Peter", shortEnglish: "1Pet", korean: "베드로전서", chapters: 5),
        BibleBook(number: 61, abbr: "벧후", english: "2 Peter", shortEnglish: "2Pet", korean: "베드로후서", chapters: 3),
        BibleBook(number: 62, abbr: "요일", english: "1 John", shortEnglish: "1John", korean: "요한일서", chapters: 5),
        BibleBook(number: 63, abbr: "요이", english: "2 John", shortEnglish: "2John", korean: "요한이서", chapters: 1),
        BibleBook(number: 64, abbr: "요삼", english: "3 John", shortEnglish: "3John", korean: "요한삼서", chapters: 1),
        BibleBook(number: 65, abbr: "유", english: "Jude", shortEnglish: "Jude", korean: "유다서", chapters: 1),
        BibleBook(number: 66, abbr: "계", english: "Revelation", shortEnglish: "Rev", korean: "요한계시록", chapters: 22),
    ]

    static let oldBooks = books.filter { $0.number <= 39 }
    static let newBooks = books.filter { $0.number >= 40 }

    private struct Alias {
        let text: String
        let book: BibleBook
        let ignoreCase: Bool
    }

    private static let aliases: [Alias] = buildAliases()

    static func find(_ number: Int) -> BibleBook? {
        guard number >= 1, number <= books.count else { return nil }
        return books[number - 1]
    }

    private static let maxPassageParts = 10
    private static let formatHint = "성경절의 입력 형식이 틀렸습니다. 예: 요3:16, Matt. 11:12, 12:28, Luke 17:21"

    static func tryParsePassage(_ input: String) -> PassageParse {
        let empty = "성경절을 입력하십시오."
        let trimmed = input.trimmingCharacters(in: .whitespacesAndNewlines)
        if trimmed.isEmpty {
            return .failed(empty)
        }
        var text = trimStray(normalizePassageText(trimmed))
        if text.count >= 2, text.first == "[", text.last == "]" {
            text = String(text.dropFirst().dropLast()).trimmingCharacters(in: .whitespacesAndNewlines)
        }
        let chunks = splitPassageChunks(text)
        if chunks.isEmpty {
            return .failed(formatHint)
        }
        if chunks.count > maxPassageParts {
            return .failed("성경절은 최대 \(maxPassageParts)개까지 입력할 수 있습니다.")
        }
        var parts: [PassagePart] = []
        var lastBook: BibleBook?
        for chunk in chunks {
            switch parseOnePassage(chunk, defaultBook: lastBook) {
            case .failed(let message):
                return .failed(message)
            case .ok(let part):
                parts.append(part)
                lastBook = part.book
            }
        }
        return .ok(PassageRequest(parts: parts))
    }

    private enum OneParse {
        case ok(PassagePart)
        case failed(String)
    }

    private static func parseOnePassage(_ input: String, defaultBook: BibleBook?) -> OneParse {
        let text = trimStray(input)
        if text.isEmpty {
            return .failed(formatHint)
        }
        for alias in aliases {
            guard let restIndex = matchAlias(alias, text: text) else { continue }
            let rest = stripAliasTrailer(String(text[restIndex...]))
            if rest.isEmpty { continue }
            switch tryParseSpec(rest, book: alias.book) {
            case .ok(let part):
                return .ok(part)
            case .invalid(let message):
                return .failed(message)
            case .noMatch:
                continue
            }
        }
        if let defaultBook {
            switch tryParseSpec(text, book: defaultBook) {
            case .ok(let part):
                return .ok(part)
            case .invalid(let message):
                return .failed(message)
            case .noMatch:
                break
            }
        }
        return .failed(formatHint)
    }

    /// Drops punctuation left at either end, as in "빌 2:12-13," copied from a sentence.
    private static func trimStray(_ text: String) -> String {
        text.trimmingCharacters(in: CharacterSet(charactersIn: ",.;、。").union(.whitespacesAndNewlines))
    }

    private static func normalizePassageText(_ text: String) -> String {
        // Copy/paste and smart punctuation often use en/em dashes instead of "-",
        // and a Korean keyboard can produce full-width digits and commas.
        let plain = String(text.map { character -> Character in
            guard let scalar = character.unicodeScalars.first,
                  character.unicodeScalars.count == 1,
                  (0xFF10...0xFF19).contains(scalar.value) || scalar.value == 0xFF0C,
                  let plain = Unicode.Scalar(scalar.value - 0xFEE0) else { return character }
            return Character(plain)
        })
            .replacingOccurrences(of: "\u{2013}", with: "-")
            .replacingOccurrences(of: "\u{2014}", with: "-")
            .replacingOccurrences(of: "\u{2212}", with: "-")
            .replacingOccurrences(of: "\u{FF0D}", with: "-")
        // "5장 18절부터 21절까지" reads as "5:18절-21절". The verse word stays
        // until the book is known, so "창 5절" is not taken for a chapter.
        return plain
            .replacing(#"([0-9])\s*[장편]\s*"#, "$1:")
            .replacing(#"([0-9:절])\s*(?:부터|에서|[~\x{FF5E}\x{301C}])\s*(?=[0-9])"#, "$1-")
            .replacing(#"([0-9:절])\s*까지"#, "$1")
    }

    /// Drops the verse word: "5:18절" is "5:18", and "3절" in a one-chapter book is "1:3".
    private static func dropVerseWord(_ text: String, book: BibleBook) -> String? {
        let plain = text.replacing(#"([0-9])\s*절"#, "$1")
        if plain == text || plain.contains(":") || plain.contains("\u{FF1A}") { return plain }
        return book.chapters == 1 ? "1:" + plain : nil
    }

    private static func stripAliasTrailer(_ text: String) -> String {
        var rest = text.trimmingCharacters(in: .whitespacesAndNewlines)
        while rest.hasPrefix(".") {
            rest = String(rest.dropFirst()).trimmingCharacters(in: .whitespacesAndNewlines)
        }
        return rest
    }

    private static func splitPassageChunks(_ text: String) -> [String] {
        var chunks: [String] = []
        var start = text.startIndex
        var index = text.startIndex
        while index < text.endIndex {
            if text[index] == "," {
                let after = text.index(after: index)
                let rest = String(text[after...].drop(while: \.isWhitespace))
                if !rest.isEmpty, startsWithBookAlias(rest) || startsWithChapterSpec(rest) {
                    let piece = String(text[start..<index]).trimmingCharacters(in: .whitespacesAndNewlines)
                    if !piece.isEmpty {
                        chunks.append(piece)
                    }
                    start = after
                    index = after
                    continue
                }
            }
            index = text.index(after: index)
        }
        let last = String(text[start...]).trimmingCharacters(in: .whitespacesAndNewlines)
        if !last.isEmpty {
            chunks.append(last)
        }
        return chunks
    }

    private static func startsWithBookAlias(_ text: String) -> Bool {
        aliases.contains { matchAlias($0, text: text) != nil }
    }

    private static func startsWithChapterSpec(_ text: String) -> Bool {
        fullMatch(text, #"^(\d+)\s*[:\x{FF1A}].*$"#) != nil
    }

    private enum Spec {
        case noMatch
        case invalid(String)
        case ok(PassagePart)
    }

    private static func tryParseSpec(_ input: String, book: BibleBook) -> Spec {
        guard let rest = dropVerseWord(input, book: book) else { return .noMatch }
        if let groups = fullMatch(rest, #"^(\d+)\s*[:\x{FF1A}]\s*(\d+)\s*-\s*(\d+)\s*[:\x{FF1A}]\s*(\d+)\s*$"#),
           let fromChapter = Int(groups[0]),
           let fromVerse = Int(groups[1]),
           let toChapter = Int(groups[2]),
           let toVerse = Int(groups[3]) {
            if !valid(book, fromChapter) || !valid(book, toChapter) {
                return .invalid("장 번호가 맞지 않습니다.")
            }
            if fromVerse < 1 || toVerse < 1 || toChapter < fromChapter || (toChapter == fromChapter && toVerse < fromVerse) {
                return .invalid("절 범위가 맞지 않습니다.")
            }
            var spans: [PassageSpan] = []
            if fromChapter == toChapter {
                spans.append(PassageSpan(chapter: fromChapter, startVerse: fromVerse, endVerse: toVerse))
            } else {
                spans.append(PassageSpan(chapter: fromChapter, startVerse: fromVerse, endVerse: 0))
                if toChapter - fromChapter > 1 {
                    for chapter in (fromChapter + 1)..<toChapter {
                        spans.append(PassageSpan(chapter: chapter, startVerse: 1, endVerse: 0))
                    }
                }
                spans.append(PassageSpan(chapter: toChapter, startVerse: 1, endVerse: toVerse))
            }
            return .ok(make(book, spans, "\(fromChapter):\(fromVerse)-\(toChapter):\(toVerse)", single: false))
        }

        if let groups = fullMatch(rest, #"^(\d+)\s*[:\x{FF1A}]\s*(\d+)\s*-\s*(\d+)\s*$"#),
           let chapter = Int(groups[0]),
           let fromVerse = Int(groups[1]),
           let toVerse = Int(groups[2]) {
            if !valid(book, chapter) {
                return .invalid("장 번호가 맞지 않습니다.")
            }
            if fromVerse < 1 || toVerse < fromVerse {
                return .invalid("절 범위가 맞지 않습니다.")
            }
            return .ok(make(
                book,
                [PassageSpan(chapter: chapter, startVerse: fromVerse, endVerse: toVerse)],
                "\(chapter):\(fromVerse)-\(toVerse)",
                single: fromVerse == toVerse
            ))
        }

        if let groups = fullMatch(rest, #"^(\d+)\s*[:\x{FF1A}]\s*-\s*(\d+)\s*[:\x{FF1A}]?\s*$"#),
           let fromChapter = Int(groups[0]),
           let toChapter = Int(groups[1]) {
            return chapterRange(book, fromChapter, toChapter)
        }

        if let groups = fullMatch(rest, #"^(\d+)\s*[:\x{FF1A}]\s*(\d+(?:\s*,\s*\d+)*)\s*$"#),
           let chapter = Int(groups[0]) {
            if !valid(book, chapter) {
                return .invalid("장 번호가 맞지 않습니다.")
            }
            let parts = groups[1].split(separator: ",").map { $0.trimmingCharacters(in: .whitespaces) }.filter { !$0.isEmpty }
            if parts.count > 5 {
                return .invalid("절은 최대 5개까지 입력할 수 있습니다.")
            }
            var spans: [PassageSpan] = []
            var labels: [String] = []
            for part in parts {
                guard let verse = Int(part), verse >= 1 else {
                    return .invalid("절 번호가 맞지 않습니다.")
                }
                spans.append(PassageSpan(chapter: chapter, startVerse: verse, endVerse: verse))
                labels.append(String(verse))
            }
            return .ok(make(book, spans, "\(chapter):\(labels.joined(separator: ","))", single: spans.count == 1))
        }

        if let groups = fullMatch(rest, #"^(\d+)\s*-\s*(\d+)\s*[:\x{FF1A}]?\s*$"#),
           let fromChapter = Int(groups[0]),
           let toChapter = Int(groups[1]) {
            return chapterRange(book, fromChapter, toChapter)
        }

        if let groups = fullMatch(rest, #"^(\d+)\s*[:\x{FF1A}]?\s*$"#),
           let chapter = Int(groups[0]) {
            if !valid(book, chapter) {
                return .invalid("장 번호가 맞지 않습니다.")
            }
            return .ok(make(book, [PassageSpan(chapter: chapter, startVerse: 1, endVerse: 0)], String(chapter), single: false))
        }

        return .noMatch
    }

    private static func chapterRange(_ book: BibleBook, _ fromChapter: Int, _ toChapter: Int) -> Spec {
        if !valid(book, fromChapter) || !valid(book, toChapter) {
            return .invalid("장 번호가 맞지 않습니다.")
        }
        if toChapter < fromChapter {
            return .invalid("장 범위가 맞지 않습니다.")
        }
        var spans: [PassageSpan] = []
        for chapter in fromChapter...toChapter {
            spans.append(PassageSpan(chapter: chapter, startVerse: 1, endVerse: 0))
        }
        let label = fromChapter == toChapter ? String(fromChapter) : "\(fromChapter)-\(toChapter)"
        return .ok(make(book, spans, label, single: false))
    }

    private static func valid(_ book: BibleBook, _ chapter: Int) -> Bool {
        chapter >= 1 && chapter <= book.chapters
    }

    private static func make(_ book: BibleBook, _ spans: [PassageSpan], _ label: String, single: Bool) -> PassagePart {
        PassagePart(book: book, spans: spans, spanLabel: label, isSingleVerse: single)
    }

    private static func fullMatch(_ text: String, _ pattern: String) -> [String]? {
        guard let regex = try? NSRegularExpression(pattern: pattern) else { return nil }
        let range = NSRange(text.startIndex..., in: text)
        guard let match = regex.firstMatch(in: text, range: range),
              match.range.location == 0,
              match.range.length == range.length else {
            return nil
        }
        var groups: [String] = []
        for index in 1..<match.numberOfRanges {
            guard let group = Range(match.range(at: index), in: text) else { return nil }
            groups.append(String(text[group]))
        }
        return groups
    }

    private static func matchAlias(_ alias: Alias, text: String) -> String.Index? {
        guard text.count >= alias.text.count else { return nil }
        let end = text.index(text.startIndex, offsetBy: alias.text.count)
        let head = String(text[..<end])
        let same = alias.ignoreCase
            ? head.caseInsensitiveCompare(alias.text) == .orderedSame
            : head == alias.text
        if !same { return nil }
        if end < text.endIndex, text[end].isLetter { return nil }
        return end
    }

    private static func buildAliases() -> [Alias] {
        var list: [Alias] = []
        func add(_ text: String, _ book: BibleBook, _ ignoreCase: Bool) {
            let trimmed = text.trimmingCharacters(in: .whitespacesAndNewlines)
            if trimmed.isEmpty { return }
            if list.contains(where: { item in
                item.ignoreCase == ignoreCase &&
                    (ignoreCase
                        ? item.text.caseInsensitiveCompare(trimmed) == .orderedSame
                        : item.text == trimmed)
            }) {
                return
            }
            list.append(Alias(text: trimmed, book: book, ignoreCase: ignoreCase))
        }
        for book in books {
            add(book.abbr, book, false)
            add(book.korean, book, false)
            add(book.english, book, true)
            add(book.shortEnglish, book, true)
            if !book.shortEnglish.hasSuffix(".") {
                add(book.shortEnglish + ".", book, true)
            }
        }
        add("요한1서", books[61], false)
        add("요한2서", books[62], false)
        add("요한3서", books[63], false)
        add("계시록", books[65], false)
        add("Psalm", books[18], true)
        add("Song of Solomon", books[21], true)
        let englishExtras: [(Int, [String])] = [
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
        ]
        for (number, names) in englishExtras {
            guard let book = find(number) else { continue }
            for name in names {
                add(name, book, true)
                if !name.hasSuffix(".") {
                    add(name + ".", book, true)
                }
            }
        }
        list.sort { $0.text.count > $1.text.count }
        return list
    }
}

private extension String {
    func replacing(_ pattern: String, _ template: String) -> String {
        replacingOccurrences(of: pattern, with: template, options: .regularExpression)
    }
}
