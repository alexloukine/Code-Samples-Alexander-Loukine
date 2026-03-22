import SpriteKit

class PlayerController {

    let sprite: SKSpriteNode
    var moveSpeed: CGFloat = 200
    var fireRate: TimeInterval = 0.15
    var bulletSpeed: CGFloat = 550

    private weak var scene: SKScene?
    private var lastShot: TimeInterval = 0

    init(scene: SKScene) {
        self.scene = scene

        sprite = SKSpriteNode(color: .clear, size: CGSize(width: 40, height: 40))
        sprite.zPosition = 10

        // triangle shape facing right
        let path = CGMutablePath()
        path.move(to: CGPoint(x: 20, y: 0))
        path.addLine(to: CGPoint(x: -12, y: 14))
        path.addLine(to: CGPoint(x: -6, y: 0))
        path.addLine(to: CGPoint(x: -12, y: -14))
        path.closeSubpath()

        let shape = SKShapeNode(path: path)
        shape.fillColor = SKColor(red: 0.2, green: 0.85, blue: 1, alpha: 1)
        shape.strokeColor = .white
        shape.lineWidth = 1.5
        sprite.addChild(shape)

        sprite.physicsBody = SKPhysicsBody(circleOfRadius: 16)
        sprite.physicsBody?.categoryBitMask = 0x1 // player
        sprite.physicsBody?.collisionBitMask = 0x8 // walls
        sprite.physicsBody?.allowsRotation = false
        sprite.physicsBody?.linearDamping = 8
    }

    func update(dt: TimeInterval, move: CGVector, aim: CGVector, time: TimeInterval) {
        // movement
        if move != .zero {
            sprite.physicsBody?.velocity = CGVector(dx: move.dx * moveSpeed, dy: move.dy * moveSpeed)
        }

        // rotation - face aim stick, fallback to move stick
        let dir = aim != .zero ? aim : move
        if dir != .zero {
            let target = atan2(dir.dy, dir.dx)
            var delta = target - sprite.zRotation
            if delta > .pi { delta -= 2 * .pi }
            if delta < -.pi { delta += 2 * .pi }
            sprite.zRotation += delta * min(CGFloat(dt) * 12, 1)
        }

        // shoot when aiming
        if aim != .zero { shoot(time: time) }
    }

    private func shoot(time: TimeInterval) {
        guard time - lastShot >= fireRate, let scene = scene else { return }
        lastShot = time

        let b = SKShapeNode(circleOfRadius: 3)
        b.fillColor = .yellow
        b.strokeColor = .orange
        b.glowWidth = 2
        b.position = sprite.position
        b.zPosition = 5

        b.physicsBody = SKPhysicsBody(circleOfRadius: 3)
        b.physicsBody?.categoryBitMask = 0x2
        b.physicsBody?.collisionBitMask = 0
        b.physicsBody?.affectedByGravity = false

        let angle = sprite.zRotation
        b.physicsBody?.velocity = CGVector(dx: cos(angle) * bulletSpeed, dy: sin(angle) * bulletSpeed)

        scene.addChild(b)
        b.run(.sequence([.wait(forDuration: 1.5), .fadeOut(withDuration: 0.1), .removeFromParent()]))
    }
}
