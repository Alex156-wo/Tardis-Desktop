import AppKit
import WebKit
import CoreGraphics
import ServiceManagement
import ApplicationServices

final class WallpaperWindow: NSWindow {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}
final class App: NSObject, NSApplicationDelegate, WKNavigationDelegate, WKScriptMessageHandler, NSWindowDelegate {
    var window: WallpaperWindow?
    var web: WKWebView?
    var item: NSStatusItem?
    var timer: Timer?
    var ready = false
    var paused = false
    var pending = false
    var root: URL?
    let prefs = UserDefaults.standard
    let guideSeenKey = "FlightGuide08Seen"
    var guideAutoAttempted = false
    var archiveOpening = false
    var archiveLoaded = false
    var guideOnArchiveLoad = false
    var archiveGuideShown = false
    var quality = "balanced"
    var autoPause = true
    var desktopGestures = true
    var gestureItem: NSMenuItem?
    var gestureDown = false
    var gestureEligible = false
    var lastDesktopInput = ""
    var rendering = true
    var ticks = 0
    var sleeping = false
    var performanceItems: [NSMenuItem] = []
    var autoItem: NSMenuItem?
    var startupItem: NSMenuItem?
    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
        let q = prefs.string(forKey: "quality") ?? "balanced"
        quality = ["eco", "balanced", "high"].contains(q) ? q : "balanced"
        autoPause = prefs.object(forKey: "autoPause") as? Bool ?? true
        desktopGestures = prefs.object(forKey: "desktopGestures") as? Bool ?? true
        item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item?.button?.title = "✦ TARDIS"
        let menu = NSMenu()
        func add(_ title: String, _ action: Selector) {
            let i = NSMenuItem(title: title, action: action, keyEquivalent: "")
            i.target = self; menu.addItem(i)
        }
        add("Archive / Incoming signals", #selector(showArchive))
        add("Flight guide", #selector(showGuide))
        add("Time jump", #selector(jump))
        add("Pause / resume", #selector(pause))
        add("Toggle HUD", #selector(hud))
        let perf = NSMenuItem(title: "Performance", action: nil, keyEquivalent: "")
        let sub = NSMenu()
        for (key, title) in [("eco", "Eco · up to 14 FPS"), ("balanced", "Balanced · up to 24 FPS"), ("high", "High · up to 40 FPS")] {
            let opt = NSMenuItem(title: title, action: #selector(setQuality(_:)), keyEquivalent: "")
            opt.target = self; opt.representedObject = key; opt.state = key == quality ? .on : .off
            performanceItems.append(opt); sub.addItem(opt)
        }
        perf.submenu = sub; menu.addItem(perf)
        let a = NSMenuItem(title: "Pause in fullscreen", action: #selector(toggleAuto), keyEquivalent: "")
        a.target = self; a.state = autoPause ? .on : .off; menu.addItem(a); autoItem = a
        let g = NSMenuItem(title: AXIsProcessTrusted() ? "Desktop gestures" : "Desktop gestures (Option-click)", action: #selector(toggleGestures), keyEquivalent: "")
        g.target = self; g.state = desktopGestures ? .on : .off; menu.addItem(g); gestureItem = g
        if #available(macOS 13.0, *) {
            let login = NSMenuItem(title: "Launch at login", action: #selector(toggleStartup), keyEquivalent: "")
            login.target = self; menu.addItem(login); startupItem = login; refreshStartup()
        }
        menu.addItem(.separator())
        add("Quit", #selector(quit))
        let nc = NSWorkspace.shared.notificationCenter
        nc.addObserver(self, selector: #selector(sleepScreen), name: NSWorkspace.screensDidSleepNotification, object: nil)
        nc.addObserver(self, selector: #selector(wakeScreen), name: NSWorkspace.screensDidWakeNotification, object: nil)
        item?.menu = menu
        guard let base = Bundle.main.resourceURL?.appendingPathComponent("scene"),
              FileManager.default.fileExists(atPath: base.appendingPathComponent("index.html").path) else {
            let alert = NSAlert(); alert.messageText = "TARDIS scene missing"; alert.runModal(); NSApp.terminate(nil); return
        }
        root = base
        build()
        timer = Timer.scheduledTimer(withTimeInterval: 0.025, repeats: true) { [weak self] _ in self?.tick() }
    }
    func build() {
        guard let screen = NSScreen.screens.first, let base = root else { return }
        ready = false; rendering = true; pending = false; ticks = 0; lastDesktopInput = ""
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
        config.userContentController.addUserScript(WKUserScript(source: "window.__TARDIS_NATIVE_HOST=true;", injectionTime: .atDocumentStart, forMainFrameOnly: true))
        let view = WKWebView(frame: NSRect(origin: .zero, size: screen.frame.size), configuration: config)
        view.autoresizingMask = [.width, .height]
        view.navigationDelegate = self
        w.contentView = view; window = w; web = view
        view.loadFileURL(base.appendingPathComponent("index.html"), allowingReadAccessTo: base)
        w.orderFrontRegardless()
    }
    func applicationDidChangeScreenParameters(_ notification: Notification) { build() }
    func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) {
        if webView === archiveView {
            webView.evaluateJavaScript("wallpaper.loadArchiveSnapshot(" + archiveJSON + ")") { [weak self, weak webView] _, error in
                guard let self = self, let webView = webView, webView === self.archiveView, error == nil else { return }
                self.archiveLoaded = true
                if self.guideOnArchiveLoad {
                    self.guideOnArchiveLoad = false
                    self.openArchiveGuide(webView)
                }
            }
            return
        }
        guard webView === web else { return }
        ready = true
        run("wallpaper.native();wallpaper.desktopGestures(" + (desktopGestures ? "true" : "false") + ");wallpaper.setPaused(" + (paused ? "true" : "false") + ");wallpaper.quality(\'" + quality + "\')")
        if !guideAutoAttempted {
            guideAutoAttempted = true
            if !prefs.bool(forKey: guideSeenKey) { presentArchive(guide: true) }
        }
    }
    func webView(_ webView: WKWebView, decidePolicyFor action: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
        let allowed = action.request.url?.isFileURL == true && action.request.url?.standardizedFileURL.path == root?.appendingPathComponent("index.html").standardizedFileURL.path
        decisionHandler(allowed ? .allow : .cancel)
    }
    func run(_ js: String) { guard ready else { return }; web?.evaluateJavaScript(js, completionHandler: nil) }
    func tick() {
        guard ready, !pending, let w = window, let view = web else { return }
        if ticks % 20 == 0 {
            let next = !sleeping && (!autoPause || !fullscreen())
            if next != rendering { rendering = next; run("wallpaper.setActive(" + (next ? "true" : "false") + ")") }
        }
        ticks += 1
        guard rendering, !paused else { return }
        let p = NSEvent.mouseLocation
        let f = w.frame
        let inside = f.contains(p) && NSWorkspace.shared.frontmostApplication?.bundleIdentifier == "com.apple.finder"
        let x = (p.x - f.minX) / max(1, f.width)
        let y = (f.maxY - p.y) / max(1, f.height)
        let down = (NSEvent.pressedMouseButtons & 1) != 0
        let enabled = inside && desktopGestures
        if !enabled { gestureEligible = false }
        if enabled && down != gestureDown {
            let empty = unobstructedDesktop(p) && emptyDesktopTarget(p)
            if down { gestureEligible = empty }
            else if !empty { gestureEligible = false }
        }
        let eligible = enabled && (!(down || gestureDown) || gestureEligible)
        gestureDown = down
        if !down { gestureEligible = false }
        let js = "wallpaper.pointer(\(x),\(y),\(inside ? "true" : "false"));wallpaper.gestureInput(\(down ? "true" : "false"),\(x),\(y),\(eligible ? "true" : "false"))"
        guard js != lastDesktopInput else { return }
        lastDesktopInput = js
        pending = true
        view.evaluateJavaScript(js) { [weak self] _, error in
            self?.pending = false
            if error != nil { self?.lastDesktopInput = "" }
        }
    }
    func emptyDesktopTarget(_ point: NSPoint) -> Bool {
        // Without an already-granted permission, ask for no new access and
        // require a deliberate Option gesture instead of guessing plain clicks.
        guard AXIsProcessTrusted() else { return NSEvent.modifierFlags.contains(.option) }
        guard let screen = NSScreen.screens.first else { return false }
        let system = AXUIElementCreateSystemWide()
        var element: AXUIElement?
        let status = AXUIElementCopyElementAtPosition(system, Float(point.x), Float(screen.frame.maxY - point.y), &element)
        guard status == .success, let target = element else { return false }
        var rawRole: CFTypeRef?
        guard AXUIElementCopyAttributeValue(target, kAXRoleAttribute as CFString, &rawRole) == .success,
              let role = rawRole as? String else { return false }
        // Finder commonly exposes empty space as a layout area or the scroll
        // area. Icon, cell, text and unknown targets deliberately fail closed.
        return ["AXLayoutArea", "AXScrollArea", "AXList"].contains(role)
    }
    func unobstructedDesktop(_ point: NSPoint) -> Bool {
        guard let screen = NSScreen.screens.first, screen.visibleFrame.contains(point),
              let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] else { return false }
        let cgPoint = CGPoint(x: point.x, y: screen.frame.maxY - point.y)
        // Exclude ordinary visible windows at the cursor, including Finder windows.
        return !list.contains { w in
            guard (w[kCGWindowLayer as String] as? Int) == 0,
                  (w[kCGWindowAlpha as String] as? Double ?? 1) > 0.05,
                  let b = w[kCGWindowBounds as String] as? [String: Any],
                  let r = CGRect(dictionaryRepresentation: b as CFDictionary) else { return false }
            return r.contains(cgPoint)
        }
    }
    @objc func toggleGestures() {
        desktopGestures.toggle(); prefs.set(desktopGestures, forKey: "desktopGestures")
        gestureItem?.state = desktopGestures ? .on : .off; gestureEligible = false
        run("wallpaper.desktopGestures(" + (desktopGestures ? "true" : "false") + ")")
    }
    func fullscreen() -> Bool {
        guard let front = NSWorkspace.shared.frontmostApplication, front.bundleIdentifier != "com.apple.finder",
              let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] else { return false }
        let display = CGDisplayBounds(CGMainDisplayID())
        return list.contains { w in
            guard (w[kCGWindowOwnerPID as String] as? Int) == Int(front.processIdentifier),
                  (w[kCGWindowLayer as String] as? Int) == 0,
                  let b = w[kCGWindowBounds as String] as? [String: Any],
                  let r = CGRect(dictionaryRepresentation: b as CFDictionary) else { return false }
            return r.minX <= display.minX+3 && r.minY <= display.minY+3 && r.maxX >= display.maxX-3 && r.maxY >= display.maxY-3
        }
    }
    @objc func setQuality(_ sender: NSMenuItem) {
        guard let q = sender.representedObject as? String else { return }
        quality = q; prefs.set(q, forKey: "quality")
        for i in performanceItems { i.state = (i.representedObject as? String) == q ? .on : .off }
        run("wallpaper.quality('" + q + "')")
    }
    @objc func toggleAuto() { autoPause.toggle(); prefs.set(autoPause, forKey: "autoPause"); autoItem?.state = autoPause ? .on : .off; ticks = 0 }
    @objc func sleepScreen() { sleeping = true; ticks = 0 }
    @objc func wakeScreen() { sleeping = false; ticks = 0 }
    func refreshStartup() {
        if #available(macOS 13.0, *) { startupItem?.state = SMAppService.mainApp.status == .enabled ? .on : .off }
    }
    @objc func toggleStartup() {
        if #available(macOS 13.0, *) {
            do {
                if SMAppService.mainApp.status == .enabled { try SMAppService.mainApp.unregister() }
                else { try SMAppService.mainApp.register() }
                if SMAppService.mainApp.status == .requiresApproval { SMAppService.openSystemSettingsLoginItems() }
            } catch {
                let a = NSAlert(); a.messageText = "Login item could not be changed"; a.informativeText = error.localizedDescription; a.runModal()
            }
            refreshStartup()
        }
    }
    var archiveWindow: NSWindow?
    var archiveView: WKWebView?
    @objc func showArchive() { presentArchive(guide: false) }
    @objc func showGuide() { presentArchive(guide: true) }
    func openArchiveGuide(_ view: WKWebView) {
        view.evaluateJavaScript("typeof wallpaper.guide === 'function' && (wallpaper.guide(),true)") { [weak self, weak view] result, _ in
            guard let self = self, let view = view, view === self.archiveView else { return }
            self.archiveGuideShown = (result as? Bool) == true
        }
    }
    func presentArchive(guide: Bool) {
        if let existing = archiveWindow, existing.isVisible {
            existing.makeKeyAndOrderFront(nil); NSApp.activate(ignoringOtherApps: true)
            if guide { if archiveLoaded, let view = archiveView { openArchiveGuide(view) } else { guideOnArchiveLoad = true } }
            return
        }
        guard ready, let base = root, let source = web else { return }
        if archiveOpening { guideOnArchiveLoad = guideOnArchiveLoad || guide; return }
        archiveOpening = true
        guideOnArchiveLoad = guide
        archiveLoaded = false; archiveGuideShown = false
        source.evaluateJavaScript("wallpaper.archiveSnapshot()") { [weak self] result, _ in
            guard let self = self else { return }
            defer { self.archiveOpening = false }
            guard let snapshot = result, JSONSerialization.isValidJSONObject(snapshot),
                  let data = try? JSONSerialization.data(withJSONObject: snapshot),
                  let json = String(data: data, encoding: .utf8) else { return }
            let config = WKWebViewConfiguration()
            config.userContentController.addUserScript(WKUserScript(source: "window.__TARDIS_NATIVE_HOST=true;window.__TARDIS_ARCHIVE_ONLY=true;", injectionTime: .atDocumentStart, forMainFrameOnly: true))
            config.userContentController.add(self, name: "archiveClose")
            config.userContentController.add(self, name: "archiveGuide")
            config.userContentController.add(self, name: "archiveWish")
            config.userContentController.add(self, name: "archiveCompanion")
            let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 540, height: 660), styleMask: [.titled, .closable, .resizable], backing: .buffered, defer: false)
            w.title = "TARDIS · Archive"; w.isReleasedWhenClosed = false; w.minSize = NSSize(width: 360, height: 440)
            let view = WKWebView(frame: NSRect(x: 0, y: 0, width: 540, height: 660), configuration: config)
            view.autoresizingMask = [.width, .height]; view.navigationDelegate = self
            self.archiveWindow = w; self.archiveView = view; self.archiveJSON = json
            w.delegate = self; w.contentView = view; w.center(); w.makeKeyAndOrderFront(nil); NSApp.activate(ignoringOtherApps: true)
            view.loadFileURL(base.appendingPathComponent("index.html"), allowingReadAccessTo: base)
        }
    }
    var archiveJSON = "{}"
    func userContentController(_ userContentController: WKUserContentController, didReceive message: WKScriptMessage) {
        if message.name == "archiveGuide", message.webView === archiveView, (message.body as? String) == "guide-seen" {
            prefs.set(true, forKey: guideSeenKey)
            return
        }
        if message.name == "archiveClose" { archiveWindow?.close(); return }
        if message.name == "archiveCompanion", message.webView === archiveView, let text = message.body as? String,
           let data = try? JSONSerialization.data(withJSONObject: [text]), let json = String(data: data, encoding: .utf8) {
            web?.evaluateJavaScript("wallpaper.acceptCompanion(" + json + "[0])") { [weak self] result, _ in
                guard let self = self, let result = result, JSONSerialization.isValidJSONObject(result),
                      let bytes = try? JSONSerialization.data(withJSONObject: result),
                      let payload = String(data: bytes, encoding: .utf8) else {
                    self?.archiveView?.evaluateJavaScript("wallpaper.resolveCompanion({ok:false})", completionHandler: nil); return
                }
                self.archiveView?.evaluateJavaScript("wallpaper.resolveCompanion(" + payload + ")", completionHandler: nil)
            }
            return
        }
        if message.name == "archiveWish", message.webView === archiveView, let text = message.body as? String,
           let data = try? JSONSerialization.data(withJSONObject: [text]), let json = String(data: data, encoding: .utf8) {
            web?.evaluateJavaScript("wallpaper.acceptWish(" + json + "[0])") { [weak self] result, _ in
                guard let self = self, let result = result, JSONSerialization.isValidJSONObject(result),
                      let bytes = try? JSONSerialization.data(withJSONObject: result),
                      let payload = String(data: bytes, encoding: .utf8) else {
                    self?.archiveView?.evaluateJavaScript("wallpaper.resolveWish({ok:false})", completionHandler: nil); return
                }
                self.archiveView?.evaluateJavaScript("wallpaper.resolveWish(" + payload + ")", completionHandler: nil)
            }
        }
    }
    func windowWillClose(_ notification: Notification) {
        guard let w = notification.object as? NSWindow, w === archiveWindow else { return }
        if archiveGuideShown { prefs.set(true, forKey: guideSeenKey) }
        archiveLoaded = false; guideOnArchiveLoad = false; archiveGuideShown = false
        archiveView?.configuration.userContentController.removeScriptMessageHandler(forName: "archiveGuide")
        archiveView?.configuration.userContentController.removeScriptMessageHandler(forName: "archiveClose")
        archiveView?.configuration.userContentController.removeScriptMessageHandler(forName: "archiveWish")
        archiveView?.configuration.userContentController.removeScriptMessageHandler(forName: "archiveCompanion")
        archiveView = nil; archiveWindow = nil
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
