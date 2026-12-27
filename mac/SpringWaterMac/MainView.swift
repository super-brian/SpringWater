import AppKit
import SwiftUI

struct MainView: View {
    @EnvironmentObject private var model: AppModel

    var body: some View {
        GeometryReader { geo in
            VStack(spacing: 0) {
                CommandBar(model: model)
                Divider()
                Group {
                    switch model.mode {
                    case .reader:
                        ReaderView(model: model)
                    case .search:
                        SearchPaneView(model: model, search: model.search)
                    case .passage:
                        PassagePaneView(model: model, passage: model.passage)
                    }
                }
                .frame(maxWidth: .infinity, maxHeight: .infinity)
                .frame(height: max(160, geo.size.height - 64))
                Divider()
                HStack {
                    Text(model.status)
                        .font(.system(size: 12))
                        .lineLimit(1)
                        .truncationMode(.middle)
                    Spacer()
                }
                .padding(.horizontal, 8)
                .frame(height: 22)
                .background(Color(nsColor: .windowBackgroundColor))
            }
            .frame(width: geo.size.width, height: geo.size.height, alignment: .top)
        }
        .background(WindowReader { model.attach(window: $0) })
        .background(Color(nsColor: .windowBackgroundColor))
        .onAppear {
            model.installHandlers()
            model.start()
        }
        .onChange(of: model.windowTitle) { _, title in
            model.window?.title = title
        }
        .sheet(isPresented: $model.showExamples) {
            ExampleSheet()
        }
        .sheet(isPresented: $model.showGoTo) {
            GoToSheet(model: model)
        }
    }
}

private struct CommandBar: View {
    @ObservedObject var model: AppModel

    var body: some View {
        ScrollView(.horizontal, showsIndicators: false) {
            HStack(spacing: 4) {
                ModeButton(title: "성경보기", on: model.mode == .reader) { model.showReader() }
                ModeButton(title: "단어로구절찾기", on: model.mode == .search) { model.showSearch() }
                ModeButton(title: "장절로구절찾기", on: model.mode == .passage) { model.showPassage() }
                barDivider
                iconButton("doc.on.doc", "복사") { model.copySelection() }
                textButton("A-", "글꼴 작게") { model.changeFontSize(-1) }
                textButton("A+", "글꼴 크게") { model.changeFontSize(1) }
                if model.mode == .reader {
                    barDivider
                    iconButton("backward.end.fill", "이전 책") { model.moveBook(-1) }
                    iconButton("arrowtriangle.backward.fill", "이전 장") { model.moveChapter(-1) }
                    iconButton("arrowtriangle.forward.fill", "다음 장") { model.moveChapter(1) }
                    iconButton("forward.end.fill", "다음 책") { model.moveBook(1) }
                    Text("구약")
                    bookBox(active: model.oldBook > 0) {
                        Picker("구약", selection: $model.oldBook) {
                            Text(" ").tag(0)
                            ForEach(BibleCatalog.oldBooks) { book in
                                Text(book.label).tag(book.number)
                            }
                        }
                        .labelsHidden()
                        .pickerStyle(.menu)
                        .frame(width: 188)
                    }
                    .onChange(of: model.oldBook) { _, new in model.userPickedOldBook(new) }
                    Text("신약")
                    bookBox(active: model.newBook > 0) {
                        Picker("신약", selection: $model.newBook) {
                            Text(" ").tag(0)
                            ForEach(BibleCatalog.newBooks) { book in
                                Text(book.label).tag(book.number)
                            }
                        }
                        .labelsHidden()
                        .pickerStyle(.menu)
                        .frame(width: 188)
                    }
                    .onChange(of: model.newBook) { _, new in model.userPickedNewBook(new) }
                    Picker("장", selection: $model.chapter) {
                        let count = max(1, model.toolbarBook()?.chapters ?? 1)
                        ForEach(1...count, id: \.self) { chapter in
                            Text(String(chapter)).tag(chapter)
                        }
                    }
                    .labelsHidden()
                    .pickerStyle(.menu)
                    .frame(width: 64)
                    .onChange(of: model.chapter) { _, new in model.userPickedChapter(new) }
                    Text("히스토리")
                        .padding(.leading, 8)
                    Picker("히스토리", selection: $model.historyIndex) {
                        Text(" ").tag(-1)
                        ForEach(Array(model.historyLabels.enumerated()), id: \.offset) { index, label in
                            Text(label).tag(index)
                        }
                    }
                    .labelsHidden()
                    .pickerStyle(.menu)
                    // The menu draws narrower than this frame; keep it next to its label
                    // instead of centered with a gap on the left.
                    .frame(width: 420, alignment: .leading)
                    .onChange(of: model.historyIndex) { _, new in model.userPickedHistory(new) }
                }
            }
            .padding(.horizontal, 8)
            .padding(.vertical, 4)
        }
        .frame(height: 40)
        .background(Color(nsColor: .controlBackgroundColor))
        .controlSize(.small)
    }

    private var barDivider: some View {
        Rectangle().fill(Color(white: 0.75)).frame(width: 1, height: 16).padding(.horizontal, 4)
    }

    private func iconButton(_ name: String, _ help: String, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            // Icon size is unchanged; the clickable area is the whole (larger) frame,
            // not just the icon's drawn pixels.
            Image(systemName: name)
                .frame(width: 30, height: 32)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .help(help)
    }

    private func textButton(_ title: String, _ help: String, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Text(title)
                .padding(.horizontal, 4)
                .frame(height: 32)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .fontWeight(.semibold)
        .help(help)
    }

    private func bookBox<Content: View>(active: Bool, @ViewBuilder content: () -> Content) -> some View {
        content()
            .padding(1)
            .background(active ? Theme.selectFill : Color.white)
            .overlay(
                RoundedRectangle(cornerRadius: 3)
                    .stroke(active ? Theme.selectBorder : Color.clear, lineWidth: active ? 2 : 0)
            )
            .fontWeight(active ? .semibold : .regular)
    }
}

private struct ModeButton: View {
    var title: String
    var on: Bool
    var action: () -> Void

    var body: some View {
        Button(action: action) {
            Text(title)
                .fontWeight(on ? .bold : .regular)
                .padding(.horizontal, 8)
                .padding(.vertical, 3)
                .background(on ? Theme.selectFill : Color.clear)
                .frame(height: 32)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .help(title)
    }
}

private struct GoToSheet: View {
    @ObservedObject var model: AppModel
    @Environment(\.dismiss) private var dismiss
    @FocusState private var focused: Bool
    @State private var reference = ""
    @State private var message = ""

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            Text("장/절 이동")
                .fontWeight(.semibold)
            TextField("예: 마1, 마 1:10", text: $reference)
                .focused($focused)
                .onSubmit { submit() }
                .onChange(of: reference) { _, _ in message = "" }
            HStack {
                Text(message)
                    .font(.system(size: 12))
                    .foregroundStyle(.red)
                    .lineLimit(2)
                Spacer()
                Button("취소") { dismiss() }
                    .keyboardShortcut(.cancelAction)
                Button("이동") { submit() }
            }
        }
        .font(Theme.font("Malgun Gothic", size: 14))
        .padding(18)
        .frame(width: 380)
        .onAppear { DispatchQueue.main.async { focused = true } }
    }

    private func submit() {
        if let error = model.goTo(reference) {
            message = error
            focused = true
        } else {
            dismiss()
        }
    }
}

private struct ExampleSheet: View {
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text("\"창 12:1\" (한 절)")
            Text("\"창 12:1-5\" (여러 절)")
            Text("\"창 12:5-13:3\" (장과 절을 이어서)")
            Text("\"창 12:1,3,5,9\" (절을 각각, 최대 5절)")
            Text("\"창 12\" 또는 \"창 12:\" (창세기 12장 전체)")
            Text("\"창 5-7\" 또는 \"창 5:-7:\" (창세기 5장부터 7장까지)")
            Text("\"로마서 5장 18절\" ('장'과 '절'을 써도 됩니다)")
            HStack {
                Text("Esc 나 Enter 키를 치면 닫힙니다.")
                Spacer()
                Button("닫기") { dismiss() }
                    .keyboardShortcut(.defaultAction)
            }
            .padding(.top, 8)
        }
        .font(Theme.font("Malgun Gothic", size: 14))
        .padding(18)
        .frame(minWidth: 420)
        // A button takes one shortcut, so Esc has its own invisible one.
        .background(Button("") { dismiss() }.keyboardShortcut(.cancelAction).opacity(0).accessibilityHidden(true))
    }
}

private struct WindowReader: NSViewRepresentable {
    var onWindow: (NSWindow) -> Void

    func makeNSView(context: Context) -> NSView {
        let view = NSView(frame: .zero)
        DispatchQueue.main.async { [weak view] in
            if let window = view?.window {
                onWindow(window)
            }
        }
        return view
    }

    func updateNSView(_ nsView: NSView, context: Context) {
        DispatchQueue.main.async { [weak nsView] in
            if let window = nsView?.window {
                onWindow(window)
            }
        }
    }
}
