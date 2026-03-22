import SpriteKit

class GameScene: SKScene {

    private var player: PlayerController!
    private var moveStick: VirtualJoystick!
    private var aimStick: VirtualJoystick!
    private var lastTime: TimeInterval = 0

    override func didMove(to view: SKView) {
        backgroundColor = SKColor(red: 0.08, green: 0.08, blue: 0.12, alpha: 1)
        physicsWorld.gravity = .zero

        setupArena()
        setupPlayer()
        setupControls()
    }

    private func setupArena() {
        let rect = CGRect(x: -size.width/2 + 20, y: -size.height/2 + 20,
                          width: size.width - 40, height: size.height - 40)

        let border = SKShapeNode(rect: rect, cornerRadius: 8)
        border.strokeColor = SKColor(white: 0.3, alpha: 1)
        border.lineWidth = 2
        addChild(border)

        // walls
        let wall = SKPhysicsBody(edgeLoopFrom: rect)
        wall.categoryBitMask = 0x8
        wall.friction = 0
        border.physicsBody = wall

        // grid
        for x in stride(from: rect.minX, through: rect.maxX, by: 80) {
            let l = SKShapeNode(rectOf: CGSize(width: 0.5, height: rect.height))
            l.position.x = x
            l.strokeColor = SKColor(white: 0.15, alpha: 1)
            addChild(l)
        }
    }

    private func setupPlayer() {
        player = PlayerController(scene: self)
        player.sprite.position = .zero
        addChild(player.sprite)
    }

    private func setupControls() {
        let pad = max(view?.safeAreaInsets.bottom ?? 0, 20)

        moveStick = VirtualJoystick()
        moveStick.position = CGPoint(x: -size.width/2 + 100, y: -size.height/2 + pad + 80)
        moveStick.zPosition = 1000
        addChild(moveStick)

        aimStick = VirtualJoystick()
        aimStick.position = CGPoint(x: size.width/2 - 100, y: -size.height/2 + pad + 80)
        aimStick.zPosition = 1000
        addChild(aimStick)
    }

    override func update(_ currentTime: TimeInterval) {
        let dt = lastTime == 0 ? 1.0/60.0 : min(currentTime - lastTime, 1.0/30.0)
        lastTime = currentTime

        player.update(dt: dt, move: moveStick.direction, aim: aimStick.direction, time: currentTime)
    }
}
