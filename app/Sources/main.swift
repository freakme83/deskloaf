import AppKit

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private let library: SpriteLibrary
    private let session: PetSession
    private let preferences: PetPreferences
    private var overlay: PetOverlay?
    private var layout: OverlayLayout?
    private var timer: Timer?
    private var scheduledDelay: TimeInterval = 0
    private var previousTick: TimeInterval = 0
    private var lastLayoutCheck: TimeInterval = 0
    private var systemSleeping = false
    private var sleepObservers: [NSObjectProtocol] = []
    private var statusItem: NSStatusItem?
    private var animationItems: [(NSMenuItem, Activity)] = []
    private var sizeItems: [NSMenuItem] = []
    private var activityItems: [(NSMenuItem, ActivityLevel)] = []
    private var groundItems: [NSMenuItem] = []
    private var groundMenu: NSMenuItem?
    private var autonomousItem: NSMenuItem?
    private var pauseItem: NSMenuItem?
    private var visibilityItem: NSMenuItem?
    private var demoItem: NSMenuItem?

    init(library: SpriteLibrary, session: PetSession, preferences: PetPreferences) {
        self.library = library
        self.session = session
        self.preferences = preferences
        session.hidden = preferences.hidden
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        installMenu()
        updateLayout()
        schedule()
        let center = NSWorkspace.shared.notificationCenter
        sleepObservers = [
            center.addObserver(forName: NSWorkspace.willSleepNotification, object: nil,
                               queue: .main) { [weak self] _ in
                self?.systemSleeping = true
                self?.schedule()
            },
            center.addObserver(forName: NSWorkspace.didWakeNotification, object: nil,
                               queue: .main) { [weak self] _ in
                self?.systemSleeping = false
                self?.applicationDidChangeScreenParameters(
                    Notification(name: NSApplication.didChangeScreenParametersNotification))
            }
        ]
    }

    func applicationWillTerminate(_ notification: Notification) {
        timer?.invalidate()
        sleepObservers.forEach(NSWorkspace.shared.notificationCenter.removeObserver)
    }

    func applicationDidChangeScreenParameters(_ notification: Notification) {
        updateLayout()
        schedule()
    }

    private func updateLayout() {
        lastLayoutCheck = ProcessInfo.processInfo.systemUptime
        guard let screen = NSScreen.screens.first else {
            layout = nil
            overlay?.orderOut(nil)
            return
        }
        let layout = OverlayLayout(library: library, height: CGFloat(preferences.height),
                                   visibleFrame: screen.visibleFrame, backingScale: screen.backingScaleFactor,
                                   groundOffset: CGFloat(preferences.groundOffset))
        guard self.layout != layout else { return }
        self.layout = layout
        session.player.setStage(range: layout.horizontalRange, scale: layout.scale,
                                initialX: overlay == nil ? screen.visibleFrame.midX : nil)
        if overlay == nil { overlay = PetOverlay() }
        present()
    }

    private func present() {
        guard let layout, let overlay, !session.hidden else {
            overlay?.orderOut(nil)
            return
        }
        overlay.present(session.player, layout: layout)
        if !overlay.isVisible { overlay.orderFrontRegardless() }
    }

    private func advancePlayback() {
        guard timer != nil, !systemSleeping, layout != nil else { return }
        let now = ProcessInfo.processInfo.systemUptime
        session.advance(by: PlaybackClock.elapsed(since: previousTick, now: now,
                                                   scheduledDelay: scheduledDelay))
        previousTick = now
    }

    private func schedule() {
        timer?.invalidate()
        timer = nil
        guard layout != nil, !systemSleeping, let next = session.nextUpdate else { return }
        let delay = max(next, 0.001)
        previousTick = ProcessInfo.processInfo.systemUptime
        scheduledDelay = delay
        let update = Timer(timeInterval: delay, repeats: false) { [weak self] _ in
            guard let self else { return }
            // Dock geometry can change independently of display configuration.
            // Check it on an existing playback wakeup.
            if ProcessInfo.processInfo.systemUptime - lastLayoutCheck >= 1 {
                updateLayout()
            }
            advancePlayback()
            present()
            schedule()
        }
        update.tolerance = min(delay * 0.1, 0.025)
        timer = update
        RunLoop.main.add(update, forMode: .common)
    }

    private func change(_ action: () -> Void) {
        advancePlayback()
        action()
        updateLayout()
        present()
        schedule()
    }

    private func installMenu() {
        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item.button?.title = "DeskLoaf"
        let menu = NSMenu()
        menu.delegate = self

        let automatic = makeItem("Autonomous Mode", #selector(toggleAutonomous))
        autonomousItem = automatic
        menu.addItem(automatic)
        let pause = makeItem("Pause", #selector(togglePause))
        pauseItem = pause
        menu.addItem(pause)
        let visibility = makeItem("Hide Pet", #selector(toggleVisibility))
        visibilityItem = visibility
        menu.addItem(visibility)
        menu.addItem(.separator())

        let animations = addSubmenu("Animation", to: menu)
        let choices: [(String, Activity)] = [
            ("Seated Idle", .seated), ("Loaf", .loaf), ("Walk Left", .walk(.left)), ("Walk Right", .walk(.right)),
            ("Sleep", .sleep), ("Stretch", .stretch), ("Yawn", .yawn)
        ]
        for (title, activity) in choices where session.player.supports(activity) {
            let animation = makeItem(title, #selector(selectAnimation(_:)), tag: animationItems.count)
            animationItems.append((animation, activity))
            animations.addItem(animation)
        }

        let demo = makeItem("Demo Mode", #selector(toggleDemo))
        demoItem = demo
        menu.addItem(demo)

        let levels = addSubmenu("Activity Level", to: menu)
        for level in ActivityLevel.allCases {
            let item = makeItem(level.rawValue.capitalized, #selector(selectLevel(_:)),
                                tag: activityItems.count)
            activityItems.append((item, level))
            levels.addItem(item)
        }

        let sizes = addSubmenu("Character Height", to: menu)
        for points in PetPreferences.sizes {
            let size = makeItem("\(points) pt", #selector(selectSize(_:)), tag: points)
            sizeItems.append(size)
            sizes.addItem(size)
        }

        let ground = addSubmenu("Ground Offset", to: menu)
        groundMenu = menu.items.last
        for (title, adjustment) in [("Raise by 1 pt", 1), ("Lower by 1 pt", -1), ("Reset to default", 0)] {
            let item = makeItem(title, #selector(adjustGround(_:)), tag: adjustment)
            groundItems.append(item)
            ground.addItem(item)
        }

        menu.addItem(.separator())
        menu.addItem(makeItem("Quit DeskLoaf", #selector(quit), key: "q"))
        item.menu = menu
        statusItem = item
    }

    private func addSubmenu(_ title: String, to menu: NSMenu) -> NSMenu {
        let submenu = NSMenu()
        let item = NSMenuItem(title: title, action: nil, keyEquivalent: "")
        item.submenu = submenu
        menu.addItem(item)
        return submenu
    }

    private func makeItem(_ title: String, _ action: Selector, tag: Int = 0, key: String = "") -> NSMenuItem {
        let item = NSMenuItem(title: title, action: action, keyEquivalent: key)
        item.target = self
        item.tag = tag
        return item
    }

    func menuWillOpen(_ menu: NSMenu) {
        for (item, activity) in animationItems {
            item.state = activity == session.manualActivity ? .on : .off
        }
        for item in sizeItems { item.state = item.tag == preferences.height ? .on : .off }
        for (item, level) in activityItems { item.state = level == session.level ? .on : .off }
        let offset = preferences.groundOffset
        groundMenu?.title = offset == 0 ? "Ground Offset" : "Ground Offset (\(offset > 0 ? "+" : "")\(offset) pt)"
        for item in groundItems {
            item.isEnabled = item.tag == 0 || PetPreferences.groundOffsets.contains(offset + item.tag)
        }
        groundMenu?.submenu?.autoenablesItems = false
        autonomousItem?.state = session.autonomous ? .on : .off
        pauseItem?.title = session.paused ? "Resume" : "Pause"
        visibilityItem?.title = session.hidden ? "Show Pet" : "Hide Pet"
        demoItem?.state = session.player.isDemo ? .on : .off
    }

    @objc private func selectAnimation(_ item: NSMenuItem) {
        change { session.select(animationItems[item.tag].1) }
    }

    @objc private func selectSize(_ item: NSMenuItem) {
        change { preferences.height = item.tag }
    }

    @objc private func selectLevel(_ item: NSMenuItem) {
        change {
            let level = activityItems[item.tag].1
            preferences.level = level
            session.setLevel(level)
        }
    }

    @objc private func adjustGround(_ item: NSMenuItem) {
        change {
            preferences.groundOffset = item.tag == 0
                ? PetPreferences.defaultGroundOffset : preferences.groundOffset + item.tag
        }
    }

    @objc private func toggleAutonomous() {
        change {
            preferences.autonomous = !session.autonomous
            session.setAutonomous(preferences.autonomous)
        }
    }

    @objc private func togglePause() {
        change { session.paused.toggle() }
    }

    @objc private func toggleVisibility() {
        change {
            session.hidden.toggle()
            preferences.hidden = session.hidden
        }
    }

    @objc private func toggleDemo() {
        change { session.toggleDemo() }
    }

    @objc private func quit() {
        NSApp.terminate(nil)
    }
}

func runtimeURL() -> URL {
    let arguments = CommandLine.arguments
    if arguments.count == 3, arguments[1] == "--runtime" {
        return URL(fileURLWithPath: arguments[2])
    }
    return Bundle.main.resourceURL!.appendingPathComponent("runtime/runtime.json")
}

if CommandLine.arguments.count == 3, CommandLine.arguments[1] == "--validate-character" {
    do {
        let runtime = URL(fileURLWithPath: CommandLine.arguments[2])
        let library = try SpriteLibrary(metadataURL: runtime)
        let profile = try BehaviorProfile.load(beside: runtime)
        _ = try PetPlayer(library: library, walkSpeed: profile.walkSourcePixelsPerSecond, seed: 1)
        print("PASS: native character runtime loaded")
        exit(EXIT_SUCCESS)
    } catch {
        fputs("Native character validation failed: \(error.localizedDescription)\n", stderr)
        exit(EXIT_FAILURE)
    }
}

let app = NSApplication.shared
app.setActivationPolicy(.accessory)
do {
    let runtime = runtimeURL()
    let library = try SpriteLibrary(metadataURL: runtime)
    let preferences = PetPreferences(defaults: PetPreferences.defaults(forBundleIdentifier: Bundle.main.bundleIdentifier))
    let profile = try BehaviorProfile.load(beside: runtime)
    let player = try PetPlayer(library: library, walkSpeed: profile.walkSourcePixelsPerSecond)
    let session = PetSession(player: player, scheduler: BehaviorScheduler(profile: profile, capabilities: player.capabilities),
                             autonomous: preferences.autonomous, level: preferences.level)
    let delegate = AppDelegate(library: library, session: session, preferences: preferences)
    app.delegate = delegate
    withExtendedLifetime(delegate) { app.run() }
} catch {
    let alert = NSAlert()
    alert.messageText = "DeskLoaf could not load its character"
    alert.informativeText = error.localizedDescription
    alert.runModal()
    exit(EXIT_FAILURE)
}
