import AppKit

struct OverlayLayout: Equatable {
    let scale: CGFloat
    let canvas: CGSize
    let anchor: CGPoint
    let horizontalRange: ClosedRange<CGFloat>
    private let ground: CGFloat
    private let backingScale: CGFloat

    init(library: SpriteLibrary, height: CGFloat, visibleFrame: CGRect, backingScale: CGFloat,
         groundOffset: CGFloat = 0) {
        scale = height / library.referenceHeight
        canvas = CGSize(width: library.canvas.width * scale, height: library.canvas.height * scale)
        anchor = CGPoint(x: library.topLeftAnchor.x * scale,
                         y: (library.canvas.height - library.topLeftAnchor.y) * scale)
        self.backingScale = backingScale
        ground = visibleFrame.minY + groundOffset
        let left = visibleFrame.minX + anchor.x
        let right = visibleFrame.maxX - (canvas.width - anchor.x)
        horizontalRange = left <= right ? left...right : visibleFrame.midX...visibleFrame.midX
    }

    func frame(at x: CGFloat) -> CGRect {
        func snap(_ value: CGFloat) -> CGFloat { (value * backingScale).rounded() / backingScale }
        return CGRect(x: snap(x - anchor.x), y: snap(ground - anchor.y),
                      width: snap(canvas.width), height: snap(canvas.height))
    }
}

final class PetOverlay: NSPanel {
    private final class SpriteView: NSView {
        var image: CGImage?

        override func draw(_ dirtyRect: NSRect) {
            guard let context = NSGraphicsContext.current?.cgContext else { return }
            context.clear(dirtyRect)
            guard let image else { return }
            context.interpolationQuality = .none
            context.draw(image, in: bounds)
        }
    }

    private let spriteView = SpriteView()
    private var lastClip: String?
    private var lastFrame: Int?

    init() {
        super.init(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel],
                   backing: .buffered, defer: true)
        title = "DeskLoaf Overlay"
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        ignoresMouseEvents = true
        hidesOnDeactivate = false
        level = .floating
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        contentView = spriteView
        isReleasedWhenClosed = false
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    func present(_ player: PetPlayer, layout: OverlayLayout) {
        let target = layout.frame(at: player.x)
        let resized = frame.size != target.size
        if frame != target { setFrame(target, display: false) }

        let index = player.frameIndex
        if lastClip != player.clipID || lastFrame != index {
            spriteView.image = player.image
            spriteView.needsDisplay = true
            lastClip = player.clipID
            lastFrame = index
        }
        if resized { spriteView.needsDisplay = true }
    }
}
