import AppKit
import SwiftUI

struct SearchPaneView: View {
    @ObservedObject var model: AppModel
    @ObservedObject var search: SearchModel
    @FocusState private var wordFocused: Bool

    var body: some View {
        VStack(alignment: .leading, spacing: 6) {
            versionRow
            ScrollView(.horizontal, showsIndicators: false) {
                queryRow
            }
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
        .padding(.top, 4)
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

    private var versionRow: some View {
        HStack(alignment: .top, spacing: 6) {
            WrapLayout(spacing: 8) {
                ForEach(model.translations) { info in
                    Toggle(info.shortName, isOn: Binding(
                        get: { search.isChecked(info.id) },
                        set: { on in
                            var next = search.checked
                            if on {
                                next.insert(info.id.lowercased())
                            } else {
                                next.remove(info.id.lowercased())
                            }
                            search.checked = next
                        }
                    ))
                    .toggleStyle(.checkbox)
                    .controlSize(.small)
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            Spacer(minLength: 8)
            versionMenu
            versionButton("A", "모든 번역") { model.setSearchVersions("all") }
            versionButton("K", "한글 성경") { model.setSearchVersions("korean") }
            versionButton("E", "영문 성경") { model.setSearchVersions("english") }
            versionButton("U", "선택 해제") { model.setSearchVersions("none") }
        }
        .padding(.horizontal, 8)
    }

    private var versionMenu: some View {
        Menu {
            Button("성경보기 버전들만") { model.useReaderVersionsForSearch() }
            let finds = model.settings.SearchFindHistory.filter { !model.describeFindHistory($0).isEmpty }
            if !finds.isEmpty {
                Divider()
                ForEach(Array(finds.enumerated()), id: \.offset) { _, entry in
                    Button(model.describeFindHistory(entry)) { model.applyFindHistory(entry) }
                }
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
    }

    private var queryRow: some View {
        HStack(spacing: 6) {
            TextField("", text: $search.word1)
                .frame(width: 140)
                .focused($wordFocused)
                .onSubmit { model.runSearch() }
            TextField("", text: $search.word2)
                .frame(width: 120)
                .onSubmit { model.runSearch() }
            TextField("", text: $search.word3)
                .frame(width: 120)
                .onSubmit { model.runSearch() }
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
            Spacer(minLength: 4)
            Button("찾기") { model.runSearch() }
                .frame(minWidth: 64)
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

    private func versionButton(_ title: String, _ help: String, action: @escaping () -> Void) -> some View {
        Button(title, action: action)
            .frame(width: 28)
            .help(help)
            .controlSize(.small)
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
