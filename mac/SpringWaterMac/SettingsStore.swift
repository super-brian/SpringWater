import Foundation

struct HistoryColumn: Codable, Equatable {
    var Book: Int = 0
    var Chapter: Int = 0
    var Verse: Int = 0
}

struct HistoryEntry: Codable, Equatable {
    var Book: Int = 0
    var Chapter: Int = 0
    var Verse: Int = 0
    var Started: Date?
    var Columns: [HistoryColumn] = []

    enum CodingKeys: String, CodingKey {
        case Book, Chapter, Verse, Started, Columns
    }

    init(Book: Int = 0, Chapter: Int = 0, Verse: Int = 0, Started: Date? = nil, Columns: [HistoryColumn] = []) {
        self.Book = Book
        self.Chapter = Chapter
        self.Verse = Verse
        self.Started = Started
        self.Columns = Columns
    }

    init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        Book = try container.decodeIfPresent(Int.self, forKey: .Book) ?? 0
        Chapter = try container.decodeIfPresent(Int.self, forKey: .Chapter) ?? 0
        Verse = try container.decodeIfPresent(Int.self, forKey: .Verse) ?? 0
        Columns = try container.decodeIfPresent([HistoryColumn].self, forKey: .Columns) ?? []
        if let raw = try? container.decode(String.self, forKey: .Started) {
            Started = DateParsing.parse(raw)
        } else {
            Started = nil
        }
    }

    func encode(to encoder: Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(Book, forKey: .Book)
        try container.encode(Chapter, forKey: .Chapter)
        try container.encode(Verse, forKey: .Verse)
        if let Started {
            try container.encode(DateParsing.format(Started), forKey: .Started)
        } else {
            try container.encodeNil(forKey: .Started)
        }
        try container.encode(Columns, forKey: .Columns)
    }
}

struct SearchFindEntry: Codable, Equatable {
    var Words: [String] = []
    var Versions: [String] = []
    var Started: Date?

    enum CodingKeys: String, CodingKey {
        case Words, Versions, Started
    }

    init(Words: [String] = [], Versions: [String] = [], Started: Date? = nil) {
        self.Words = Words
        self.Versions = Versions
        self.Started = Started
    }

    init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        Words = try container.decodeIfPresent([String].self, forKey: .Words) ?? []
        Versions = try container.decodeIfPresent([String].self, forKey: .Versions) ?? []
        if let raw = try? container.decode(String.self, forKey: .Started) {
            Started = DateParsing.parse(raw)
        } else {
            Started = nil
        }
    }

    func encode(to encoder: Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(Words, forKey: .Words)
        try container.encode(Versions, forKey: .Versions)
        if let Started {
            try container.encode(DateParsing.format(Started), forKey: .Started)
        } else {
            try container.encodeNil(forKey: .Started)
        }
    }
}

struct PassageFindEntry: Codable, Equatable {
    var Reference: String = ""
    var Versions: [String] = []
    var Started: Date?

    enum CodingKeys: String, CodingKey {
        case Reference, Versions, Started
    }

    init(Reference: String = "", Versions: [String] = [], Started: Date? = nil) {
        self.Reference = Reference
        self.Versions = Versions
        self.Started = Started
    }

    init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        Reference = try container.decodeIfPresent(String.self, forKey: .Reference) ?? ""
        Versions = try container.decodeIfPresent([String].self, forKey: .Versions) ?? []
        if let raw = try? container.decode(String.self, forKey: .Started) {
            Started = DateParsing.parse(raw)
        } else {
            Started = nil
        }
    }

    func encode(to encoder: Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(Reference, forKey: .Reference)
        try container.encode(Versions, forKey: .Versions)
        if let Started {
            try container.encode(DateParsing.format(Started), forKey: .Started)
        } else {
            try container.encodeNil(forKey: .Started)
        }
    }
}

struct AppSettings: Codable, Equatable {
    var PaneCount: Int = 4
    var LinkPanes: Bool = true
    var VerticalLayout: Bool = true
    var ShowVersionName: Bool = true
    var ShowBookName: Bool = true
    var BlankLine: Bool = false
    var Book: Int = 1
    var Chapter: Int = 1
    var Verse: Int = 1
    var FontName: String = "Malgun Gothic"
    var FontSize: Double = 16
    var Indent: Int = 8
    var PaneTranslations: [String] = ["kornkrv", "kordob", "engNASB", "engNLT"]
    var History: [HistoryEntry] = []
    var PassageVersionSets: [[String]] = []
    var SearchVersionSets: [[String]] = []
    var SearchFindHistory: [SearchFindEntry] = []
    var PassageFindHistory: [PassageFindEntry] = []
    var WindowLeft: Double?
    var WindowTop: Double?
    var WindowWidth: Double?
    var WindowHeight: Double?
    var WindowMaximized: Bool = false

    enum CodingKeys: String, CodingKey {
        case PaneCount, LinkPanes, VerticalLayout, ShowVersionName, ShowBookName, BlankLine
        case Book, Chapter, Verse, FontName, FontSize, Indent, PaneTranslations, History
        case PassageVersionSets, SearchVersionSets, SearchFindHistory, PassageFindHistory
        case WindowLeft, WindowTop, WindowWidth, WindowHeight, WindowMaximized
    }

    init() {}

    init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        PaneCount = try container.decodeIfPresent(Int.self, forKey: .PaneCount) ?? 4
        LinkPanes = try container.decodeIfPresent(Bool.self, forKey: .LinkPanes) ?? true
        VerticalLayout = try container.decodeIfPresent(Bool.self, forKey: .VerticalLayout) ?? true
        ShowVersionName = try container.decodeIfPresent(Bool.self, forKey: .ShowVersionName) ?? true
        ShowBookName = try container.decodeIfPresent(Bool.self, forKey: .ShowBookName) ?? true
        BlankLine = try container.decodeIfPresent(Bool.self, forKey: .BlankLine) ?? false
        Book = try container.decodeIfPresent(Int.self, forKey: .Book) ?? 1
        Chapter = try container.decodeIfPresent(Int.self, forKey: .Chapter) ?? 1
        Verse = try container.decodeIfPresent(Int.self, forKey: .Verse) ?? 1
        FontName = try container.decodeIfPresent(String.self, forKey: .FontName) ?? "Malgun Gothic"
        FontSize = try container.decodeIfPresent(Double.self, forKey: .FontSize) ?? 16
        Indent = try container.decodeIfPresent(Int.self, forKey: .Indent) ?? 8
        PaneTranslations = try container.decodeIfPresent([String].self, forKey: .PaneTranslations) ?? ["kornkrv", "kordob", "engNASB", "engNLT"]
        History = try container.decodeIfPresent([HistoryEntry].self, forKey: .History) ?? []
        PassageVersionSets = try container.decodeIfPresent([[String]].self, forKey: .PassageVersionSets) ?? []
        SearchVersionSets = try container.decodeIfPresent([[String]].self, forKey: .SearchVersionSets) ?? []
        SearchFindHistory = try container.decodeIfPresent([SearchFindEntry].self, forKey: .SearchFindHistory) ?? []
        PassageFindHistory = try container.decodeIfPresent([PassageFindEntry].self, forKey: .PassageFindHistory) ?? []
        WindowLeft = try container.decodeIfPresent(Double.self, forKey: .WindowLeft)
        WindowTop = try container.decodeIfPresent(Double.self, forKey: .WindowTop)
        WindowWidth = try container.decodeIfPresent(Double.self, forKey: .WindowWidth)
        WindowHeight = try container.decodeIfPresent(Double.self, forKey: .WindowHeight)
        WindowMaximized = try container.decodeIfPresent(Bool.self, forKey: .WindowMaximized) ?? false
    }

    func encode(to encoder: Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(PaneCount, forKey: .PaneCount)
        try container.encode(LinkPanes, forKey: .LinkPanes)
        try container.encode(VerticalLayout, forKey: .VerticalLayout)
        try container.encode(ShowVersionName, forKey: .ShowVersionName)
        try container.encode(ShowBookName, forKey: .ShowBookName)
        try container.encode(BlankLine, forKey: .BlankLine)
        try container.encode(Book, forKey: .Book)
        try container.encode(Chapter, forKey: .Chapter)
        try container.encode(Verse, forKey: .Verse)
        try container.encode(FontName, forKey: .FontName)
        try container.encode(FontSize, forKey: .FontSize)
        try container.encode(Indent, forKey: .Indent)
        try container.encode(PaneTranslations, forKey: .PaneTranslations)
        try container.encode(History, forKey: .History)
        try container.encode(PassageVersionSets, forKey: .PassageVersionSets)
        try container.encode(SearchVersionSets, forKey: .SearchVersionSets)
        try container.encode(SearchFindHistory, forKey: .SearchFindHistory)
        try container.encode(PassageFindHistory, forKey: .PassageFindHistory)
        try container.encodeIfPresent(WindowLeft, forKey: .WindowLeft)
        try container.encodeIfPresent(WindowTop, forKey: .WindowTop)
        try container.encodeIfPresent(WindowWidth, forKey: .WindowWidth)
        try container.encodeIfPresent(WindowHeight, forKey: .WindowHeight)
        try container.encode(WindowMaximized, forKey: .WindowMaximized)
    }
}

enum DateParsing {
    static func parse(_ raw: String) -> Date? {
        let iso = ISO8601DateFormatter()
        iso.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        if let date = iso.date(from: raw) { return date }
        iso.formatOptions = [.withInternetDateTime]
        if let date = iso.date(from: raw) { return date }
        let trimmed = trimFraction(raw)
        if trimmed != raw {
            iso.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
            if let date = iso.date(from: trimmed) { return date }
        }
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.timeZone = TimeZone.current
        for format in ["yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ss.SSS", "yyyy-MM-dd HH:mm:ss"] {
            formatter.dateFormat = format
            if let date = formatter.date(from: raw) { return date }
        }
        return nil
    }

    static func format(_ date: Date) -> String {
        let formatter = ISO8601DateFormatter()
        formatter.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        return formatter.string(from: date)
    }

    private static func trimFraction(_ raw: String) -> String {
        guard let dot = raw.firstIndex(of: ".") else { return raw }
        var end = raw.index(after: dot)
        var count = 0
        while end < raw.endIndex, raw[end].isNumber, count < 3 {
            end = raw.index(after: end)
            count += 1
        }
        var rest = end
        while rest < raw.endIndex, raw[rest].isNumber {
            rest = raw.index(after: rest)
        }
        return String(raw[..<end]) + String(raw[rest...])
    }
}

enum SettingsStore {
    static var fileURL: URL {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
            ?? URL(fileURLWithPath: NSTemporaryDirectory())
        return base.appendingPathComponent("SpringWater/settings.json")
    }

    static func load() -> AppSettings {
        guard let data = try? Data(contentsOf: fileURL) else { return AppSettings() }
        let decoder = JSONDecoder()
        guard var settings = try? decoder.decode(AppSettings.self, from: data) else { return AppSettings() }
        settings.PaneCount = min(4, max(1, settings.PaneCount))
        if settings.FontSize < 10 || settings.FontSize > 36 {
            settings.FontSize = 16
        }
        if BibleCatalog.find(settings.Book) == nil {
            settings.Book = 1
            settings.Chapter = 1
            settings.Verse = 1
        }
        settings.History = normalize(settings.History)
        return settings
    }

    static func save(_ settings: AppSettings) {
        let folder = fileURL.deletingLastPathComponent()
        try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
        guard let data = try? encoder.encode(settings) else { return }
        try? data.write(to: fileURL, options: .atomic)
    }

    private static func normalize(_ history: [HistoryEntry]) -> [HistoryEntry] {
        var ordered: [HistoryEntry] = []
        for index in stride(from: history.count - 1, through: 0, by: -1) {
            var entry = history[index]
            let columns = entryColumns(entry)
            if columns.isEmpty { continue }
            entry.Columns = columns
            entry.Book = columns[0].Book
            entry.Chapter = columns[0].Chapter
            entry.Verse = columns[0].Verse
            if let match = ordered.firstIndex(where: { sameColumns($0.Columns, columns) }) {
                let kept = ordered.remove(at: match)
                ordered.append(kept)
            } else {
                ordered.append(entry)
            }
        }
        ordered.reverse()
        if ordered.count > 100 {
            ordered = Array(ordered.prefix(100))
        }
        return ordered
    }

    static func entryColumns(_ entry: HistoryEntry) -> [HistoryColumn] {
        if !entry.Columns.isEmpty { return entry.Columns }
        if entry.Book < 1 || entry.Chapter < 1 { return [] }
        return [HistoryColumn(Book: entry.Book, Chapter: entry.Chapter, Verse: entry.Verse)]
    }

    static func sameColumns(_ left: [HistoryColumn], _ right: [HistoryColumn]) -> Bool {
        if left.count != right.count { return false }
        for index in left.indices {
            if left[index].Book != right[index].Book || left[index].Chapter != right[index].Chapter {
                return false
            }
        }
        return true
    }
}
