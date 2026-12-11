import AppKit
import WebKit
import CoreGraphics

final class WallpaperWindow: NSWindow {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}
final class App: NSObject, NSApplicationDelegate, WKNavigationDelegate {
    var window: WallpaperWindow?
    var web: WKWebView?
    var item: NSStatusItem?
    var timer: Timer?
    var ready = false
    var paused = false
    var pending = false
    var root: URL?
    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
        item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item?.button?.title = "✦ TARDIS"
        let menu = NSMenu()
        func add(_ title: String, _ action: Selector) {
            let i = NSMenuItem(title: title, action: action, keyEquivalent: "")
            i.target = self; menu.addItem(i)
        }
        add("Time jump / 跃迁", #selector(jump))
        add("Pause / resume", #selector(pause))
        add("Toggle HUD", #selector(hud))
        menu.addItem(.separator())
        add("Quit / 退出", #selector(quit))
        item?.menu = menu
        guard let base = Bundle.main.resourceURL?.appendingPathComponent("scene"),
              FileManager.default.fileExists(atPath: base.appendingPathComponent("index.html").path) else {
            let alert = NSAlert(); alert.messageText = "TARDIS scene missing"; alert.runModal(); NSApp.terminate(nil); return
        }
        root = base
        build()
        timer = Timer.scheduledTimer(withTimeInterval: 0.05, repeats: true) { [weak self] _ in self?.tick() }
    }
    func build() {
        guard let screen = NSScreen.screens.first, let base = root else { return }
        ready = false
        window?.orderOut(nil); window?.close()
        let w = WallpaperWindow(contentRect: screen.frame, styleMask: [.borderless], backing: .buffered, defer: false)
        w.isReleasedWhenClosed = false
        w.setFrame(screen.frame, display: true)
        w.level = NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopWindow)) + 1)
        w.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenNone]
        w.ignoresMouseEvents = true
        w.hasShadow = false
        w.backgroundColor = NSColor(calibratedRed: 0.012, green: 0.027, blue: 0.067, alpha: 1)
        let config = WKWebViewConfiguration()
        config.websiteDataStore = .default()
        let view = WKWebView(frame: NSRect(origin: .zero, size: screen.frame.size), configuration: config)
        view.autoresizingMask = [.width, .height]
        view.navigationDelegate = self
        w.contentView = view; window = w; web = view
        view.loadFileURL(base.appendingPathComponent("index.html"), allowingReadAccessTo: base)
        w.orderFrontRegardless()
    }
    func applicationDidChangeScreenParameters(_ notification: Notification) { build() }
    func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) {
        guard webView === web else { return }
        ready = true
        run("wallpaper.native();wallpaper.setPaused(" + (paused ? "true" : "false") + ")")
    }
    func webView(_ webView: WKWebView, decidePolicyFor action: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
        let allowed = action.request.url?.isFileURL == true && action.request.url?.standardizedFileURL.path == root?.appendingPathComponent("index.html").standardizedFileURL.path
        decisionHandler(allowed ? .allow : .cancel)
    }
    func run(_ js: String) { guard ready else { return }; web?.evaluateJavaScript(js, completionHandler: nil) }
    func tick() {
        guard ready, !pending, let w = window, let view = web else { return }
        let p = NSEvent.mouseLocation
        let f = w.frame
        let inside = f.contains(p) && NSWorkspace.shared.frontmostApplication?.bundleIdentifier == "com.apple.finder"
        let x = (p.x - f.minX) / max(1, f.width)
        let y = (f.maxY - p.y) / max(1, f.height)
        pending = true
        view.evaluateJavaScript("wallpaper.pointer(\(x),\(y),\(inside ? "true" : "false"))") { [weak self] _, _ in self?.pending = false }
    }
    @objc func jump() { run("wallpaper.jump()") }
    @objc func pause() { paused.toggle(); run("wallpaper.setPaused(" + (paused ? "true" : "false") + ")") }
    @objc func hud() { run("wallpaper.hud()") }
    @objc func quit() { NSApp.terminate(nil) }
    func applicationWillTerminate(_ notification: Notification) { timer?.invalidate(); window?.orderOut(nil) }
}
let app = NSApplication.shared
let delegate = App()
app.delegate = delegate
app.run()
