import Foundation
import SwiftUI

struct VerseEntry: Hashable {
    var book: Int
    var abbr: String
    var chapter: Int
    var verse: Int
    var text: String

    var reference: String { "\(abbr) \(chapter):\(verse)" }
}

struct TranslationInfo: Identifiable, Hashable {
    var id: String
    var displayName: String
    var shortName: String
    var files: [URL]

    var isEnglish: Bool {
        id.lowercased().hasPrefix("eng")
    }
}

enum VerseFormatter {
    static func heading(_ verse: VerseEntry, showBook: Bool, showVersion: Bool, versionName: String?) -> String {
        let body = showBook ? verse.reference : "\(verse.chapter):\(verse.verse)"
        if showVersion, let versionName, !versionName.trimmingCharacters(in: .whitespaces).isEmpty {
            return "(\(body), \(versionName))"
        }
        return "(\(body))"
    }

    static func highlight(heading: String, text: String, terms: [String], fontName: String, size: Double) -> AttributedString {
        let name = Theme.resolvedFontName(fontName)
        let bodyFont = Font.custom(name, size: CGFloat(size))
        let boldFont = Font.custom(name, size: CGFloat(size)).weight(.bold)
        let semiFont = Font.custom(name, size: CGFloat(size)).weight(.semibold)
        var result = AttributedString(heading + " ")
        result.font = boldFont
        result.foregroundColor = Theme.heading
        guard !terms.isEmpty else {
            var body = AttributedString(text)
            body.font = bodyFont
            result.append(body)
            return result
        }
        let limit = min(terms.count, Theme.termColors.count)
        var index = text.startIndex
        while index < text.endIndex {
            var bestAt: String.Index?
            var bestLength = 0
            var bestTerm = 0
            for termIndex in 0..<limit {
                let term = terms[termIndex]
                if term.isEmpty { continue }
                guard let range = text.range(of: term, options: .caseInsensitive, range: index..<text.endIndex) else {
                    continue
                }
                let length = text.distance(from: range.lowerBound, to: range.upperBound)
                if let bestAt, range.lowerBound > bestAt || (range.lowerBound == bestAt && length <= bestLength) {
                    continue
                }
                bestAt = range.lowerBound
                bestLength = length
                bestTerm = termIndex
            }
            guard let bestAt else {
                var tail = AttributedString(String(text[index...]))
                tail.font = bodyFont
                result.append(tail)
                break
            }
            if bestAt > index {
                var gap = AttributedString(String(text[index..<bestAt]))
                gap.font = bodyFont
                result.append(gap)
            }
            let end = text.index(bestAt, offsetBy: bestLength)
            var mark = AttributedString(String(text[bestAt..<end]))
            mark.font = semiFont
            mark.foregroundColor = .white
            mark.backgroundColor = Theme.termColors[bestTerm]
            result.append(mark)
            index = end
        }
        return result
    }
}

final class TranslationBible {
    private struct ChapterKey: Hashable, Comparable {
        let book: Int
        let chapter: Int

        static func < (left: ChapterKey, right: ChapterKey) -> Bool {
            (left.book, left.chapter) < (right.book, right.chapter)
        }
    }

    let info: TranslationInfo
    private var chapters: [ChapterKey: [VerseEntry]] = [:]
    /// Lowercase UTF-8 of every verse, in the same order as `chapters`. Built by the first search.
    private lazy var searchable: [ChapterKey: [[UInt8]]] = chapters.mapValues { verses in
        verses.map { Self.searchBytes($0.text) }
    }

    private init(info: TranslationInfo) {
        self.info = info
    }

    static func load(_ info: TranslationInfo) throws -> TranslationBible {
        let bible = TranslationBible(info: info)
        for file in info.files {
            let data = try Data(contentsOf: file)
            let text = decodeBdf(data)
            // Bytes, not Characters: a translation has about 31,000 lines.
            for line in Array(text.utf8).split(whereSeparator: { $0 == 0x0A || $0 == 0x0D }) {
                guard let entry = parseVerseLine(line) else { continue }
                let key = ChapterKey(book: entry.book, chapter: entry.chapter)
                bible.chapters[key, default: []].append(entry)
            }
        }
        for key in bible.chapters.keys {
            bible.chapters[key]?.sort { $0.verse < $1.verse }
        }
        return bible
    }

    func chapter(_ book: Int, _ chapter: Int) -> [VerseEntry] {
        chapters[ChapterKey(book: book, chapter: chapter)] ?? []
    }

    func search(terms: [String], matchAll: Bool, fromBook: Int, toBook: Int, limit: Int) -> [VerseEntry] {
        if terms.isEmpty || limit <= 0 { return [] }
        let start = min(fromBook, toBook)
        let end = max(fromBook, toBook)
        let needles = terms.map(Self.searchBytes)
        var hits: [VerseEntry] = []
        for key in chapters.keys.sorted() {
            if key.book < start || key.book > end { continue }
            let texts = searchable[key] ?? []
            for (index, verse) in (chapters[key] ?? []).enumerated() {
                let text = texts[index]
                let matched = matchAll
                    ? needles.allSatisfy { Self.contains(text, $0) }
                    : needles.contains { Self.contains(text, $0) }
                if !matched { continue }
                hits.append(verse)
                if hits.count >= limit { return hits }
            }
        }
        return hits
    }

    private static func searchBytes(_ text: String) -> [UInt8] {
        Array(text.precomposedStringWithCanonicalMapping.lowercased().utf8)
    }

    private static func contains(_ text: [UInt8], _ term: [UInt8]) -> Bool {
        if term.isEmpty || text.count < term.count { return false }
        return text.withUnsafeBytes { haystack in
            term.withUnsafeBytes { needle in
                memmem(haystack.baseAddress!, haystack.count, needle.baseAddress!, needle.count) != nil
            }
        }
    }
}

final class BibleCache {
    private var loaded: [String: TranslationBible] = [:]

    func get(_ info: TranslationInfo) throws -> TranslationBible {
        let key = info.id.lowercased()
        if let bible = loaded[key] { return bible }
        let bible = try TranslationBible.load(info)
        loaded[key] = bible
        return bible
    }

    func preload(_ bibles: [TranslationBible]) {
        for bible in bibles {
            loaded[bible.info.id.lowercased()] = bible
        }
    }
}

enum TranslationCatalog {
    private static let displayNames: [String: String] = [
        "korhrv": "개역한글",
        "kornkrv": "개역개정",
        "kornrsv": "새번역",
        "kornkcb": "공동번역",
        "korhchv": "개역한글 국한문",
        "korktv": "바른성경",
        "kchktv": "바른성경 국한문",
        "korcath": "가톨릭",
        "kordob": "우리말성경",
        "koreasy": "쉬운성경",
        "korhkjv": "킹제임스흠정역",
        "korkkjv": "한글킹제임스",
        "korklb": "현대인의성경",
        "kortkv": "현대어성경",
        "engesv": "ESV",
        "enggnt": "GNT",
        "enghcsb": "HCSB",
        "engisv": "ISV",
        "engkjv": "KJV",
        "engmsg": "MSG",
        "engnasb": "NASB",
        "engniv": "NIV",
        "engnkjv": "NKJV",
        "engnlt": "NLT",
        "engnrsv": "NRSV",
        "engtniv": "TNIV",
    ]

    private static let shortNames: [String: String] = [
        "kornkrv": "개정",
        "kchnkrv": "改訂",
        "korhrv": "개역",
        "korhchv": "改譯",
        "kchhrv": "改譯",
        "korktv": "바른",
        "kchktv": "바漢",
        "kornrsv": "새번역",
        "kornkcb": "공동",
        "koreasy": "쉬운",
        "kordob": "우리말",
        "korhkjv": "킹흠정",
        "korkkjv": "한글킹",
        "korklb": "현대인",
        "kortkv": "현대어",
        "korcath": "가톨릭",
        "engisv": "ISV",
        "enghcsb": "HCSB",
        "engesv": "ESV",
        "engniv": "NIV",
        "engtniv": "TNIV",
        "engnlt": "NLT",
        "engnrsv": "NRSV",
        "engnasb": "NASB",
        "engkjv": "KJV",
        "engnkjv": "NKJV",
        "enggnt": "GNT",
        "engmsg": "MSG",
    ]

    static let preferredOrder = [
        "Korhrv", "kornkrv", "kornrsv", "kornkcb", "korHChV",
        "korKTV", "kchKTV", "korcath", "kordob", "koreasy",
        "korHKJV", "korkkjv", "KORKLB", "KORTKV",
        "engESV", "engGNT", "engHCSB", "engISV", "ENGKJV", "engMSG",
        "engNASB", "engNIV", "Engnkjv", "engNLT", "Engnrsv", "engTNIV",
    ]

    static func discover(_ folder: URL) -> [TranslationInfo] {
        guard let files = try? FileManager.default.contentsOfDirectory(at: folder, includingPropertiesForKeys: nil) else {
            return []
        }
        var groups: [String: [(Int, URL)]] = [:]
        var displayKey: [String: String] = [:]
        for url in files where url.pathExtension.lowercased() == "bdf" {
            let name = url.deletingPathExtension().lastPathComponent
            guard let split = splitName(name) else { continue }
            let key = split.0.lowercased()
            groups[key, default: []].append((split.1, url))
            if displayKey[key] == nil {
                displayKey[key] = split.0
            }
        }
        var list: [TranslationInfo] = []
        for (key, items) in groups {
            let prefix = displayKey[key] ?? key
            let paths = items.sorted { $0.0 < $1.0 }.map(\.1)
            let display = displayNames[key] ?? prefix
            list.append(TranslationInfo(
                id: prefix,
                displayName: display,
                shortName: shortNames[key] ?? display,
                files: paths
            ))
        }
        list.sort { left, right in
            let leftIndex = preferredOrder.firstIndex { $0.caseInsensitiveCompare(left.id) == .orderedSame } ?? Int.max
            let rightIndex = preferredOrder.firstIndex { $0.caseInsensitiveCompare(right.id) == .orderedSame } ?? Int.max
            if leftIndex != rightIndex { return leftIndex < rightIndex }
            return left.displayName.localizedCompare(right.displayName) == .orderedAscending
        }
        return list
    }

    private static func splitName(_ name: String) -> (String, Int)? {
        var index = name.endIndex
        var digits = ""
        while index > name.startIndex {
            let previous = name.index(before: index)
            let character = name[previous]
            if character >= "0" && character <= "9" {
                digits.insert(character, at: digits.startIndex)
                index = previous
            } else {
                break
            }
        }
        guard !digits.isEmpty, let number = Int(digits) else { return nil }
        let prefix = String(name[..<index])
        if prefix.isEmpty { return nil }
        return (prefix, number)
    }
}

enum DataLocator {
    static func candidateFolders() -> [URL] {
        var candidates: [URL] = []
        if let resource = Bundle.main.resourceURL {
            candidates.append(resource.appendingPathComponent("Bibles", isDirectory: true))
            candidates.append(resource)
        }
        candidates.append(Bundle.main.bundleURL.deletingLastPathComponent())
        let home = FileManager.default.homeDirectoryForCurrentUser
        candidates.append(home.appendingPathComponent("m/SpringWater/SpringWater/Resources", isDirectory: true))
        candidates.append(home.appendingPathComponent("Library/Application Support/SpringWater", isDirectory: true))
        return candidates
    }

    static func findBibleFolder() -> URL? {
        for url in candidateFolders() where hasBdf(url) {
            return url
        }
        return nil
    }

    private static func hasBdf(_ url: URL) -> Bool {
        guard let files = try? FileManager.default.contentsOfDirectory(at: url, includingPropertiesForKeys: nil) else {
            return false
        }
        return files.contains { $0.pathExtension.lowercased() == "bdf" }
    }
}

private func decodeBdf(_ data: Data) -> String {
    if data.starts(with: [0xEF, 0xBB, 0xBF]),
       let text = String(data: data.dropFirst(3), encoding: .utf8) {
        return text
    }
    if data.starts(with: [0xFF, 0xFE]),
       let text = String(data: data, encoding: .utf16) {
        return text
    }
    let cp949 = String.Encoding(rawValue: CFStringConvertEncodingToNSStringEncoding(CFStringEncoding(0x0422)))
    if let text = String(data: data, encoding: cp949) {
        return text
    }
    let eucKr = String.Encoding(rawValue: CFStringConvertEncodingToNSStringEncoding(CFStringEncoding(0x0940)))
    if let text = String(data: data, encoding: eucKr) {
        return text
    }
    if let text = String(data: data, encoding: .utf8) {
        return text
    }
    // Some .bdf files contain a few illegal bytes for CP949 (e.g. a stray 0xFF).
    // Falling back to Latin-1 keeps English verse text and the leading book numbers,
    // so one bad file does not wipe books 11-17 for NASB.
    return String(data: data, encoding: .isoLatin1) ?? ""
}

/// Reads "01창 1:1 text": a two-digit book, its abbreviation, chapter, colon, verse, text.
private func parseVerseLine(_ line: ArraySlice<UInt8>) -> VerseEntry? {
    var index = line.startIndex

    func isDigit(_ byte: UInt8) -> Bool { byte >= 0x30 && byte <= 0x39 }
    func isSpace(_ byte: UInt8) -> Bool { byte == 0x20 || (byte >= 0x09 && byte <= 0x0D) }
    func skipSpaces() {
        while index < line.endIndex, isSpace(line[index]) { index += 1 }
    }
    func number() -> Int? {
        let start = index
        while index < line.endIndex, isDigit(line[index]) { index += 1 }
        return Int(String(decoding: line[start..<index], as: UTF8.self))
    }

    guard line.count > 2, isDigit(line[index]), isDigit(line[index + 1]) else { return nil }
    let book = Int(line[index] - 0x30) * 10 + Int(line[index + 1] - 0x30)
    index += 2
    let abbrStart = index
    while index < line.endIndex, !isSpace(line[index]) { index += 1 }
    if index == abbrStart { return nil }
    let abbr = String(decoding: line[abbrStart..<index], as: UTF8.self)
    skipSpaces()
    guard let chapter = number() else { return nil }
    skipSpaces()
    if line[index...].starts(with: [0x3A]) {
        index += 1
    } else if line[index...].starts(with: [0xEF, 0xBC, 0x9A]) { // full-width colon
        index += 3
    } else {
        return nil
    }
    skipSpaces()
    guard let verse = number() else { return nil }
    let text = String(decoding: line[index...], as: UTF8.self).trimmingCharacters(in: .whitespaces)
    return VerseEntry(book: book, abbr: abbr, chapter: chapter, verse: verse, text: text)
}
