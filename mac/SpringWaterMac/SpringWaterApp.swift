import AppKit
import SwiftUI

@main
final class SpringWaterMain: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private static var shared: SpringWaterMain?

    static func main() {
        let app = NSApplication.shared
        let delegate = SpringWaterMain()
        shared = delegate
        app.delegate = delegate
        app.setActivationPolicy(.regular)
        app.run()
    }

    let model = AppModel()
    private var mainWindow: NSWindow?
    private var historyMenu = NSMenu()
    private var searchVersionMenu = NSMenu()
    private var passageVersionMenu = NSMenu()
    private var searchChoices: [[String]] = []
    private var passageChoices: [[String]] = []

    func applicationDidFinishLaunching(_ notification: Notification) {
        installMenu()
        openWindow()
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        if !flag { openWindow() }
        return true
    }

    private func openWindow() {
        if let mainWindow {
            show(mainWindow)
            return
        }
        let width = max(800, CGFloat(model.settings.WindowWidth ?? 1180))
        let height = max(480, CGFloat(model.settings.WindowHeight ?? 720))
        let host = NSHostingController(
            rootView: MainView()
                .environmentObject(model)
                .frame(minWidth: 800, minHeight: 480)
        )
        host.view.frame = NSRect(x: 0, y: 0, width: width, height: height)
        let window = NSWindow(
            contentRect: NSRect(x: 0, y: 0, width: width, height: height),
            styleMask: [.titled, .closable, .miniaturizable, .resizable],
            backing: .buffered,
            defer: false
        )
        window.contentViewController = host
        window.setContentSize(NSSize(width: width, height: height))
        window.minSize = NSSize(width: 800, height: 480)
        window.title = model.windowTitle
        window.isReleasedWhenClosed = false
        window.backgroundColor = .windowBackgroundColor
        window.center()
        mainWindow = window
        model.attach(window: window)
        show(window)
    }

    private func show(_ window: NSWindow) {
        window.deminiaturize(nil)
        window.orderFrontRegardless()
        window.makeKeyAndOrderFront(nil)
        NSApp.activate()
    }

    private func installMenu() {
        let main = NSMenu()
        main.addItem(submenu("샘물", items: [
            item("데이터 폴더 열기", #selector(openDataFolder)),
            .separator(),
            item("종료", #selector(NSApplication.terminate(_:)), key: "q", target: NSApp),
        ]))
        main.addItem(submenu("편집", items: [
            item("복사", #selector(copySelection), key: "c"),
            item("장절로성구찾기", #selector(focusPassage), key: "g"),
        ]))

        let view = NSMenu(title: "보기")
        view.delegate = self
        for count in 1...4 {
            let entry = item("창 \(count)개", #selector(choosePaneCount(_:)))
            entry.tag = count
            view.addItem(entry)
        }
        view.addItem(.separator())
        view.addItem(item("창 연동", #selector(toggleLink(_:))))
        view.addItem(item("세로 배치", #selector(toggleVertical(_:))))
        view.addItem(item("번역판명 표시", #selector(toggleVersion(_:))))
        view.addItem(item("책명 표시", #selector(toggleBook(_:))))
        view.addItem(item("절 사이 빈 줄", #selector(toggleBlank(_:))))
        view.addItem(.separator())
        let fonts = NSMenu(title: "글꼴")
        for name in ["Malgun Gothic", "Gulim", "Batang"] {
            fonts.addItem(item(name, #selector(chooseFont(_:))))
        }
        fonts.delegate = self
        view.addItem(submenuItem("글꼴", fonts))
        view.addItem(item("글꼴 크게", #selector(fontBigger)))
        view.addItem(item("글꼴 작게", #selector(fontSmaller)))
        main.addItem(submenuItem("보기", view))

        let find = NSMenu(title: "찾기")
        find.addItem(item("단어로성구찾기", #selector(showSearch), key: "f"))
        searchVersionMenu.delegate = self
        passageVersionMenu.delegate = self
        historyMenu.delegate = self
        find.addItem(submenuItem("단어로성구찾기 버전", searchVersionMenu))
        find.addItem(submenuItem("장절로성구찾기 버전", passageVersionMenu))
        find.addItem(item("이전 장", #selector(previousChapter)))
        find.addItem(item("다음 장", #selector(nextChapter)))
        find.addItem(item("이전 책", #selector(previousBook)))
        find.addItem(item("다음 책", #selector(nextBook)))
        find.addItem(.separator())
        find.addItem(submenuItem("히스토리", historyMenu))
        main.addItem(submenuItem("찾기", find))

        NSApp.mainMenu = main
    }

    func menuNeedsUpdate(_ menu: NSMenu) {
        if menu.title == "보기" {
            for entry in menu.items where entry.action == #selector(choosePaneCount(_:)) {
                entry.state = model.settings.PaneCount == entry.tag ? .on : .off
            }
            setState(menu, #selector(toggleLink(_:)), model.settings.LinkPanes)
            setState(menu, #selector(toggleVertical(_:)), model.settings.VerticalLayout)
            setState(menu, #selector(toggleVersion(_:)), model.settings.ShowVersionName)
            setState(menu, #selector(toggleBook(_:)), model.settings.ShowBookName)
            setState(menu, #selector(toggleBlank(_:)), model.settings.BlankLine)
        } else if menu.title == "글꼴" {
            for entry in menu.items {
                entry.state = model.settings.FontName == entry.title ? .on : .off
            }
        } else if menu === searchVersionMenu {
            fillVersions(menu, sets: model.settings.SearchVersionSets, reader: #selector(useReaderSearch), pick: #selector(pickSearchSet(_:)), store: { self.searchChoices = $0 })
        } else if menu === passageVersionMenu {
            fillVersions(menu, sets: model.settings.PassageVersionSets, reader: #selector(useReaderPassage), pick: #selector(pickPassageSet(_:)), store: { self.passageChoices = $0 })
        } else if menu === historyMenu {
            menu.removeAllItems()
            if model.settings.History.isEmpty {
                let empty = NSMenuItem(title: "(empty)", action: nil, keyEquivalent: "")
                empty.isEnabled = false
                menu.addItem(empty)
            } else {
                for (index, label) in model.historyLabels.enumerated() {
                    let entry = item(label, #selector(pickHistory(_:)))
                    entry.tag = index
                    menu.addItem(entry)
                }
            }
        }
    }

    private func fillVersions(
        _ menu: NSMenu,
        sets: [[String]],
        reader: Selector,
        pick: Selector,
        store: ([[String]]) -> Void
    ) {
        menu.removeAllItems()
        menu.addItem(item("성경보기 버전들만", reader))
        let visible = sets.filter { !model.describeVersions($0).isEmpty }
        store(visible)
        if !visible.isEmpty {
            menu.addItem(.separator())
            for (index, set) in visible.enumerated() {
                let entry = item(model.describeVersions(set), pick)
                entry.tag = index
                menu.addItem(entry)
            }
        }
    }

    private func setState(_ menu: NSMenu, _ action: Selector, _ on: Bool) {
        menu.items.first { $0.action == action }?.state = on ? .on : .off
    }

    private func submenu(_ title: String, items: [NSMenuItem]) -> NSMenuItem {
        let menu = NSMenu(title: title)
        for entry in items { menu.addItem(entry) }
        return submenuItem(title, menu)
    }

    private func submenuItem(_ title: String, _ menu: NSMenu) -> NSMenuItem {
        let entry = NSMenuItem(title: title, action: nil, keyEquivalent: "")
        entry.submenu = menu
        return entry
    }

    private func item(_ title: String, _ action: Selector, key: String = "", target: AnyObject? = nil) -> NSMenuItem {
        let entry = NSMenuItem(title: title, action: action, keyEquivalent: key)
        entry.target = target ?? self
        return entry
    }

    @objc private func openDataFolder() { model.openDataFolder() }
    @objc private func copySelection() { model.copySelection() }
    @objc private func focusPassage() { model.focusPassage() }
    @objc private func choosePaneCount(_ sender: NSMenuItem) { model.setPaneCount(sender.tag) }
    @objc private func toggleLink(_ sender: NSMenuItem) { model.setLink(sender.state != .on) }
    @objc private func toggleVertical(_ sender: NSMenuItem) { model.setVertical(sender.state != .on) }
    @objc private func toggleVersion(_ sender: NSMenuItem) { model.setShowVersion(sender.state != .on) }
    @objc private func toggleBook(_ sender: NSMenuItem) { model.setShowBook(sender.state != .on) }
    @objc private func toggleBlank(_ sender: NSMenuItem) { model.setBlankLine(sender.state != .on) }
    @objc private func chooseFont(_ sender: NSMenuItem) { model.setFont(sender.title) }
    @objc private func fontBigger() { model.changeFontSize(1) }
    @objc private func fontSmaller() { model.changeFontSize(-1) }
    @objc private func showSearch() { model.showSearch() }
    @objc private func previousChapter() { model.moveChapter(-1) }
    @objc private func nextChapter() { model.moveChapter(1) }
    @objc private func previousBook() { model.moveBook(-1) }
    @objc private func nextBook() { model.moveBook(1) }
    @objc private func useReaderSearch() { model.useReaderVersionsForSearch() }
    @objc private func useReaderPassage() { model.useReaderVersionsForPassage() }

    @objc private func pickSearchSet(_ sender: NSMenuItem) {
        guard searchChoices.indices.contains(sender.tag) else { return }
        model.applySearchVersionChoice(searchChoices[sender.tag])
    }

    @objc private func pickPassageSet(_ sender: NSMenuItem) {
        guard passageChoices.indices.contains(sender.tag) else { return }
        model.applyPassageVersionChoice(passageChoices[sender.tag])
    }

    @objc private func pickHistory(_ sender: NSMenuItem) {
        guard model.settings.History.indices.contains(sender.tag) else { return }
        model.openHistory(model.settings.History[sender.tag])
    }
}
