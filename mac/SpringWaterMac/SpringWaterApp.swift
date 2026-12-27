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
    private var searchFindChoices: [SearchFindEntry] = []
    private var passageFindChoices: [PassageFindEntry] = []

    func applicationDidFinishLaunching(_ notification: Notification) {
        // Every pane uses fixed light backgrounds, so dark mode would draw white text on them.
        NSApp.appearance = NSAppearance(named: .aqua)
        installMenu()
        openWindow()
    }

    func applicationWillTerminate(_ notification: Notification) {
        // Quitting does not close the window first, so its close handler never saves.
        model.persist()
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
            firstResponderItem("실행 취소", Selector(("undo:")), key: "z"),
            .separator(),
            firstResponderItem("잘라내기", #selector(NSText.cut(_:)), key: "x"),
            item("복사", #selector(copySelection), key: "c"),
            firstResponderItem("붙여넣기", #selector(NSText.paste(_:)), key: "v"),
            firstResponderItem("모두 선택", #selector(NSText.selectAll(_:)), key: "a"),
            .separator(),
            item("장절로구절찾기", #selector(focusPassage), key: "g"),
        ]))

        let view = NSMenu(title: "보기")
        view.delegate = self
        view.addItem(item("성경보기", #selector(showReader), key: "1"))
        view.addItem(item("단어로구절찾기", #selector(showSearch), key: "2"))
        view.addItem(item("장절로구절찾기", #selector(focusPassage), key: "3"))
        view.addItem(.separator())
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
        find.addItem(item("장/절 이동...", #selector(openGoTo), key: "f"))
        find.addItem(item("단어로구절찾기", #selector(showSearch)))
        searchVersionMenu.delegate = self
        passageVersionMenu.delegate = self
        historyMenu.delegate = self
        find.addItem(submenuItem("단어로구절찾기 히스토리", searchVersionMenu))
        find.addItem(submenuItem("장절로구절찾기 히스토리", passageVersionMenu))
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
            fillFindHistory(menu)
        } else if menu === passageVersionMenu {
            fillPassageFindHistory(menu)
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

    private func fillFindHistory(_ menu: NSMenu) {
        menu.removeAllItems()
        menu.addItem(item("성경보기 버전들만", #selector(useReaderSearch)))
        let visible = model.settings.SearchFindHistory.filter { !model.describeFindHistory($0).isEmpty }
        searchFindChoices = visible
        if !visible.isEmpty {
            menu.addItem(.separator())
            for (index, entry) in visible.enumerated() {
                let choice = item(model.describeFindHistory(entry), #selector(pickSearchFind(_:)))
                choice.tag = index
                menu.addItem(choice)
            }
        }
    }

    private func fillPassageFindHistory(_ menu: NSMenu) {
        menu.removeAllItems()
        menu.addItem(item("성경보기 버전들만", #selector(useReaderPassage)))
        let visible = model.settings.PassageFindHistory.filter { !model.describePassageFindHistory($0).isEmpty }
        passageFindChoices = visible
        if !visible.isEmpty {
            menu.addItem(.separator())
            for (index, entry) in visible.enumerated() {
                let choice = item(model.describePassageFindHistory(entry), #selector(pickPassageFind(_:)))
                choice.tag = index
                menu.addItem(choice)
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

    private func firstResponderItem(_ title: String, _ action: Selector, key: String) -> NSMenuItem {
        NSMenuItem(title: title, action: action, keyEquivalent: key)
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
    @objc private func openGoTo() { model.openGoTo() }
    @objc private func showReader() { model.showReader() }
    @objc private func showSearch() { model.showSearch() }
    @objc private func previousChapter() { model.moveChapter(-1) }
    @objc private func nextChapter() { model.moveChapter(1) }
    @objc private func previousBook() { model.moveBook(-1) }
    @objc private func nextBook() { model.moveBook(1) }
    @objc private func useReaderSearch() { model.useReaderVersionsForSearch() }
    @objc private func useReaderPassage() { model.useReaderVersionsForPassage() }

    @objc private func pickSearchFind(_ sender: NSMenuItem) {
        guard searchFindChoices.indices.contains(sender.tag) else { return }
        model.applyFindHistory(searchFindChoices[sender.tag])
    }

    @objc private func pickPassageFind(_ sender: NSMenuItem) {
        guard passageFindChoices.indices.contains(sender.tag) else { return }
        model.applyPassageFindHistory(passageFindChoices[sender.tag])
    }

    @objc private func pickHistory(_ sender: NSMenuItem) {
        model.userPickedHistory(sender.tag)
    }
}
