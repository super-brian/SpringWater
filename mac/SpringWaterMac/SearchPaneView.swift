import AppKit
import SwiftUI

struct SearchPaneView: View {
    @ObservedObject var model: AppModel
    @ObservedObject var search: SearchModel
    @FocusState private var wordFocused: Bool

    var body: some View {
        VStack(alignment: .leading, spacing: 6) {
            wordRow
            ScrollView(.horizontal, showsIndicators: false) {
                optionRow
            }
            VersionChecks(
                translations: model.translations,
                checked: $search.checked,
                useReader: { model.useReaderVersionsForSearch() },
                choose: { model.setSearchVersions($0) }
            )
            .padding(.horizontal, 8)
            .padding(.vertical, 2)
            Divider()
            ScrollViewReader { proxy in
                ScrollView {
                    LazyVStack(alignment: .leading, spacing: 0) {
                        Color.clear.frame(height: 0).id("top")
                        ForEach(search.hits) { hit in
                            hitRow(hit)
                        }
                    }
                    .padding(.horizontal, 8)
                    .padding(.vertical, 4)
                }
                .onChange(of: search.scrollToken) { _, _ in
                    proxy.scrollTo("top", anchor: .top)
                }
            }
        }
        .padding(.top, 6)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
        .background(Theme.paper)
        // Switching modes creates this view after searchFocus has changed, so onChange
        // alone misses the request that opened it.
        .onAppear { focusFirstWord() }
        .onChange(of: model.searchFocus) { _, _ in focusFirstWord() }
    }

    private func focusFirstWord() {
        DispatchQueue.main.async {
            wordFocused = true
            DispatchQueue.main.async {
                NSApp.sendAction(#selector(NSText.selectAll(_:)), to: nil, from: nil)
            }
        }
    }

    private var wordRow: some View {
        HStack(spacing: 8) {
            Group {
                TextField("낱말", text: $search.word1)
                    .focused($wordFocused)
                TextField("", text: $search.word2)
                TextField("", text: $search.word3)
            }
            .font(Theme.font(model.settings.FontName, size: model.settings.FontSize))
            .onSubmit { model.runSearch() }
            Button("찾기") { model.runSearch() }
                .frame(minWidth: 64)
            findPicker
        }
        .padding(.horizontal, 8)
    }

    private var findPicker: some View {
        let finds = model.settings.SearchFindHistory.filter { !model.describeFindHistory($0).isEmpty }
        return FindPicker(
            labels: finds.map { model.describeFindHistory($0) },
            // Goes up with each finished search.
            hasResult: search.scrollToken > 0
        ) { model.applyFindHistory(finds[$0]) }
    }

    private var optionRow: some View {
        HStack(spacing: 6) {
            bookPicker($search.fromBook)
            Text("-")
            bookPicker($search.toBook)
            scopeButton("구약", "old")
            scopeButton("신약", "new")
            scopeButton("전체", "all")
            Rectangle().fill(Color(white: 0.6)).frame(width: 1, height: 14)
            scopeChoice("AND", on: search.matchAll) { search.matchAll = true }
            scopeChoice("OR", on: !search.matchAll) { search.matchAll = false }
            Toggle("판", isOn: $search.showVersion)
                .toggleStyle(.checkbox)
                .help("번역판명")
            Toggle("지움", isOn: $search.clearFirst)
                .toggleStyle(.checkbox)
                .help("찾기 전에 결과를 지움")
            Toggle("줄", isOn: $search.blankLine)
                .toggleStyle(.checkbox)
                .help("절 사이 빈 줄")
        }
        .controlSize(.small)
        .font(Theme.font(model.settings.FontName, size: max(12.0, model.settings.FontSize - 1)))
        .padding(.horizontal, 8)
        .onChange(of: search.fromBook) { _, _ in model.searchBooksChanged() }
        .onChange(of: search.toBook) { _, _ in model.searchBooksChanged() }
    }

    private func bookPicker(_ selection: Binding<Int>) -> some View {
        Picker("", selection: selection) {
            ForEach(BibleCatalog.books) { book in
                Text(book.abbr).tag(book.number)
            }
        }
        .labelsHidden()
        .pickerStyle(.menu)
        .frame(width: 72)
    }

    private func scopeButton(_ title: String, _ scope: String) -> some View {
        Button {
            // Do not toggle off: if the book range is still 창-계, 전체 must stay selected.
            model.setSearchScope(scope)
        } label: {
            HStack(spacing: 3) {
                Image(systemName: search.scope == scope ? "largecircle.fill.circle" : "circle")
                Text(title)
            }
        }
        .buttonStyle(.plain)
    }

    private func scopeChoice(_ title: String, on: Bool, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            HStack(spacing: 3) {
                Image(systemName: on ? "largecircle.fill.circle" : "circle")
                Text(title)
            }
        }
        .buttonStyle(.plain)
    }

    private func hitRow(_ hit: SearchHit) -> some View {
        Text(VerseFormatter.highlight(
            heading: hit.heading,
            text: hit.verse.text,
            terms: hit.terms,
            fontName: model.settings.FontName,
            size: model.settings.FontSize
        ))
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(.horizontal, 2)
            .padding(.bottom, search.blankLine ? 12 : 2)
            .background(search.selected.contains(hit.id) ? Theme.selectFill : Color.clear)
            .contentShape(Rectangle())
            .onTapGesture(count: 2) { model.openSearchHit(hit) }
            .onTapGesture(count: 1) {
                let flags = NSEvent.modifierFlags
                let command = flags.contains(.command) || flags.contains(.control)
                model.selectSearchHit(hit, shift: flags.contains(.shift), command: command)
            }
    }
}
