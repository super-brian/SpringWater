import AppKit
import SwiftUI

enum PassageRenderer {
    static let verseKey = NSAttributedString.Key("SpringWaterVerse")
    static let verseLimit = 1200
    static let marks: Set<Character> = [
        "\u{00B6}", "\u{00A7}", "\u{2039}", "\u{203A}", "\u{00AB}", "\u{00BB}",
        "\u{3008}", "\u{3009}", "\u{2329}", "\u{232A}", "\u{25B6}", "\u{25B7}",
        "\u{25B8}", "\u{25B9}", "\u{25BA}", "\u{25BB}", "\u{2023}", "\u{FE3D}",
        "\u{FE3E}", "\u{FF1C}", "\u{FF1E}", "\u{27E8}", "\u{27E9}",
    ]

    struct Result {
        var text: NSAttributedString
        var status: String
    }

    static func build(
        cache: BibleCache,
        columns: [TranslationInfo],
        request: PassageRequest,
        settings: AppSettings
    ) throws -> Result {
        let font = Theme.nsFont(settings.FontName, size: settings.FontSize)
        let result = NSMutableAttributedString()
        var truncated = false
        var totalShown = 0
        for (columnIndex, info) in columns.enumerated() {
            if columnIndex > 0 {
                result.append(NSAttributedString(string: "\n\n\n", attributes: [.font: font]))
            }
            let bible = try cache.get(info)
            var previousPart: PassagePart?
            var versionOnNextVerse = true
            for part in request.parts {
                let remaining = max(0, verseLimit - totalShown)
                let verses = collect(bible, part, limit: remaining)
                if totalShown + verses.count >= verseLimit { truncated = true }
                totalShown += verses.count
                let adjacent = previousPart.map { areAdjacent($0, part) } ?? false
                if previousPart != nil, !adjacent {
                    result.append(NSAttributedString(string: "\n\n", attributes: [.font: font]))
                    versionOnNextVerse = true
                }
                if verses.isEmpty {
                    if !adjacent {
                        let placeholder = placeholderVerse(part)
                        let link = verseLink(info.id, placeholder)
                        let showVersion = versionOnNextVerse && settings.ShowVersionName
                        result.append(run(
                            verseHeading(placeholder, info.shortName, settings, showVersion: showVersion) + " ",
                            font: font,
                            color: Theme.nsHeading,
                            verse: link
                        ))
                        result.append(run("해당하는 절이 없습니다.", font: font, color: .labelColor, verse: link))
                        versionOnNextVerse = false
                    }
                    previousPart = part
                    continue
                }
                var chapter = 0
                var started = false
                for verse in verses {
                    if chapter != 0 && verse.chapter != chapter {
                        result.append(NSAttributedString(string: "\n\n", attributes: [.font: font]))
                    } else if started || (previousPart != nil && adjacent) {
                        result.append(NSAttributedString(string: " ", attributes: [.font: font]))
                    }
                    chapter = verse.chapter
                    started = true
                    let link = verseLink(info.id, verse)
                    let showVersion = versionOnNextVerse && settings.ShowVersionName
                    result.append(run(
                        verseHeading(verse, info.shortName, settings, showVersion: showVersion) + " ",
                        font: font,
                        color: Theme.nsHeading,
                        verse: link
                    ))
                    result.append(run(clean(verse.text), font: font, color: .textColor, verse: link))
                    versionOnNextVerse = false
                }
                previousPart = part
                if truncated { break }
            }
            if truncated { break }
        }
        let style = NSMutableParagraphStyle()
        style.lineSpacing = 3
        style.paragraphSpacing = 0
        if result.length > 0 {
            result.addAttribute(.paragraphStyle, value: style, range: NSRange(location: 0, length: result.length))
        }
        let label = request.displayLabel
        let status = truncated ? "\(label)  앞부분 \(verseLimit)절만 표시합니다." : label
        return Result(text: result, status: status)
    }

    private static func areAdjacent(_ left: PassagePart, _ right: PassagePart) -> Bool {
        guard left.book.number == right.book.number else { return false }
        guard let last = left.spans.last, let first = right.spans.first else { return false }
        if last.endVerse <= 0 || first.startVerse <= 0 { return false }
        if last.chapter != first.chapter { return false }
        return first.startVerse == last.endVerse + 1
    }

    private static func collect(_ bible: TranslationBible, _ part: PassagePart, limit: Int) -> [VerseEntry] {
        if limit <= 0 { return [] }
        var verses: [VerseEntry] = []
        for span in part.spans {
            for verse in bible.chapter(part.book.number, span.chapter) {
                if verse.verse < span.startVerse { continue }
                if span.endVerse > 0 && verse.verse > span.endVerse { continue }
                verses.append(verse)
                if verses.count >= limit { return verses }
            }
        }
        return verses
    }

    private static func verseHeading(
        _ verse: VerseEntry,
        _ shortName: String,
        _ settings: AppSettings,
        showVersion: Bool
    ) -> String {
        VerseFormatter.heading(
            verse,
            showBook: settings.ShowBookName,
            showVersion: showVersion,
            versionName: showVersion ? shortName : nil
        )
    }

    private static func verseLink(_ translationId: String, _ verse: VerseEntry) -> String {
        "\(translationId)|\(verse.book):\(verse.chapter):\(verse.verse)"
    }

    private static func placeholderVerse(_ part: PassagePart) -> VerseEntry {
        let span = part.spans.first
        return VerseEntry(
            book: part.book.number,
            abbr: part.book.abbr,
            chapter: span?.chapter ?? 1,
            verse: max(1, span?.startVerse ?? 1),
            text: ""
        )
    }

    private static func clean(_ text: String) -> String {
        guard text.contains(where: { marks.contains($0) }) else { return text }
        return String(text.filter { !marks.contains($0) }).trimmingCharacters(in: .whitespaces)
    }

    private static func run(_ text: String, font: NSFont, color: NSColor, verse: String?) -> NSAttributedString {
        var attributes: [NSAttributedString.Key: Any] = [
            .font: font,
            .foregroundColor: color,
        ]
        if let verse {
            attributes[verseKey] = verse
        }
        return NSAttributedString(string: text, attributes: attributes)
    }
}

struct PassagePaneView: View {
    @ObservedObject var model: AppModel
    @ObservedObject var passage: PassageModel
    @FocusState private var referenceFocused: Bool

    var body: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack(alignment: .top, spacing: 6) {
                WrapLayout(spacing: 8) {
                    ForEach(model.translations) { info in
                        Toggle(info.shortName, isOn: Binding(
                            get: { passage.isChecked(info.id) },
                            set: { on in
                                var next = passage.checked
                                if on {
                                    next.insert(info.id.lowercased())
                                } else {
                                    next.remove(info.id.lowercased())
                                }
                                passage.checked = next
                            }
                        ))
                        .toggleStyle(.checkbox)
                        .controlSize(.small)
                    }
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                Spacer(minLength: 8)
                Button("입력예") { model.showExamples = true }
                    .help("성경절 입력 예")
                versionMenu
                Button("성경보기 버전들만 선택") { model.useReaderVersionsForPassage() }
                    .help("성경보기에 열린 번역만 선택")
                    .controlSize(.small)
                    .fixedSize()
                versionButton("A", "모든 번역") { model.setPassageVersions("all") }
                versionButton("K", "한글 성경") { model.setPassageVersions("korean") }
                versionButton("E", "영문 성경") { model.setPassageVersions("english") }
                versionButton("U", "선택 해제") { model.setPassageVersions("none") }
            }
            .padding(.horizontal, 8)
            HStack(spacing: 8) {
                TextField("예: 요3:16, Matt. 11:12, 12:28, Luke 17:21", text: $passage.reference)
                    .font(Theme.font(model.settings.FontName, size: model.settings.FontSize))
                    .focused($referenceFocused)
                    .onSubmit { model.runPassage() }
                Button("이동") { model.runPassage() }
                    .frame(minWidth: 64)
            }
            .padding(.horizontal, 8)
            PassageTextView(text: passage.body, token: passage.bodyToken) { link in
                model.openVerseLink(link)
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity)
        }
        .padding(.top, 4)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
        .background(Theme.paper)
        // Switching modes creates this view after passageFocus has changed, so onChange
        // alone misses the request that opened it.
        .onAppear { focusReference() }
        .onChange(of: model.passageFocus) { _, _ in focusReference() }
    }

    private func focusReference() {
        DispatchQueue.main.async {
            referenceFocused = true
            DispatchQueue.main.async {
                NSApp.sendAction(#selector(NSText.selectAll(_:)), to: nil, from: nil)
            }
        }
    }

    private var versionMenu: some View {
        let finds = model.settings.PassageFindHistory.filter { !model.describePassageFindHistory($0).isEmpty }
        return Menu {
            ForEach(Array(finds.enumerated()), id: \.offset) { _, entry in
                Button(model.describePassageFindHistory(entry)) { model.applyPassageFindHistory(entry) }
            }
        } label: {
            HStack(spacing: 6) {
                Text("찾기 기록")
                Image(systemName: "chevron.down").font(.system(size: 9))
            }
            .padding(.horizontal, 8)
            .padding(.vertical, 3)
        }
        .menuStyle(.borderlessButton)
        .fixedSize()
        .disabled(finds.isEmpty)
    }

    private func versionButton(_ title: String, _ help: String, action: @escaping () -> Void) -> some View {
        Button(title, action: action)
            .frame(width: 28)
            .help(help)
            .controlSize(.small)
    }
}

private struct PassageTextView: NSViewRepresentable {
    var text: NSAttributedString
    var token: Int
    var onVerse: (String) -> Void

    func makeCoordinator() -> Coordinator {
        Coordinator()
    }

    func makeNSView(context: Context) -> PassageScrollView {
        let scroll = PassageScrollView()
        scroll.hasVerticalScroller = true
        scroll.drawsBackground = true
        scroll.backgroundColor = Theme.nsPaper
        scroll.borderType = .noBorder
        let textView = ClickTextView(usingTextLayoutManager: false)
        textView.isEditable = false
        textView.isSelectable = true
        textView.isRichText = true
        textView.drawsBackground = true
        textView.backgroundColor = Theme.nsPaper
        textView.textContainerInset = NSSize(width: 12, height: 8)
        textView.isVerticallyResizable = true
        textView.isHorizontallyResizable = false
        textView.autoresizingMask = [.width]
        textView.textContainer?.widthTracksTextView = true
        textView.textContainer?.containerSize = NSSize(width: 0, height: CGFloat.greatestFiniteMagnitude)
        textView.minSize = NSSize(width: 0, height: 0)
        textView.maxSize = NSSize(width: CGFloat.greatestFiniteMagnitude, height: CGFloat.greatestFiniteMagnitude)
        textView.onVerse = onVerse
        scroll.documentView = textView
        return scroll
    }

    func updateNSView(_ scroll: PassageScrollView, context: Context) {
        guard let textView = scroll.documentView as? ClickTextView else { return }
        textView.onVerse = onVerse
        if context.coordinator.token != token {
            context.coordinator.token = token
            textView.textStorage?.setAttributedString(text)
            scroll.contentView.scroll(to: .zero)
            scroll.needsLayout = true
        }
    }

    final class Coordinator {
        var token = -1
    }
}

private final class PassageScrollView: NSScrollView {
    override func layout() {
        super.layout()
        guard let textView = documentView as? NSTextView else { return }
        let width = contentSize.width
        if width > 1, abs(textView.frame.width - width) > 0.5 {
            textView.frame.size.width = width
        }
        if let layout = textView.layoutManager, let container = textView.textContainer {
            layout.ensureLayout(for: container)
            let used = layout.usedRect(for: container)
            let height = max(used.height + textView.textContainerInset.height * 2 + 24, contentSize.height)
            if abs(textView.frame.height - height) > 1 {
                textView.frame.size.height = height
            }
        }
    }
}

private final class ClickTextView: NSTextView {
    var onVerse: ((String) -> Void)?

    override func mouseDown(with event: NSEvent) {
        if event.clickCount >= 2, let link = verseLink(at: event) {
            onVerse?(link)
            return
        }
        super.mouseDown(with: event)
    }

    private func verseLink(at event: NSEvent) -> String? {
        var point = convert(event.locationInWindow, from: nil)
        point.x -= textContainerInset.width
        point.y -= textContainerInset.height
        guard let layout = layoutManager, let container = textContainer, let storage = textStorage, storage.length > 0 else {
            return nil
        }
        let glyph = layout.glyphIndex(for: point, in: container, fractionOfDistanceThroughGlyph: nil)
        let index = layout.characterIndexForGlyph(at: glyph)
        if index < 0 || index >= storage.length { return nil }
        return storage.attribute(PassageRenderer.verseKey, at: index, effectiveRange: nil) as? String
    }
}
