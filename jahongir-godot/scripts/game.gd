extends Node2D

const PLAYER := 0
const ENEMY_RED := 1
const ENEMY_VIOLET := 2
const NEUTRAL := 3
const COLORS := [
    Color("#38bdf8"),
    Color("#fb536b"),
    Color("#a78bfa"),
    Color("#94a3b8")
]
const BG := Color("#091426")
const GOLD := Color("#f5c96a")
const MAP_BOTTOM := 1110.0

var bases: Array[Dictionary] = []
var troops: Array[Dictionary] = []
var drag_from := -1
var drag_pos := Vector2.ZERO
var elapsed := 0.0
var ai_elapsed := 0.0
var level := 1
var match_over := false
var victory := false
var message := "ПЕРЕТЯНИ ОТРЯД НА ЦЕЛЬ"
var toast_time := 0.0

func _ready() -> void:
    randomize()
    get_viewport().size_changed.connect(queue_redraw)
    new_battle()

func new_battle() -> void:
    bases.clear()
    troops.clear()
    drag_from = -1
    elapsed = 0.0
    ai_elapsed = 0.0
    match_over = false
    victory = false
    var bonus := (level - 1) * 3
    bases = [
        make_base(Vector2(125, 950), PLAYER, 38 + bonus, 5.0),
        make_base(Vector2(570, 250), ENEMY_RED, 34 + bonus, 4.6 + level * 0.08),
        make_base(Vector2(580, 950), ENEMY_VIOLET, 30 + bonus, 4.2 + level * 0.07),
        make_base(Vector2(350, 570), NEUTRAL, 18 + bonus, 0.0),
        make_base(Vector2(150, 300), NEUTRAL, 14 + bonus, 0.0),
        make_base(Vector2(570, 620), NEUTRAL, 20 + bonus, 0.0),
        make_base(Vector2(350, 850), NEUTRAL, 16 + bonus, 0.0)
    ]
    message = "УРОВЕНЬ %d  •  ЗАХВАТИ ВСЕ ТЕРРИТОРИИ" % level
    toast_time = 3.0
    queue_redraw()

func make_base(pos: Vector2, owner: int, count: int, rate: float) -> Dictionary:
    return {"pos": pos, "owner": owner, "count": float(count), "rate": rate, "radius": 48.0}

func _process(delta: float) -> void:
    if match_over:
        queue_redraw()
        return
    elapsed += delta
    ai_elapsed += delta
    toast_time = maxf(0.0, toast_time - delta)
    for i in range(bases.size()):
        if int(bases[i].owner) != NEUTRAL:
            bases[i].count = minf(999.0, float(bases[i].count) + delta * float(bases[i].rate))
    var ai_interval := maxf(2.6, 5.0 - float(level - 1) * 0.12)
    if ai_elapsed >= ai_interval:
        ai_elapsed = 0.0
        _ai_attack(ENEMY_RED)
        _ai_attack(ENEMY_VIOLET)
    for i in range(troops.size() - 1, -1, -1):
        var troop: Dictionary = troops[i]
        var target_index := int(troop.target)
        var target: Dictionary = bases[target_index]
        var direction: Vector2 = target.pos - troop.pos
        var step := float(troop.speed) * delta
        if direction.length() <= step + float(target.radius):
            _resolve_arrival(troop, target_index)
            troops.remove_at(i)
        else:
            troop.pos += direction.normalized() * step
            troops[i] = troop
    _check_match()
    queue_redraw()

func _input(event: InputEvent) -> void:
    if match_over:
        if event is InputEventScreenTouch and event.pressed:
            _finish_tap(screen_to_game(event.position))
        elif event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
            _finish_tap(screen_to_game(event.position))
        return
    if event is InputEventScreenTouch:
        if event.pressed:
            begin_drag(event.position)
        else:
            end_drag(event.position)
    elif event is InputEventScreenDrag:
        drag_pos = screen_to_game(event.position)
        queue_redraw()
    elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
        if event.pressed:
            begin_drag(event.position)
        else:
            end_drag(event.position)
    elif event is InputEventMouseMotion and drag_from >= 0:
        drag_pos = screen_to_game(event.position)
        queue_redraw()

func _finish_tap(point: Vector2) -> void:
    if point.y > 1110.0:
        if victory:
            level += 1
        new_battle()

func begin_drag(screen_pos: Vector2) -> void:
    var point := screen_to_game(screen_pos)
    if point.y > 1110.0:
        if point.x < 360.0:
            _upgrade_all()
        else:
            new_battle()
        return
    drag_from = -1
    for i in range(bases.size()):
        if int(bases[i].owner) == PLAYER and point.distance_to(bases[i].pos) < float(bases[i].radius) + 24.0:
            drag_from = i
            drag_pos = point
            break
    queue_redraw()

func end_drag(screen_pos: Vector2) -> void:
    if drag_from < 0:
        return
    var point := screen_to_game(screen_pos)
    var target := -1
    for i in range(bases.size()):
        if i != drag_from and point.distance_to(bases[i].pos) < float(bases[i].radius) + 30.0:
            target = i
            break
    if target >= 0:
        _launch_army(drag_from, target, PLAYER, 0.58)
    drag_from = -1
    queue_redraw()

func screen_to_game(point: Vector2) -> Vector2:
    var size := get_viewport_rect().size
    return Vector2(point.x * 720.0 / size.x, point.y * 1280.0 / size.y)

func _launch_army(source_index: int, target_index: int, owner: int, fraction: float) -> void:
    if source_index == target_index:
        return
    var source: Dictionary = bases[source_index]
    var amount := int(floor(float(source.count) * fraction))
    if amount < 1:
        return
    source.count = float(source.count) - amount
    bases[source_index] = source
    troops.append({
        "pos": source.pos,
        "owner": owner,
        "target": target_index,
        "power": amount,
        "speed": 220.0 if owner == PLAYER else 185.0
    })

func _ai_attack(owner: int) -> void:
    var sources: Array[int] = []
    var targets: Array[int] = []
    for i in range(bases.size()):
        if int(bases[i].owner) == owner and float(bases[i].count) >= 13.0:
            sources.append(i)
        elif int(bases[i].owner) != owner:
            targets.append(i)
    if sources.is_empty() or targets.is_empty():
        return
    var source_index: int = sources[randi() % sources.size()]
    var target_index: int = targets[randi() % targets.size()]
    _launch_army(source_index, target_index, owner, 0.43)

func _resolve_arrival(troop: Dictionary, target_index: int) -> void:
    var target: Dictionary = bases[target_index]
    var force := float(troop.power)
    if int(target.owner) == int(troop.owner):
        target.count += force
    elif force > float(target.count):
        target.owner = int(troop.owner)
        target.count = force - float(target.count)
        if int(troop.owner) == PLAYER:
            message = "ТЕРРИТОРИЯ ЗАХВАЧЕНА!"
            toast_time = 1.6
    else:
        target.count = float(target.count) - force
    bases[target_index] = target

func _upgrade_all() -> void:
    var army_total := 0.0
    for base in bases:
        if int(base.owner) == PLAYER:
            army_total += float(base.count)
    if army_total < 65.0:
        message = "НУЖНО 65 ВОЙСК ДЛЯ УЛУЧШЕНИЯ"
    else:
        var cost := 32.0
        for i in range(bases.size()):
            if int(bases[i].owner) == PLAYER:
                bases[i].count = maxf(0.0, float(bases[i].count) - cost / maxf(1.0, float(_player_base_count())))
                bases[i].rate = minf(9.0, float(bases[i].rate) + 0.7)
        message = "ПРОИЗВОДСТВО УСИЛЕНО"
    toast_time = 2.0

func _player_base_count() -> int:
    var count := 0
    for base in bases:
        if int(base.owner) == PLAYER:
            count += 1
    return maxi(1, count)

func _check_match() -> void:
    var player_bases := 0
    var opponents := 0
    for base in bases:
        if int(base.owner) == PLAYER:
            player_bases += 1
        else:
            opponents += 1
    if player_bases == 0:
        match_over = true
        victory = false
        message = "ПОРАЖЕНИЕ"
    elif opponents == 0:
        match_over = true
        victory = true
        message = "ПОБЕДА!"

func _draw() -> void:
    draw_rect(Rect2(Vector2.ZERO, Vector2(720, 1280)), BG)
    for x in range(0, 720, 48):
        draw_line(Vector2(x, 110), Vector2(x, MAP_BOTTOM), Color("#14243a"), 1.0)
    for y in range(120, int(MAP_BOTTOM), 48):
        draw_line(Vector2(20, y), Vector2(700, y), Color("#14243a"), 1.0)
    draw_rect(Rect2(0, 0, 720, 125), Color("#10243a"))
    draw_string(ThemeDB.fallback_font, Vector2(34, 62), "JAHONGIR", HORIZONTAL_ALIGNMENT_LEFT, -1, 34, GOLD)
    draw_string(ThemeDB.fallback_font, Vector2(500, 58), "УРОВЕНЬ %d" % level, HORIZONTAL_ALIGNMENT_LEFT, 190, 18, Color("#dbeafe"))
    draw_string(ThemeDB.fallback_font, Vector2(36, 104), message, HORIZONTAL_ALIGNMENT_LEFT, 650, 16, Color("#dbeafe"))
    for i in range(bases.size()):
        var base: Dictionary = bases[i]
        var color: Color = COLORS[int(base.owner)]
        var radius := float(base.radius)
        if i == drag_from:
            draw_circle(base.pos, 76.0, Color(color, 0.13))
            draw_arc(base.pos, 78.0, 0.0, TAU, 64, Color("#f5e5a3"), 4.0)
        draw_circle(base.pos + Vector2(0, 8), radius + 5.0, Color("#020812", 0.55))
        draw_circle(base.pos, radius + 4.0, Color(color, 0.22))
        draw_circle(base.pos, radius, Color("#14243a"))
        draw_circle(base.pos, radius - 7.0, color)
        draw_arc(base.pos, radius, 0.0, TAU, 64, color.lightened(0.38), 3.0)
        draw_string(ThemeDB.fallback_font, base.pos + Vector2(-24, 9), str(int(base.count)), HORIZONTAL_ALIGNMENT_CENTER, 48, 27, Color.WHITE)
        var label := ["ВАША БАЗА", "КРАСНЫЕ", "ФИОЛЕТОВЫЕ", "НЕЙТРАЛЬНЫЕ"][int(base.owner)]
        draw_string(ThemeDB.fallback_font, base.pos + Vector2(-55, 83), label, HORIZONTAL_ALIGNMENT_CENTER, 110, 12, Color("#dbeafe"))
    for troop in troops:
        var color: Color = COLORS[int(troop.owner)]
        draw_circle(troop.pos, 17.0, Color(color, 0.22))
        draw_circle(troop.pos, 9.0, color)
        draw_circle(troop.pos, 3.5, Color.WHITE)
    if drag_from >= 0:
        draw_line(bases[drag_from].pos, drag_pos, Color("#f5c96a"), 5.0, true)
        draw_circle(drag_pos, 11.0, GOLD)
    draw_rect(Rect2(0, 1130, 720, 150), Color("#10243a"))
    draw_rect(Rect2(24, 1150, 322, 82), Color("#155a7c"))
    draw_rect(Rect2(374, 1150, 322, 82), Color("#243b55"))
    draw_string(ThemeDB.fallback_font, Vector2(85, 1200), "УЛУЧШИТЬ БАЗЫ", HORIZONTAL_ALIGNMENT_LEFT, 230, 20, Color.WHITE)
    draw_string(ThemeDB.fallback_font, Vector2(475, 1200), "ЗАНОВО", HORIZONTAL_ALIGNMENT_LEFT, 160, 20, Color.WHITE)
    draw_string(ThemeDB.fallback_font, Vector2(30, 1260), "СИНИЕ — ТВОИ   •   КРАСНЫЕ И ФИОЛЕТОВЫЕ — ВРАГИ", HORIZONTAL_ALIGNMENT_LEFT, 660, 12, Color("#8299b5"))
    if match_over:
        draw_rect(Rect2(Vector2.ZERO, Vector2(720, 1280)), Color("#020916", 0.84))
        draw_string(ThemeDB.fallback_font, Vector2(0, 575), message, HORIZONTAL_ALIGNMENT_CENTER, 720, 46, GOLD if victory else COLORS[ENEMY_RED])
        draw_string(ThemeDB.fallback_font, Vector2(0, 635), "КОСНИСЬ НИЖНЕЙ КНОПКИ", HORIZONTAL_ALIGNMENT_CENTER, 720, 18, Color.WHITE)

