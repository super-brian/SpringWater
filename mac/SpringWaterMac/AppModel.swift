import AppKit
import SwiftUI

enum AppMode {
    case reader
    case search
    case passage
}

struct VerseRow: Identifiable {
    let id: Int
    let entry: VerseEntry
    let display: String
}

final class PaneModel: ObservableObject, Identifiable {
    let id = UUID()
    @Published var translationId: String?
    @Published var book = 1
    @Published var chapter = 1
    @Published var verse = 1
    @Published var rows: [VerseRow] = []
    @Published var currentIndex = 0
    @Published var selected: Set<Int> = []
    @Published var message: String?
    @Published var scrollRequest = 0
    @Published var pulse = 0
    var anchor = 0
    var scrollAnchor: UnitPoint = .center
    var visibleCount = 12
}

struct SearchHit: Identifiable {
    let id = UUID()
    let verse: VerseEntry
    let translationId: String
    let heading: String
    let terms: [String]

    var plain: String { heading + " " + verse.text }
}

final class SearchModel: ObservableObject {
    @Published var word1 = ""
    @Published var word2 = ""
    @Published var word3 = ""
    @Published var fromBook = 1
    @Published var toBook = BibleCatalog.books.count
    @Published var scope: String? = "all"
    @Published var matchAll = true
    @Published var showVersion = true
    @Published var clearFirst = true
    @Published var blankLine = false
    @Published var checked: Set<String> = []
    @Published var hits: [SearchHit] = []
    @Published var selected: Set<UUID> = []
    @Published var scrollToken = 0
    var anchor = 0
    var adjusting = false

    func terms() -> [String] {
        var list: [String] = []
        // Use every filled box, even when an earlier one is empty.
        for word in [word1, word2, word3] where !word.trimmingCharacters(in: .whitespaces).isEmpty {
            list.append(word)
        }
        return list
    }

    func isChecked(_ id: String) -> Bool {
        checked.contains(id.lowercased())
    }

    func setChecked(_ ids: [String]) {
        checked = Set(ids.map { $0.lowercased() })
    }
}

final class PassageModel: ObservableObject {
    @Published var reference = ""
    @Published var checked: Set<String> = []
    @Published var body = NSAttributedString(string: "")
    @Published var bodyToken = 0
    var request: PassageRequest?
    var shown: (request: PassageRequest, columns: [TranslationInfo])?

    func isChecked(_ id: String) -> Bool {
        checked.contains(id.lowercased())
    }

    func setChecked(_ ids: [String]) {
        checked = Set(ids.map { $0.lowercased() })
    }
}

final class AppModel: ObservableObject {
    @Published var mode: AppMode = .reader
    @Published var status = "Ready"
    @Published var settings: AppSettings
    @Published var translations: [TranslationInfo] = []
    @Published var panes: [PaneModel] = []
    @Published var activeIndex = 0
    @Published var oldBook = 0
    @Published var newBook = 0
    @Published var chapter = 1
    @Published var historyIndex = -1
    @Published var searchFocus = 0
    @Published var passageFocus = 0
    @Published var showExamples = false
    @Published var showGoTo = false

    let search = SearchModel()
    let passage = PassageModel()
    let cache = BibleCache()
    private(set) var bibleFolder: URL?
    private var echoDepth = 0
    private var verseSync = false
    private var keyMonitor: Any?
    private var didRestore = false
    private var didStart = false
    private(set) var lookedIn: [String] = []
    private var closeObserver: NSObjectProtocol?
    weak var window: NSWindow?

    private let preferredTranslations = ["kornkrv", "kordob", "engNASB", "engNLT", "ENGKJV", "Korhrv"]

    init() {
        settings = SettingsStore.load()
        bibleFolder = DataLocator.findBibleFolder()
        if let bibleFolder {
            translations = TranslationCatalog.discover(bibleFolder)
        }
        bootstrap()
    }

    var windowTitle: String {
        let version = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? ""
        let modeName: String
        switch mode {
        case .reader:
            modeName = "성경보기"
        case .search:
            modeName = "단어로구절찾기"
        case .passage:
            modeName = "장절로구절찾기"
        }
        return "샘물 \(version) - \(modeName)"
    }

    var historyLabels: [String] {
        settings.History.map(formatHistory)
    }

    var activePane: PaneModel? {
        guard panes.indices.contains(activeIndex) else { return panes.first }
        return panes[activeIndex]
    }

    var activeBook: Int { activePane?.book ?? settings.Book }
    var activeChapter: Int { activePane?.chapter ?? settings.Chapter }

    func start() {
        guard !didStart else { return }
        didStart = true
        guard !translations.isEmpty else {
            status = "성경 파일(.bdf)을 찾지 못했습니다."
            return
        }
        var unique: [TranslationInfo] = []
        var seen = Set<String>()
        for pane in panes {
            guard let info = translation(for: pane) else { continue }
            if seen.insert(info.id.lowercased()).inserted {
                unique.append(info)
            }
        }
        let book = settings.Book
        let chapter = settings.Chapter
        let verse = settings.Verse
        DispatchQueue.global(qos: .userInitiated).async { [weak self] in
            var loaded: [TranslationBible] = []
            var failure: String?
            for info in unique {
                do {
                    loaded.append(try TranslationBible.load(info))
                } catch {
                    failure = error.localizedDescription
                }
            }
            DispatchQueue.main.async { [weak self] in
                guard let self else { return }
                self.cache.preload(loaded)
                if loaded.isEmpty, let failure {
                    for pane in self.panes {
                        pane.message = failure
                    }
                    self.status = failure
                    return
                }
                if !self.openSavedColumns() {
                    self.navigate(book: book, chapter: chapter, verse: verse, recordHistory: false, focus: false)
                }
                if self.mode == .reader { self.focusReader() }
            }
        }
    }

    func installHandlers() {
        guard keyMonitor == nil else { return }
        keyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self else { return event }
            return self.handleKey(event) ? nil : event
        }
    }

    func attach(window: NSWindow) {
        self.window = window
        window.title = windowTitle
        guard !didRestore else { return }
        didRestore = true
        restore(window)
        window.makeKeyAndOrderFront(nil)
        NSApp.activate()
        closeObserver = NotificationCenter.default.addObserver(
            forName: NSWindow.willCloseNotification,
            object: window,
            queue: .main
        ) { [weak self] note in
            guard let self, let closing = note.object as? NSWindow else { return }
            self.remember(closing)
            self.persist()
        }
    }

    func toolbarBook() -> BibleBook? {
        if oldBook > 0 { return BibleCatalog.find(oldBook) }
        if newBook > 0 { return BibleCatalog.find(newBook) }
        return BibleCatalog.find(activeBook)
    }

    func describeVersions(_ ids: [String]) -> String {
        let wanted = Set(ids.map { $0.lowercased() })
        return translations
            .filter { wanted.contains($0.id.lowercased()) }
            .map(\.shortName)
            .joined(separator: ", ")
    }

    func openDataFolder() {
        guard let bibleFolder else {
            let alert = NSAlert()
            alert.messageText = "샘물"
            alert.informativeText = "No .bdf files were found next to the program."
            alert.runModal()
            return
        }
        NSWorkspace.shared.open(bibleFolder)
    }

    func showReader() {
        let wasOpen = mode != .reader
        mode = .reader
        if wasOpen, let pane = activePane {
            syncToolbar(from: pane)
        }
        window?.title = windowTitle
    }

    func showSearch() {
        guard !translations.isEmpty else { return }
        if mode == .search {
            searchFocus += 1
            return
        }
        applyPreferredSearchVersions()
        mode = .search
        searchFocus += 1
        window?.title = windowTitle
    }

    /// ⌘F: the go-to box in the reader, and word search on the other screens.
    func findFromKeyboard() {
        if mode == .reader {
            openGoTo()
        } else {
            showSearch()
        }
    }

    func openGoTo() {
        guard !translations.isEmpty else { return }
        showReader()
        showGoTo = true
    }

    /// Moves the reader to the first verse of a reference such as "마1" or "마 1:10".
    /// Returns the message to show when the reference cannot be read.
    func goTo(_ reference: String) -> String? {
        switch BibleCatalog.tryParsePassage(reference) {
        case .failed(let message):
            return message
        case .ok(let request):
            guard let part = request.parts.first, let span = part.spans.first else { return nil }
            navigate(
                book: part.book.number,
                chapter: span.chapter,
                verse: span.startVerse,
                recordHistory: true,
                focus: true
            )
            return nil
        }
    }

    func showPassage() {
        guard !translations.isEmpty else { return }
        if mode == .passage {
            passageFocus += 1
            return
        }
        enterPassage(resetVersions: true)
        passageFocus += 1
    }

    func focusPassage() {
        guard !translations.isEmpty else { return }
        if mode != .passage {
            enterPassage(resetVersions: true)
        }
        passageFocus += 1
    }

    func setPaneCount(_ count: Int) {
        mutateSettings { $0.PaneCount = count }
        rebuildPanes(load: true)
        // The first column becomes the active one, so the toolbar has to follow it.
        if let pane = activePane { syncToolbar(from: pane) }
        syncHistorySelection()
        refreshStatus()
    }

    func setFont(_ name: String) {
        mutateSettings { $0.FontName = name }
        restylePassage()
    }

    func changeFontSize(_ delta: Double) {
        mutateSettings { $0.FontSize = min(36.0, max(10.0, $0.FontSize + delta)) }
        restylePassage()
    }

    func setLink(_ value: Bool) {
        mutateSettings { $0.LinkPanes = value }
    }

    func setVertical(_ value: Bool) {
        mutateSettings { $0.VerticalLayout = value }
    }

    func setShowVersion(_ value: Bool) {
        mutateSettings { $0.ShowVersionName = value }
        reloadAll()
        restylePassage()
        refreshStatus()
    }

    func setShowBook(_ value: Bool) {
        mutateSettings { $0.ShowBookName = value }
        reloadAll()
        restylePassage()
        refreshStatus()
    }

    func setBlankLine(_ value: Bool) {
        mutateSettings { $0.BlankLine = value }
    }

    func userPickedOldBook(_ number: Int) {
        if echoing || number <= 0 { return }
        if activePane?.book == number { return }
        navigate(book: number, chapter: 1, verse: 1, recordHistory: true, focus: true)
    }

    func userPickedNewBook(_ number: Int) {
        if echoing || number <= 0 { return }
        if activePane?.book == number { return }
        navigate(book: number, chapter: 1, verse: 1, recordHistory: true, focus: true)
    }

    func userPickedChapter(_ chapter: Int) {
        if echoing || chapter < 1 { return }
        guard let book = toolbarBook() else { return }
        if let pane = activePane, pane.book == book.number, pane.chapter == chapter { return }
        navigate(book: book.number, chapter: chapter, verse: 1, recordHistory: true, focus: false)
    }

    func userPickedHistory(_ index: Int) {
        if echoing || index < 0 || index >= settings.History.count { return }
        rememberCurrentVerses()
        openHistory(settings.History[index])
    }

    func moveChapter(_ delta: Int) {
        guard let book = BibleCatalog.find(activeBook) else { return }
        let nextChapter = activeChapter + delta
        if nextChapter < 1 {
            guard let previous = BibleCatalog.find(book.number - 1) else { return }
            navigate(book: previous.number, chapter: previous.chapters, verse: 1, recordHistory: true, focus: true)
            return
        }
        if nextChapter > book.chapters {
            guard let next = BibleCatalog.find(book.number + 1) else { return }
            navigate(book: next.number, chapter: 1, verse: 1, recordHistory: true, focus: true)
            return
        }
        navigate(book: book.number, chapter: nextChapter, verse: 1, recordHistory: true, focus: true)
    }

    func moveBook(_ delta: Int) {
        guard let next = BibleCatalog.find(activeBook + delta) else { return }
        navigate(book: next.number, chapter: 1, verse: 1, recordHistory: true, focus: true)
    }

    func setTranslation(_ pane: PaneModel, id: String) {
        pane.translationId = id
        activate(pane)
        reload(pane)
        refreshStatus()
    }

    func activate(_ pane: PaneModel) {
        guard let index = panes.firstIndex(where: { $0.id == pane.id }) else { return }
        let changed = index != activeIndex
        activeIndex = index
        if changed {
            for other in panes where other.id != pane.id {
                other.selected = []
            }
        }
        syncToolbar(from: pane)
    }

    func clickVerse(pane: PaneModel, index: Int, shift: Bool, command: Bool) {
        activate(pane)
        // A toolbar list may still hold the keyboard, which would swallow the arrow keys.
        focusReader()
        guard pane.rows.indices.contains(index) else { return }
        if shift {
            addRange(pane, pane.anchor, index)
        } else if command {
            var selected = pane.selected
            selected.insert(index)
            pane.selected = selected
            pane.anchor = index
        } else {
            pane.selected = [index]
            pane.anchor = index
        }
        pane.verse = pane.rows[index].entry.verse
        pane.currentIndex = index
        // Center a plain click like the other columns. While adding verses, the list
        // stays still so the next one does not move away from the pointer.
        if !shift && !command {
            pane.scrollAnchor = .center
            pane.scrollRequest += 1
        }
        verseChosen(pane)
    }

    func copySelection() {
        if isTextEditing() {
            NSApp.sendAction(#selector(NSText.copy(_:)), to: nil, from: nil)
            return
        }
        if mode == .search {
            copySearch()
            return
        }
        if mode == .passage { return }
        guard let pane = activePane else { return }
        let verses = pane.rows.enumerated().compactMap { index, row in
            pane.selected.contains(index) ? row.entry : nil
        }
        if verses.isEmpty {
            status = "성경절을 선택하지 않았습니다."
            return
        }
        let shortName = translation(for: pane)?.shortName
        let lines = verses.map { verse in
            VerseFormatter.heading(verse, showBook: settings.ShowBookName, showVersion: settings.ShowVersionName, versionName: shortName)
                + " " + verse.text
        }
        writeClipboard(lines)
        status = verses.count == 1 ? "Copied " + verses[0].reference : "Copied \(verses.count) verses"
    }

    func runSearch() {
        let terms = search.terms()
        if terms.isEmpty {
            status = "찾을 낱말을 입력하십시오."
            return
        }
        let selected = translations.filter { search.isChecked($0.id) }
        if selected.isEmpty {
            status = "번역판을 선택하십시오."
            return
        }
        var next = search.clearFirst ? [] : search.hits
        if search.clearFirst {
            search.selected = []
            search.anchor = 0
        }
        var remaining = 3000
        var found = 0
        do {
            for info in selected {
                if remaining <= 0 { break }
                let hits = try cache.get(info).search(
                    terms: terms,
                    matchAll: search.matchAll,
                    fromBook: search.fromBook,
                    toBook: search.toBook,
                    limit: remaining
                )
                for hit in hits {
                    let heading = VerseFormatter.heading(
                        hit,
                        showBook: true,
                        showVersion: search.showVersion,
                        versionName: search.showVersion ? info.shortName : nil
                    )
                    next.append(SearchHit(
                        verse: hit,
                        translationId: info.id,
                        heading: heading,
                        terms: terms
                    ))
                }
                found += hits.count
                remaining -= hits.count
            }
        } catch {
            status = error.localizedDescription
            return
        }
        search.hits = next
        search.scrollToken += 1
        status = remaining <= 0 ? "Showing the first 3000 verses." : "\(found) verses."
        rememberSearchFind(words: terms, versions: selected.map(\.id))
    }

    func selectSearchHit(_ hit: SearchHit, shift: Bool, command: Bool) {
        guard let index = search.hits.firstIndex(where: { $0.id == hit.id }) else { return }
        // Leave the word box, so ⌘C copies the selected verses and not the search word.
        window?.makeFirstResponder(nil)
        if shift {
            let start = min(search.anchor, index)
            let end = max(search.anchor, index)
            var selected = search.selected
            for item in start...end {
                selected.insert(search.hits[item].id)
            }
            search.selected = selected
        } else if command {
            var selected = search.selected
            selected.insert(hit.id)
            search.selected = selected
            search.anchor = index
        } else {
            search.selected = [hit.id]
            search.anchor = index
        }
    }

    func openSearchHit(_ hit: SearchHit) {
        openVerse(hit.verse, translationId: hit.translationId)
    }

    func setSearchScope(_ scope: String?) {
        search.adjusting = true
        search.scope = scope
        switch scope {
        case "old":
            search.fromBook = 1
            search.toBook = 39
        case "new":
            search.fromBook = 40
            search.toBook = BibleCatalog.books.count
        case "all":
            search.fromBook = 1
            search.toBook = BibleCatalog.books.count
        default:
            break
        }
        search.adjusting = false
    }

    func searchBooksChanged() {
        if search.adjusting { return }
        let start = min(search.fromBook, search.toBook)
        let end = max(search.fromBook, search.toBook)
        let last = BibleCatalog.books.count
        if start == 1 && end == 39 {
            search.scope = "old"
        } else if start == 40 && end == last {
            search.scope = "new"
        } else if start == 1 && end == last {
            search.scope = "all"
        } else {
            search.scope = nil
        }
    }

    func setSearchVersions(_ kind: String) {
        switch kind {
        case "all":
            search.setChecked(translations.map(\.id))
        case "korean":
            search.setChecked(translations.filter { !$0.isEnglish }.map(\.id))
        case "english":
            search.setChecked(translations.filter(\.isEnglish).map(\.id))
        default:
            search.setChecked([])
        }
    }

    func useReaderVersionsForSearch() {
        applySearchVersionChoice(readerVersionIds())
    }

    func applySearchVersionChoice(_ ids: [String]) {
        guard !translations.isEmpty else { return }
        if mode != .search {
            mode = .search
            searchFocus += 1
            window?.title = windowTitle
        }
        search.setChecked(ids)
        if !search.terms().isEmpty {
            runSearch()
        }
    }

    func applyFindHistory(_ entry: SearchFindEntry) {
        guard !translations.isEmpty else { return }
        if mode != .search {
            mode = .search
            searchFocus += 1
            window?.title = windowTitle
        }
        let words = entry.Words
        search.word1 = words.indices.contains(0) ? words[0] : ""
        search.word2 = words.indices.contains(1) ? words[1] : ""
        search.word3 = words.indices.contains(2) ? words[2] : ""
        search.setChecked(entry.Versions)
        runSearch()
    }

    func describeFindHistory(_ entry: SearchFindEntry) -> String {
        let words = entry.Words.filter { !$0.isEmpty }.joined(separator: ", ")
        let versions = describeVersions(entry.Versions)
        if words.isEmpty || versions.isEmpty { return "" }
        return "\(words) · \(versions)"
    }

    func runPassage() {
        switch BibleCatalog.tryParsePassage(passage.reference) {
        case .failed(let message):
            status = message
        case .ok(let request):
            if mode != .passage {
                enterPassage(resetVersions: true)
            }
            passage.request = request
            renderPassage()
        }
    }

    func setPassageVersions(_ kind: String) {
        switch kind {
        case "all":
            passage.setChecked(translations.map(\.id))
        case "korean":
            passage.setChecked(translations.filter { !$0.isEnglish }.map(\.id))
        case "english":
            passage.setChecked(translations.filter(\.isEnglish).map(\.id))
        default:
            passage.setChecked([])
        }
    }

    func useReaderVersionsForPassage() {
        applyPassageVersionChoice(readerVersionIds())
    }

    func applyPassageVersionChoice(_ ids: [String]) {
        guard !translations.isEmpty else { return }
        if mode != .passage {
            enterPassage(resetVersions: false)
        }
        passage.setChecked(ids)
        if passage.request != nil {
            renderPassage()
        }
    }

    func applyPassageFindHistory(_ entry: PassageFindEntry) {
        guard !translations.isEmpty else { return }
        if mode != .passage {
            enterPassage(resetVersions: false)
        }
        passage.reference = entry.Reference
        passage.setChecked(entry.Versions)
        runPassage()
    }

    func describePassageFindHistory(_ entry: PassageFindEntry) -> String {
        let reference = entry.Reference.trimmingCharacters(in: .whitespacesAndNewlines)
        let versions = describeVersions(entry.Versions)
        if reference.isEmpty || versions.isEmpty { return "" }
        return "\(reference) · \(versions)"
    }

    func openVerse(_ verse: VerseEntry, translationId: String? = nil) {
        showReader()
        applyOpenedTranslation(translationId)
        navigate(book: verse.book, chapter: verse.chapter, verse: verse.verse, recordHistory: true, focus: true)
    }

    func openVerseLink(_ value: String) {
        var payload = value
        var translationId: String?
        if let bar = value.firstIndex(of: "|") {
            translationId = String(value[..<bar])
            payload = String(value[value.index(after: bar)...])
        }
        let parts = payload.split(separator: ":")
        guard parts.count == 3,
              let book = Int(parts[0]),
              let chapter = Int(parts[1]),
              let verse = Int(parts[2]) else { return }
        showReader()
        applyOpenedTranslation(translationId)
        navigate(book: book, chapter: chapter, verse: verse, recordHistory: true, focus: true)
    }

    private func applyOpenedTranslation(_ translationId: String?) {
        guard let translationId,
              let resolved = resolvedTranslationId(translationId),
              !panes.isEmpty else { return }
        // If that version is already a 성경보기 column, keep every column as-is.
        if let match = panes.first(where: { $0.translationId?.caseInsensitiveCompare(resolved) == .orderedSame }) {
            activate(match)
            return
        }
        // Otherwise put it in the first column.
        let first = panes[0]
        if first.translationId?.caseInsensitiveCompare(resolved) != .orderedSame {
            first.translationId = resolved
        }
        activate(first)
    }

    func openHistory(_ entry: HistoryEntry) {
        let columns = SettingsStore.entryColumns(entry)
        if columns.isEmpty { return }
        if mode != .reader { showReader() }
        if columns.count == 1 {
            let column = columns[0]
            navigate(book: column.Book, chapter: column.Chapter, verse: max(1, column.Verse), recordHistory: true, focus: true)
            return
        }
        let count = min(4, max(1, columns.count))
        if panes.count != count {
            mutateSettings { $0.PaneCount = count }
            rebuildPanes(load: false)
        }
        applyColumns(columns)
        pushHistory()
        SettingsStore.save(settings)
        focusReader()
    }

    func persist() {
        mutateSettings { settings in
            settings.PaneTranslations = self.paneTranslationsToSave()
            if let active = self.activePane {
                settings.Book = active.book
                settings.Chapter = active.chapter
                settings.Verse = active.verse
            }
        }
        if !panes.isEmpty {
            pushHistory()
        }
        if let window {
            remember(window)
        }
        SettingsStore.save(settings)
    }

    private func bootstrap() {
        if BibleCatalog.find(settings.Book) == nil {
            mutateSettings {
                $0.Book = 1
                $0.Chapter = 1
                $0.Verse = 1
            }
        }
        lookedIn = DataLocator.candidateFolders().map(\.path)
        rebuildPanes(load: false)
        placeInitialColumns()
        let waiting = translations.isEmpty
            ? "성경 파일(.bdf)을 찾지 못했습니다."
            : "성경을 읽는 중..."
        for pane in panes {
            pane.message = waiting
        }
        status = waiting
    }

    private func placeInitialColumns() {
        if !settings.History.isEmpty && !panes.isEmpty {
            let columns = SettingsStore.entryColumns(settings.History[0])
            if columns.count == panes.count {
                for (index, column) in columns.enumerated() where index < panes.count {
                    panes[index].book = column.Book
                    panes[index].chapter = max(1, column.Chapter)
                    panes[index].verse = max(1, column.Verse)
                }
            }
        }
        if let pane = activePane, let book = BibleCatalog.find(pane.book) {
            syncToolbar(book: book, chapter: pane.chapter)
        }
    }

    private func navigate(book: Int, chapter: Int, verse: Int, recordHistory: Bool, focus: Bool) {
        // The startup load does not record history, and must not close a pane opened meanwhile.
        if recordHistory && mode != .reader {
            showReader()
        }
        guard let info = BibleCatalog.find(book) else {
            status = "Unknown book."
            return
        }
        rememberCurrentVerses()
        let nextChapter = min(max(1, chapter), info.chapters)
        let nextVerse = max(1, verse)
        mutateSettings {
            $0.Book = book
            $0.Chapter = nextChapter
            $0.Verse = nextVerse
        }
        syncToolbar(book: info, chapter: nextChapter)
        for pane in targetPanes() {
            pane.book = book
            pane.chapter = nextChapter
            pane.verse = nextVerse
        }
        reloadAll()
        if recordHistory {
            pushHistory()
            SettingsStore.save(settings)
        } else {
            syncHistorySelection()
        }
        refreshStatus()
        if focus { focusReader() }
    }

    private func rebuildPanes(load: Bool) {
        let previous = panes.map { ($0.translationId, $0.book, $0.chapter, $0.verse) }
        let count = min(4, max(1, settings.PaneCount))
        mutateSettings {
            $0.PaneCount = count
            $0.PaneTranslations = self.paneTranslationsToSave()
        }
        var next: [PaneModel] = []
        for index in 0..<count {
            let pane = PaneModel()
            if index < previous.count, let id = previous[index].0, !id.isEmpty {
                pane.translationId = resolvedTranslationId(id) ?? defaultTranslation(index)
            } else {
                pane.translationId = defaultTranslation(index)
            }
            if index < previous.count, previous[index].1 > 0 {
                pane.book = previous[index].1
                pane.chapter = max(1, previous[index].2)
                pane.verse = max(1, previous[index].3)
            } else {
                pane.book = settings.Book
                pane.chapter = settings.Chapter
                pane.verse = settings.Verse
            }
            next.append(pane)
        }
        panes = next
        activeIndex = 0
        if load {
            reloadAll()
        }
    }

    /// Open columns first, then the saved choices of columns that are not open now.
    private func paneTranslationsToSave() -> [String] {
        if translations.isEmpty { return settings.PaneTranslations }
        return panes.map { $0.translationId ?? "" } + settings.PaneTranslations.dropFirst(panes.count)
    }

    private func reloadAll() {
        for pane in panes {
            reload(pane)
        }
    }

    private func reload(_ pane: PaneModel) {
        guard let info = translation(for: pane) else {
            pane.message = "No translation."
            pane.rows = []
            pane.selected = []
            return
        }
        do {
            let verses = try cache.get(info).chapter(pane.book, pane.chapter)
            if verses.isEmpty {
                pane.message = "No verses in this chapter."
                pane.rows = []
                pane.selected = []
                return
            }
            pane.message = nil
            pane.rows = verses.enumerated().map { index, verse in
                VerseRow(
                    id: index,
                    entry: verse,
                    display: VerseFormatter.heading(
                        verse,
                        showBook: settings.ShowBookName,
                        showVersion: settings.ShowVersionName,
                        versionName: info.shortName
                    ) + " " + verse.text
                )
            }
            let match = pane.rows.firstIndex { $0.entry.verse == pane.verse } ?? (pane.rows.count - 1)
            pane.currentIndex = match
            pane.verse = pane.rows[match].entry.verse
            pane.anchor = match
            pane.selected = []
            pane.scrollAnchor = .center
            pane.scrollRequest += 1
        } catch {
            pane.message = error.localizedDescription
            pane.rows = []
            pane.selected = []
        }
    }

    private func refreshStatus() {
        guard let pane = activePane, let book = BibleCatalog.find(pane.book) else { return }
        let name = translation(for: pane)?.displayName ?? ""
        status = "\(book.korean) \(pane.chapter):\(pane.verse)  \(name)"
    }

    private func targetPanes() -> [PaneModel] {
        if settings.LinkPanes { return panes }
        if let activePane { return [activePane] }
        return []
    }

    private func translation(for pane: PaneModel) -> TranslationInfo? {
        guard let id = pane.translationId else { return nil }
        return translations.first { $0.id.caseInsensitiveCompare(id) == .orderedSame }
    }

    private func resolvedTranslationId(_ id: String) -> String? {
        translations.first { $0.id.caseInsensitiveCompare(id) == .orderedSame }?.id
    }

    private func defaultTranslation(_ index: Int) -> String? {
        if index < settings.PaneTranslations.count {
            let saved = settings.PaneTranslations[index]
            if let id = resolvedTranslationId(saved) { return id }
        }
        if index < preferredTranslations.count, let id = resolvedTranslationId(preferredTranslations[index]) {
            return id
        }
        guard !translations.isEmpty else { return nil }
        return translations[min(index, translations.count - 1)].id
    }

    private func syncToolbar(book: BibleBook, chapter: Int) {
        beginEcho()
        if book.number <= 39 {
            oldBook = book.number
            newBook = 0
        } else {
            oldBook = 0
            newBook = book.number
        }
        self.chapter = chapter
    }

    private func syncToolbar(from pane: PaneModel) {
        guard let book = BibleCatalog.find(pane.book) else { return }
        mutateSettings {
            $0.Book = pane.book
            $0.Chapter = pane.chapter
            $0.Verse = pane.verse
        }
        syncToolbar(book: book, chapter: pane.chapter)
        window?.title = windowTitle
    }

    private func verseChosen(_ pane: PaneModel) {
        guard pane.rows.indices.contains(pane.currentIndex) else { return }
        let verse = pane.rows[pane.currentIndex].entry
        if let book = BibleCatalog.find(verse.book) {
            let name = translation(for: pane)?.displayName ?? ""
            status = "\(book.korean) \(verse.chapter):\(verse.verse)  \(name)"
        }
        if verseSync { return }
        verseSync = true
        defer { verseSync = false }
        for other in panes where other.id != pane.id && other.book == verse.book && other.chapter == verse.chapter {
            matchVerse(other, verse.verse)
        }
    }

    private func matchVerse(_ pane: PaneModel, _ verse: Int) {
        guard let index = pane.rows.firstIndex(where: { $0.entry.verse == verse }) else { return }
        pane.selected = []
        pane.verse = verse
        pane.currentIndex = index
        pane.scrollAnchor = .center
        pane.scrollRequest += 1
    }

    private func addRange(_ pane: PaneModel, _ from: Int, _ to: Int) {
        if pane.rows.isEmpty { return }
        let start = min(max(0, min(from, to)), pane.rows.count - 1)
        let end = min(max(0, max(from, to)), pane.rows.count - 1)
        var selected = pane.selected
        if start <= end {
            for index in start...end {
                selected.insert(index)
            }
        }
        pane.selected = selected
    }

    private func moveVerse(delta: Int, extend: Bool) {
        guard let pane = activePane, !pane.rows.isEmpty else { return }
        let index = pane.rows.firstIndex(where: { $0.entry.verse == pane.verse })
            ?? min(max(0, pane.anchor), pane.rows.count - 1)
        let next = index + delta
        if next < 0 || next >= pane.rows.count {
            if !extend {
                if delta < 0 {
                    moveToPreviousChapterEnd()
                } else {
                    pane.pulse += 1
                }
            }
            return
        }
        if extend {
            addRange(pane, pane.anchor, next)
        }
        pane.verse = pane.rows[next].entry.verse
        pane.currentIndex = next
        pane.scrollAnchor = .center
        pane.scrollRequest += 1
        verseChosen(pane)
    }

    private func moveVerseJump(_ delta: Int) {
        guard let pane = activePane, !pane.rows.isEmpty else { return }
        let index = pane.rows.firstIndex(where: { $0.entry.verse == pane.verse })
            ?? min(max(0, pane.anchor), pane.rows.count - 1)
        let next = min(max(0, index + delta), pane.rows.count - 1)
        if next == index { return }
        pane.verse = pane.rows[next].entry.verse
        pane.currentIndex = next
        pane.scrollAnchor = .center
        pane.scrollRequest += 1
        verseChosen(pane)
    }

    private func moveVerseToEnd(first: Bool) {
        guard let pane = activePane, !pane.rows.isEmpty else { return }
        let index = pane.rows.firstIndex(where: { $0.entry.verse == pane.verse })
            ?? min(max(0, pane.anchor), pane.rows.count - 1)
        let next = first ? 0 : pane.rows.count - 1
        if next == index { return }
        pane.verse = pane.rows[next].entry.verse
        pane.currentIndex = next
        pane.scrollAnchor = .center
        pane.scrollRequest += 1
        verseChosen(pane)
    }

    private func switchActiveColumn(forward: Bool) {
        guard panes.count > 1 else { return }
        let next = forward
            ? (activeIndex + 1) % panes.count
            : (activeIndex - 1 + panes.count) % panes.count
        activate(panes[next])
    }

    private func movePage(_ direction: Int) {
        guard let pane = activePane, !pane.rows.isEmpty else { return }
        let index = pane.rows.firstIndex(where: { $0.entry.verse == pane.verse }) ?? 0
        let jump = max(1, pane.visibleCount)
        let next = min(max(0, index + (direction < 0 ? -jump : jump)), pane.rows.count - 1)
        if next == index { return }
        pane.verse = pane.rows[next].entry.verse
        pane.currentIndex = next
        pane.scrollAnchor = .top
        pane.scrollRequest += 1
        verseChosen(pane)
    }

    private func moveToPreviousChapterEnd() {
        guard var book = BibleCatalog.find(activeBook) else { return }
        var chapter = activeChapter - 1
        if chapter < 1 {
            guard let previous = BibleCatalog.find(book.number - 1) else { return }
            book = previous
            chapter = book.chapters
        }
        let verse = lastVerse(book: book.number, chapter: chapter)
        navigate(book: book.number, chapter: chapter, verse: verse, recordHistory: true, focus: true)
    }

    private func lastVerse(book: Int, chapter: Int) -> Int {
        guard let pane = activePane, let info = translation(for: pane) else { return 1 }
        guard let bible = try? cache.get(info) else { return 1 }
        return bible.chapter(book, chapter).last?.verse ?? 1
    }

    private func enterPassage(resetVersions: Bool) {
        if resetVersions {
            applyPreferredPassageVersions()
        }
        mode = .passage
        window?.title = windowTitle
    }

    private func renderPassage() {
        guard let request = passage.request else { return }
        let columns = translations.filter { passage.isChecked($0.id) }
        if columns.isEmpty {
            status = "번역판을 선택하십시오."
            return
        }
        do {
            let rendered = try PassageRenderer.build(
                cache: cache,
                columns: columns,
                request: request,
                settings: settings
            )
            passage.shown = (request, columns)
            passage.body = rendered.text
            passage.bodyToken += 1
            status = rendered.status
            rememberPassageFind(reference: passage.reference, versions: columns.map(\.id))
        } catch {
            status = error.localizedDescription
        }
    }

    /// Redraws the shown passage after a font or heading option changes.
    private func restylePassage() {
        guard let shown = passage.shown,
              let rendered = try? PassageRenderer.build(
                  cache: cache,
                  columns: shown.columns,
                  request: shown.request,
                  settings: settings
              ) else { return }
        passage.body = rendered.text
        passage.bodyToken += 1
    }

    private func applyPreferredSearchVersions() {
        for set in settings.SearchVersionSets where !describeVersions(set).isEmpty {
            search.setChecked(set)
            return
        }
        search.setChecked(readerVersionIds())
    }

    private func applyPreferredPassageVersions() {
        for set in settings.PassageVersionSets where !describeVersions(set).isEmpty {
            passage.setChecked(set)
            return
        }
        passage.setChecked(readerVersionIds())
    }

    private func readerVersionIds() -> [String] {
        var seen = Set<String>()
        var result: [String] = []
        for pane in panes {
            guard let id = pane.translationId, !id.isEmpty else { continue }
            let key = id.lowercased()
            if seen.contains(key) { continue }
            seen.insert(key)
            result.append(id)
        }
        return result
    }

    private func rememberSearchFind(words: [String], versions: [String]) {
        guard !words.isEmpty, !versions.isEmpty else { return }
        mutateSettings { settings in
            let versionKey = versions.joined(separator: "\n").lowercased()
            settings.SearchVersionSets.removeAll { $0.joined(separator: "\n").lowercased() == versionKey }
            settings.SearchVersionSets.insert(versions, at: 0)
            if settings.SearchVersionSets.count > 20 {
                settings.SearchVersionSets = Array(settings.SearchVersionSets.prefix(20))
            }

            let findKey = (words.joined(separator: "\n") + "\n|\n" + versions.joined(separator: "\n")).lowercased()
            settings.SearchFindHistory.removeAll { entry in
                let key = (entry.Words.joined(separator: "\n") + "\n|\n" + entry.Versions.joined(separator: "\n")).lowercased()
                return key == findKey
            }
            settings.SearchFindHistory.insert(
                SearchFindEntry(Words: words, Versions: versions, Started: Date()),
                at: 0
            )
            if settings.SearchFindHistory.count > 100 {
                settings.SearchFindHistory = Array(settings.SearchFindHistory.prefix(100))
            }
        }
    }

    private func rememberPassageFind(reference: String, versions: [String]) {
        let trimmed = reference.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmed.isEmpty, !versions.isEmpty else { return }
        mutateSettings { settings in
            let versionKey = versions.joined(separator: "\n").lowercased()
            settings.PassageVersionSets.removeAll { $0.joined(separator: "\n").lowercased() == versionKey }
            settings.PassageVersionSets.insert(versions, at: 0)
            if settings.PassageVersionSets.count > 20 {
                settings.PassageVersionSets = Array(settings.PassageVersionSets.prefix(20))
            }

            let findKey = (trimmed + "\n|\n" + versions.joined(separator: "\n")).lowercased()
            settings.PassageFindHistory.removeAll { entry in
                let key = (entry.Reference.trimmingCharacters(in: .whitespacesAndNewlines)
                    + "\n|\n" + entry.Versions.joined(separator: "\n")).lowercased()
                return key == findKey
            }
            settings.PassageFindHistory.insert(
                PassageFindEntry(Reference: trimmed, Versions: versions, Started: Date()),
                at: 0
            )
            if settings.PassageFindHistory.count > 100 {
                settings.PassageFindHistory = Array(settings.PassageFindHistory.prefix(100))
            }
        }
    }

    private func copySearch() {
        let lines = search.hits.filter { search.selected.contains($0.id) }.map(\.plain)
        if lines.isEmpty {
            status = "성경절을 선택하지 않았습니다."
            return
        }
        writeClipboard(lines)
        status = lines.count == 1 ? "Copied 1 verse" : "Copied \(lines.count) verses"
    }

    private func writeClipboard(_ lines: [String]) {
        NSPasteboard.general.clearContents()
        NSPasteboard.general.setString(lines.joined(separator: "\n"), forType: .string)
    }

    private func pushHistory() {
        if panes.isEmpty { return }
        let columns = panes.map { HistoryColumn(Book: $0.book, Chapter: $0.chapter, Verse: $0.verse) }
        var history = settings.History
        let entry: HistoryEntry
        if let index = history.firstIndex(where: { SettingsStore.sameColumns(SettingsStore.entryColumns($0), columns) }) {
            entry = history.remove(at: index)
        } else {
            entry = HistoryEntry(Started: Date())
        }
        var stored = entry
        stored.Columns = columns
        stored.Book = columns[0].Book
        stored.Chapter = columns[0].Chapter
        stored.Verse = columns[0].Verse
        history.insert(stored, at: 0)
        if history.count > 100 {
            history = Array(history.prefix(100))
        }
        mutateSettings { $0.History = history }
        syncHistorySelection()
    }

    /// Before leaving the shown chapters, store each column's current verse in their
    /// history entry (in place, without reordering) so reopening it from history
    /// returns to that verse instead of verse 1.
    private func rememberCurrentVerses() {
        if panes.isEmpty { return }
        let columns = panes.map { HistoryColumn(Book: $0.book, Chapter: $0.chapter, Verse: $0.verse) }
        guard let index = settings.History.firstIndex(where: { SettingsStore.sameColumns(SettingsStore.entryColumns($0), columns) }) else { return }
        if settings.History[index].Columns == columns { return }
        mutateSettings {
            $0.History[index].Columns = columns
            $0.History[index].Verse = columns[0].Verse
        }
    }

    private func openSavedColumns() -> Bool {
        if settings.History.isEmpty || panes.isEmpty { return false }
        let columns = SettingsStore.entryColumns(settings.History[0])
        if columns.count != panes.count { return false }
        applyColumns(columns)
        syncHistorySelection()
        return true
    }

    private func applyColumns(_ columns: [HistoryColumn]) {
        for (index, column) in columns.enumerated() where index < panes.count {
            panes[index].book = column.Book
            panes[index].chapter = column.Chapter
            panes[index].verse = max(1, column.Verse)
        }
        if let pane = activePane, let book = BibleCatalog.find(pane.book) {
            mutateSettings {
                $0.Book = pane.book
                $0.Chapter = pane.chapter
                $0.Verse = pane.verse
            }
            syncToolbar(book: book, chapter: pane.chapter)
        }
        reloadAll()
        refreshStatus()
    }

    private func syncHistorySelection() {
        let columns = panes.map { HistoryColumn(Book: $0.book, Chapter: $0.chapter, Verse: $0.verse) }
        let index = settings.History.firstIndex { SettingsStore.sameColumns(SettingsStore.entryColumns($0), columns) } ?? -1
        beginEcho()
        historyIndex = index
    }

    private static let historyDateFormatter: DateFormatter = {
        let formatter = DateFormatter()
        formatter.dateFormat = "yyyy-MM-dd HH:mm"
        return formatter
    }()

    private func formatHistory(_ entry: HistoryEntry) -> String {
        let names = SettingsStore.entryColumns(entry).map { column -> String in
            guard let book = BibleCatalog.find(column.Book) else { return "?" }
            return "\(book.abbr) \(column.Chapter)"
        }
        let name = names.joined(separator: ", ")
        guard let started = entry.Started else { return name }
        return name + "  " + Self.historyDateFormatter.string(from: started)
    }

    private func restore(_ window: NSWindow) {
        guard let left = settings.WindowLeft,
              let top = settings.WindowTop,
              let width = settings.WindowWidth,
              let height = settings.WindowHeight,
              width >= 800,
              height >= 480,
              left.isFinite,
              top.isFinite else { return }
        let center = NSPoint(x: left + width / 2, y: top + height / 2)
        guard NSScreen.screens.contains(where: { $0.frame.contains(center) }) else { return }
        window.setFrame(NSRect(x: left, y: top, width: width, height: height), display: true)
    }

    private func remember(_ window: NSWindow) {
        let frame = window.frame
        mutateSettings {
            $0.WindowLeft = frame.origin.x
            $0.WindowTop = frame.origin.y
            $0.WindowWidth = frame.size.width
            $0.WindowHeight = frame.size.height
            $0.WindowMaximized = window.isZoomed
        }
    }

    private func focusReader() {
        window?.makeFirstResponder(window?.contentView)
    }

    private var echoing: Bool { echoDepth > 0 }

    private func beginEcho() {
        echoDepth += 1
        DispatchQueue.main.async { [weak self] in
            guard let self else { return }
            self.echoDepth = max(0, self.echoDepth - 1)
        }
    }

    private func mutateSettings(_ body: (inout AppSettings) -> Void) {
        var copy = settings
        body(&copy)
        settings = copy
    }

    private func handleKey(_ event: NSEvent) -> Bool {
        if NSApp.mainMenu?.highlightedItem != nil { return false }
        let mods = event.modifierFlags.intersection([.command, .shift, .option, .control])
        if mods == .command, let chars = event.charactersIgnoringModifiers?.lowercased() {
            if chars == "f" {
                findFromKeyboard()
                return true
            }
            if chars == "g" {
                focusPassage()
                return true
            }
            if chars == "c" {
                if isTextEditing() { return false }
                copySelection()
                return true
            }
        }
        if mode != .reader || panes.isEmpty { return false }
        if isTextEditing() || isPopupFocused() { return false }
        if let eventWindow = event.window, let window, eventWindow != window { return false }
        if event.keyCode == 53 {
            let had = panes.contains { !$0.selected.isEmpty }
            if !had { return false }
            for pane in panes {
                pane.selected = []
            }
            return true
        }
        if (mods.isEmpty || mods == .shift), event.keyCode == 48 {
            switchActiveColumn(forward: mods.isEmpty)
            return true
        }
        if mods == .option {
            switch event.specialKey {
            case .upArrow:
                moveVerseJump(-10)
                return true
            case .downArrow:
                moveVerseJump(10)
                return true
            default:
                break
            }
        }
        if mods == .command {
            switch event.specialKey {
            case .upArrow:
                moveVerseToEnd(first: true)
                return true
            case .downArrow:
                moveVerseToEnd(first: false)
                return true
            default:
                break
            }
        }
        if mods.contains(.command) || mods.contains(.option) || mods.contains(.control) {
            return false
        }
        let shift = mods.contains(.shift)
        switch event.specialKey {
        case .leftArrow:
            moveChapter(-1)
            return true
        case .rightArrow:
            moveChapter(1)
            return true
        case .pageUp:
            movePage(-1)
            return true
        case .pageDown:
            movePage(1)
            return true
        case .upArrow:
            moveVerse(delta: -1, extend: shift)
            return true
        case .downArrow:
            moveVerse(delta: 1, extend: shift)
            return true
        default:
            return false
        }
    }

    private func isTextEditing() -> Bool {
        NSApp.keyWindow?.firstResponder is NSTextView
    }

    private func isPopupFocused() -> Bool {
        guard let view = NSApp.keyWindow?.firstResponder as? NSView else { return false }
        var current: NSView? = view
        while let node = current {
            if node is NSPopUpButton || node is NSComboBox || node is NSTextField {
                return true
            }
            current = node.superview
        }
        return false
    }
}
