import SpriteKit

class VirtualJoystick: SKNode {

    var direction: CGVector = .zero
    var isActive = false

    private let base_node: SKShapeNode
    private let knob: SKShapeNode
    private let radius: CGFloat
    private let deadZone: CGFloat = 0.12
    private var tracking: UITouch?

    init(radius: CGFloat = 50, knobRadius: CGFloat = 22) {
        self.radius = radius

        base_node = SKShapeNode(circleOfRadius: radius)
        base_node.fillColor = SKColor(white: 1, alpha: 0.15)
        base_node.strokeColor = .clear

        knob = SKShapeNode(circleOfRadius: knobRadius)
        knob.fillColor = SKColor(white: 1, alpha: 0.35)
        knob.strokeColor = .clear

        super.init()
        isUserInteractionEnabled = true
        addChild(base_node)
        addChild(knob)
    }

    required init?(coder: NSCoder) { fatalError() }

    override func touchesBegan(_ touches: Set<UITouch>, with event: UIEvent?) {
        guard tracking == nil, let t = touches.first else { return }
        tracking = t
        isActive = true
        knob.fillColor = SKColor(white: 1, alpha: 0.6)
        update(t)
    }

    override func touchesMoved(_ touches: Set<UITouch>, with event: UIEvent?) {
        guard let t = tracking, touches.contains(t) else { return }
        update(t)
    }

    override func touchesEnded(_ touches: Set<UITouch>, with event: UIEvent?) {
        guard let t = tracking, touches.contains(t) else { return }
        reset()
    }

    override func touchesCancelled(_ touches: Set<UITouch>, with event: UIEvent?) {
        reset()
    }

    private func update(_ touch: UITouch) {
        let pos = touch.location(in: self)
        let dist = min(hypot(pos.x, pos.y), radius)
        let angle = atan2(pos.y, pos.x)

        knob.position = CGPoint(x: cos(angle) * dist, y: sin(angle) * dist)

        let mag = dist / radius
        if mag < deadZone {
            direction = .zero
        } else {
            let adj = (mag - deadZone) / (1 - deadZone)
            direction = CGVector(dx: cos(angle) * adj, dy: sin(angle) * adj)
        }
    }

    private func reset() {
        tracking = nil
        isActive = false
        direction = .zero
        knob.fillColor = SKColor(white: 1, alpha: 0.35)
        knob.run(.move(to: .zero, duration: 0.08))
    }
}
