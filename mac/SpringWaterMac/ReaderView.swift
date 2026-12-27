import AppKit
import SwiftUI

struct ReaderView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        let vertical = model.settings.VerticalLayout
        Group {
            if model.translations.isEmpty {
                missingFiles
            } else if vertical {
                HStack(spacing: 0) {
                    columns(vertical: true)
                }
            } else {
                VStack(spacing: 0) {
                    columns(vertical: false)
                }
            }
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
    }

    private var missingFiles: some View {
        VStack(alignment: .leading, spacing: 10) {
            Text("성경 파일(.bdf)을 찾지 못했습니다.")
                .font(.system(size: 18, weight: .semibold))
            Text("성경 파일은 빌드할 때 앱 안으로 복사됩니다.")
                .font(.system(size: 13))
            Text(model.lookedIn.joined(separator: "\n"))
                .font(.system(size: 12, design: .monospaced))
                .textSelection(.enabled)
        }
        .foregroundStyle(Color.black)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
        .padding(24)
        .background(Theme.paneColors[0])
    }

    @ViewBuilder
    private func columns(vertical: Bool) -> some View {
        ForEach(Array(model.panes.enumerated()), id: \.element.id) { index, pane in
            PaneColumn(
                model: model,
                pane: pane,
                index: index,
                vertical: vertical,
                showDivider: index < model.panes.count - 1
            )
        }
    }
}

private struct PaneColumn: View {
    @ObservedObject var model: AppModel
    @ObservedObject var pane: PaneModel
    var index: Int
    var vertical: Bool
    var showDivider: Bool

    private var paneColor: Color {
        Theme.paneColors[index % Theme.paneColors.count]
    }

    private var isActive: Bool {
        model.panes.indices.contains(model.activeIndex) && model.panes[model.activeIndex].id == pane.id
    }

    private var location: String {
        guard let book = BibleCatalog.find(pane.book) else { return "" }
        return "\(book.abbr) \(pane.chapter)"
    }

    var body: some View {
        VStack(spacing: 0) {
            header
            if let message = pane.message {
                Text(message)
                    .font(Theme.font(model.settings.FontName, size: model.settings.FontSize))
                    .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
                    .padding(12)
            } else {
                verses
                    .layoutPriority(1)
            }
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .background(paneColor)
        .overlay(alignment: .top) { edge }
        .overlay(alignment: .bottom) { edge }
        .overlay(alignment: .trailing) {
            if vertical && showDivider { edgeWidth }
        }
        .overlay(alignment: .bottom) {
            if !vertical && showDivider { edge }
        }
    }

    private var edge: some View {
        Rectangle().fill(Color(red: 60 / 255.0, green: 60 / 255.0, blue: 60 / 255.0, opacity: 48 / 255.0)).frame(height: 1)
    }

    private var edgeWidth: some View {
        Rectangle().fill(Color(red: 60 / 255.0, green: 60 / 255.0, blue: 60 / 255.0, opacity: 48 / 255.0)).frame(width: 1)
    }

    private var header: some View {
        HStack(spacing: 8) {
            Picker("translation", selection: Binding(
                get: { pane.translationId ?? "" },
                set: { model.setTranslation(pane, id: $0) }
            )) {
                ForEach(model.translations) { info in
                    Text(info.displayName).tag(info.id)
                }
            }
            .labelsHidden()
            .pickerStyle(.menu)
            .frame(maxWidth: 280, alignment: .leading)
            Spacer(minLength: 8)
            Text(location)
                .foregroundStyle(Theme.location)
        }
        .padding(.horizontal, 8)
        .padding(.vertical, 6)
        .background(isActive ? Theme.currentFill : paneColor)
        .contentShape(Rectangle())
        .onTapGesture { model.activate(pane) }
    }

    private var verses: some View {
        ScrollViewReader { proxy in
            ScrollView {
                VStack(alignment: .leading, spacing: 0) {
                    ForEach(pane.rows) { row in
                        VerseLine(model: model, pane: pane, row: row)
                            .id(row.id)
                    }
                }
                .padding(.leading, CGFloat(model.settings.Indent))
                .padding(.trailing, 8)
                .padding(.vertical, 4)
                .frame(maxWidth: .infinity, alignment: .leading)
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity)
            .background(
                GeometryReader { geo in
                    Color.clear
                        .onAppear { updateVisible(geo.size.height) }
                        .onChange(of: geo.size.height) { _, height in updateVisible(height) }
                }
            )
            .onAppear { scroll(proxy) }
            .onChange(of: pane.scrollRequest) { _, _ in scroll(proxy) }
        }
    }

    private func updateVisible(_ height: CGFloat) {
        let line = max(18.0, model.settings.FontSize * 1.55)
        pane.visibleCount = max(1, Int(height / CGFloat(line)))
    }

    private func scroll(_ proxy: ScrollViewProxy) {
        let anchor = pane.scrollAnchor
        let id = pane.currentIndex
        DispatchQueue.main.async {
            proxy.scrollTo(id, anchor: anchor)
        }
    }
}

private struct VerseLine: View {
    @ObservedObject var model: AppModel
    @ObservedObject var pane: PaneModel
    var row: VerseRow
    @State private var flash = false

    private var isCurrent: Bool { pane.currentIndex == row.id }
    private var isSelected: Bool { pane.selected.contains(row.id) }
    private var isGrouped: Bool { isCurrent && isSelected }
    private var marked: Bool { isCurrent || isSelected }

    private var joinAbove: Bool {
        isSelected && !model.settings.BlankLine && row.id > 0 && pane.selected.contains(row.id - 1)
    }

    private var joinBelow: Bool {
        isSelected && !model.settings.BlankLine && row.id + 1 < pane.rows.count && pane.selected.contains(row.id + 1)
    }

    private var fill: Color {
        if flash { return isGrouped ? Theme.groupBorder : Theme.currentBorder }
        if isGrouped { return Theme.groupFill }
        if isCurrent { return Theme.currentFill }
        if isSelected { return Theme.selectFill }
        return Color.clear
    }

    private var border: Color {
        if isGrouped { return Theme.groupBorder }
        if isCurrent { return Theme.currentBorder }
        if isSelected { return Theme.selectBorder }
        return Color.clear
    }

    var body: some View {
        Text(row.display)
            .font(Theme.font(model.settings.FontName, size: model.settings.FontSize))
            .foregroundStyle(Color.black)
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(.horizontal, 4)
            .padding(.vertical, 2)
            .background(fill)
            .overlay(alignment: .top) { bar(height: marked ? 2 : 0, color: joinAbove ? fill : border) }
            .overlay(alignment: .bottom) { bar(height: marked ? 2 : 0, color: joinBelow ? fill : border) }
            .overlay(alignment: .leading) { side(marked) }
            .overlay(alignment: .trailing) { side(marked) }
            .padding(.bottom, model.settings.BlankLine ? 10 : 0)
            .contentShape(Rectangle())
            .onTapGesture {
                let flags = NSEvent.modifierFlags
                let command = flags.contains(.command) || flags.contains(.control)
                // The first click centered its verse, so another verse may be under the pointer now.
                if !command, !flags.contains(.shift),
                   let event = NSApp.currentEvent,
                   event.type == .leftMouseDown || event.type == .leftMouseUp,
                   event.clickCount > 1 { return }
                model.clickVerse(pane: pane, index: row.id, shift: flags.contains(.shift), command: command)
            }
            .onChange(of: pane.pulse) { _, _ in
                guard isCurrent else { return }
                var transaction = Transaction()
                transaction.disablesAnimations = true
                withTransaction(transaction) { flash = true }
                withAnimation(.easeOut(duration: 0.42)) { flash = false }
            }
    }

    private func bar(height: CGFloat, color: Color) -> some View {
        Rectangle().fill(color).frame(height: height)
    }

    private func side(_ show: Bool) -> some View {
        Rectangle().fill(border).frame(width: show ? 2 : 0)
    }
}
