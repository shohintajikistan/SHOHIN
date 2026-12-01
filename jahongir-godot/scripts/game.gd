extends Node2D

const PLAYER := 0
const ENEMY := 1
const NEUTRAL := 2
const COLORS := [Color("#38bdf8"), Color("#fb536b"), Color("#94a3b8")]
const BG := Color("#091426")
const GOLD := Color("#f5c96a")

var bases: Array[Dictionary] = []
var troops: Array[Dictionary] = []
var drag_from := -1
var drag_pos := Vector2.ZERO
var elapsed := 0.0
var level := 1
var message := "ПЕРЕТЯНИ ЛИНИЮ ОТ СВОЕЙ БАЗЫ"

func _ready() -> void:
	get_viewport().size_changed.connect(queue_redraw)
	new_battle()

func new_battle() -> void:
	bases.clear()
	troops.clear()
	var p := Vector2(150, 930)
	var e := Vector2(570, 340)
	var n1 := Vector2(355, 600)
	var n2 := Vector2(570, 850)
	bases = [
		make_base(p, PLAYER, 38, 5.0),
		make_base(e, ENEMY, 38, 5.0),
		make_base(n1, NEUTRAL, 18, 7.0),
		make_base(n2, NEUTRAL, 14, 6.0)
	]
	message = "УРОВЕНЬ %d  •  ЗАХВАТИ ВСЕ БАЗЫ" % level
	queue_redraw()

func make_base(pos: Vector2, owner: int, count: int, rate: float) -> Dictionary:
	return {"pos": pos, "owner": owner, "count": count, "rate": rate, "radius": 57.0}

func _process(delta: float) -> void:
	elapsed += delta
	for b in bases:
		if b.owner != NEUTRAL:
			b.count += delta * b.rate
	for i in range(troops.size() - 1, -1, -1):
		var t: Dictionary = troops[i]
		var target: Dictionary = bases[t.target]
		var direction: Vector2 = (target.pos - t.pos).normalized()
		t.pos += direction * 210.0 * delta
		if t.pos.distance_to(target.pos) <= target.radius:
			resolve_arrival(t, target)
			troops.remove_at(i)
	queue_redraw()

func resolve_arrival(t: Dictionary, target: Dictionary) -> void:
	var power: float = t.power
	if target.owner == t.owner:
		target.count += power
	elif power > target.count:
		target.owner = t.owner
		target.count = power - target.count
		message = "БАЗА ЗАХВАЧЕНА!"
	else:
		target.count -= power
		if target.count <= 0.0:
			target.owner = t.owner
			target.count = absf(target.count)
			message = "БАЗА ЗАХВАЧЕНА!"

func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		if event.pressed:
			begin_drag(event.position)
		else:
			end_drag(event.position)
	elif event is InputEventScreenDrag:
		drag_pos = event.position
		queue_redraw()
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		if event.pressed:
			begin_drag(event.position)
		else:
			end_drag(event.position)
	elif event is InputEventMouseMotion and drag_from >= 0:
		drag_pos = event.position
		queue_redraw()

func begin_drag(screen_pos: Vector2) -> void:
	var p := screen_to_game(screen_pos)
	drag_from = -1
	for i in range(bases.size()):
		if bases[i].owner == PLAYER and p.distance_to(bases[i].pos) < bases[i].radius + 18.0:
			drag_from = i
			drag_pos = p
			break
	queue_redraw()

func end_drag(screen_pos: Vector2) -> void:
	if drag_from < 0:
		return
	var p := screen_to_game(screen_pos)
	var target := -1
	for i in range(bases.size()):
		if i != drag_from and p.distance_to(bases[i].pos) < bases[i].radius + 28.0:
			target = i
			break
	if target >= 0:
		var send_count := int(floor(bases[drag_from].count * 0.5))
		if send_count > 0:
			bases[drag_from].count -= send_count
			troops.append({"pos": bases[drag_from].pos, "owner": PLAYER, "target": target, "power": send_count})
	drag_from = -1
	queue_redraw()

func screen_to_game(p: Vector2) -> Vector2:
	var s := get_viewport_rect().size
	return Vector2(p.x * 720.0 / s.x, p.y * 1280.0 / s.y)

func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, Vector2(720, 1280)), BG)
	# Soft map grid and decorative territory rings
	for x in range(0, 720, 48):
		draw_line(Vector2(x, 110), Vector2(x, 1180), Color("#14243a"), 1.0)
	for y in range(120, 1180, 48):
		draw_line(Vector2(20, y), Vector2(700, y), Color("#14243a"), 1.0)
	# Territory links
	draw_line(bases[0].pos, bases[2].pos, Color("#27415b"), 3.0)
	draw_line(bases[2].pos, bases[1].pos, Color("#27415b"), 3.0)
	draw_line(bases[2].pos, bases[3].pos, Color("#27415b"), 3.0)
	# Header
	draw_string(ThemeDB.fallback_font, Vector2(34, 62), "JAHONGIR", HORIZONTAL_ALIGNMENT_LEFT, -1, 34, GOLD)
	draw_string(ThemeDB.fallback_font, Vector2(36, 102), message, HORIZONTAL_ALIGNMENT_LEFT, 650, 17, Color("#dbeafe"))
	# Bases
	for i in range(bases.size()):
		var b: Dictionary = bases[i]
		var c: Color = COLORS[b.owner]
		draw_circle(b.pos, 72, Color(c, 0.10))
		draw_arc(b.pos, 65, 0, TAU, 64, Color(c, 0.65), 3.0, true)
		draw_circle(b.pos, 53, Color("#14243a"))
		draw_circle(b.pos, 47, c)
		draw_circle(b.pos, 35, Color(c).darkened(0.20))
		draw_string(ThemeDB.fallback_font, b.pos + Vector2(-18, 9), str(int(b.count)), HORIZONTAL_ALIGNMENT_CENTER, 36, 25, Color.WHITE)
		draw_string(ThemeDB.fallback_font, b.pos + Vector2(-45, 88), ["ВАША БАЗА", "ВРАГ", "НЕЙТРАЛЬНАЯ"][b.owner], HORIZONTAL_ALIGNMENT_CENTER, 90, 13, Color("#dbeafe"))
	# Troops
	for t in troops:
		var c: Color = COLORS[t.owner]
		draw_circle(t.pos, 13, Color(c, 0.28))
		draw_circle(t.pos, 7, c)
	# Drag line
	if drag_from >= 0:
		draw_line(bases[drag_from].pos, drag_pos, Color("#f5c96a"), 5.0, true)
		draw_circle(drag_pos, 10, GOLD)
	# Bottom instructions
	draw_string(ThemeDB.fallback_font, Vector2(36, 1190), "ПРОВЕДИ ПАЛЬЦЕМ ОТ СВОЕЙ БАЗЫ К ЦЕЛИ", HORIZONTAL_ALIGNMENT_LEFT, 650, 16, Color("#9fb4cc"))
	draw_string(ThemeDB.fallback_font, Vector2(36, 1232), "СИНИЕ — ТВОИ  •  КРАСНЫЕ — ВРАГ  •  СЕРЫЕ — НЕЙТРАЛЬНЫЕ", HORIZONTAL_ALIGNMENT_LEFT, 650, 12, Color("#7188a5"))
