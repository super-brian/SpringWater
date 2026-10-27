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
        for (index, info) in columns.enumerated() {
            let verses = try collect(cache.get(info), request)
            if verses.count >= verseLimit { truncated = true }
            if index > 0 {
                result.append(NSAttributedString(string: "\n", attributes: [.font: font]))
            }
            result.append(run(heading(request, info.shortName, settings) + " ", font: font, color: Theme.nsHeading, verse: nil))
            if verses.isEmpty {
                result.append(run("해당하는 절이 없습니다.", font: font, color: .labelColor, verse: nil))
                continue
            }
            var chapter = 0
            for verse in verses {
                if chapter != 0 && verse.chapter != chapter {
                    result.append(NSAttributedString(string: "\n\n", attributes: [.font: font]))
                } else if chapter != 0 {
                    result.append(NSAttributedString(string: " ", attributes: [.font: font]))
                }
                chapter = verse.chapter
                let link = "\(verse.book):\(verse.chapter):\(verse.verse)"
                result.append(run("[\(verse.verse)]", font: font, color: Theme.nsNumber, verse: link))
                result.append(run(clean(verse.text), font: font, color: .textColor, verse: link))
            }
        }
        let style = NSMutableParagraphStyle()
        style.lineSpacing = 3
        style.paragraphSpacing = 14
        if result.length > 0 {
            result.addAttribute(.paragraphStyle, value: style, range: NSRange(location: 0, length: result.length))
        }
        let label = "\(request.book.korean) \(request.spanLabel)"
        let status = truncated ? "\(label)  앞부분 \(verseLimit)절만 표시합니다." : label
        return Result(text: result, status: status)
    }

    private static func collect(_ bible: TranslationBible, _ request: PassageRequest) -> [VerseEntry] {
        var verses: [VerseEntry] = []
        for span in request.spans {
            for verse in bible.chapter(request.book.number, span.chapter) {
                if verse.verse < span.startVerse { continue }
                if span.endVerse > 0 && verse.verse > span.endVerse { continue }
                verses.append(verse)
                if verses.count >= verseLimit { return verses }
            }
        }
        return verses
    }

    private static func heading(_ request: PassageRequest, _ shortName: String, _ settings: AppSettings) -> String {
        let body = settings.ShowBookName ? request.book.abbr + " " + request.spanLabel : request.spanLabel
        if settings.ShowVersionName && !shortName.isEmpty {
            return "(\(body), \(shortName))"
        }
        return "(\(body))"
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
                versionButton("A", "모든 번역") { model.setPassageVersions("all") }
                versionButton("K", "한글 성경") { model.setPassageVersions("korean") }
                versionButton("E", "영문 성경") { model.setPassageVersions("english") }
                versionButton("U", "선택 해제") { model.setPassageVersions("none") }
            }
            .padding(.horizontal, 8)
            HStack(spacing: 8) {
                TextField("예: 요3:16, 창 12:1-5, 창 12:5-13:3", text: $passage.reference)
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
        .onChange(of: model.passageFocus) { _, _ in
            referenceFocused = true
            DispatchQueue.main.async {
                NSApp.sendAction(#selector(NSText.selectAll(_:)), to: nil, from: nil)
            }
        }
    }

    private var versionMenu: some View {
        Menu {
            Button("성경보기 버전들만") { model.useReaderVersionsForPassage() }
            let sets = model.settings.PassageVersionSets.filter { !model.describeVersions($0).isEmpty }
            if !sets.isEmpty {
                Divider()
                ForEach(Array(sets.enumerated()), id: \.offset) { _, set in
                    Button(model.describeVersions(set)) { model.applyPassageVersionChoice(set) }
                }
            }
        } label: {
            HStack(spacing: 6) {
                Text("버전 기록")
                Image(systemName: "chevron.down").font(.system(size: 9))
            }
            .padding(.horizontal, 8)
            .padding(.vertical, 3)
        }
        .menuStyle(.borderlessButton)
        .fixedSize()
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
