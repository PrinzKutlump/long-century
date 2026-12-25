extends Node2D
## The war drawn on the map (round 10, "war on the map"): the frontier glows and pulses, enemy columns
## march on it with dust, our line stands in their path, guns flash and smoke drifts. It sits in map
## space, so pinch and drag carry it; figures and widths keep their size on screen. `time` is set by the
## war scene, which also owns the sound.

const LINE_ART: Texture2D = preload("res://art/war/line.webp")
const LINE_COAT: Texture2D = preload("res://art/war/line_coat.webp")
const HORSE_ART: Texture2D = preload("res://art/war/horse.webp")
const HORSE_COAT: Texture2D = preload("res://art/war/horse_coat.webp")
const LOOK = preload("res://map/look.gd")
const FOOT := 70.0  # screen px, a soldier's height
const HORSE := 88.0
const GLOW_COLOUR := Color(1.0, 0.19, 0.12)
const CORE_COLOUR := Color(1.0, 0.89, 0.63)
# When each gun fires, seconds into the scene, and where along and across our line (screen px).
const GUNS := [[4.0, -70, 0], [4.6, 90, 8], [5.3, 10, -16], [5.9, -130, 14], [6.5, 140, -4], [7.1, 40, 10]]
const GUN_REPEAT := 3.2  # after the first volley the guns keep firing while the bar is up

var time := 0.0
var facts: Dictionary = {}
var colours: Dictionary = {}  # nation -> counter colour
var map: Node
var _glows: Array = []  # [Line2D, screen width, alpha]
var _figures := Node2D.new()
var _puff: Texture2D
var _soft: Texture2D
var _font: FontVariation


func setup(map_node: Node, war_facts: Dictionary) -> void:
	name = "WarLayer"
	map = map_node
	facts = war_facts
	colours = map.units._colours
	_puff = _puff_texture(5)
	_soft = _band_texture(1.6)
	var core := _band_texture(0.35)
	for chain: PackedVector2Array in facts.chains:
		_glow(chain, _soft, GLOW_COLOUR, 42.0, 0.85)
		_glow(chain, _soft, GLOW_COLOUR, 17.0, 1.0)
		_glow(chain, core, CORE_COLOUR, 4.5, 1.0)
	add_child(_figures)
	_figures.draw.connect(_draw_figures)
	_font = FontVariation.new()
	_font.base_font = ThemeDB.fallback_font
	_font.variation_embolden = 0.8


func _glow(chain: PackedVector2Array, texture: Texture2D, colour: Color, width: float, alpha: float) -> void:
	var line := Line2D.new()
	line.points = chain
	line.texture = texture
	line.texture_mode = Line2D.LINE_TEXTURE_STRETCH
	line.joint_mode = Line2D.LINE_JOINT_ROUND
	line.begin_cap_mode = Line2D.LINE_CAP_ROUND
	line.end_cap_mode = Line2D.LINE_CAP_ROUND
	line.default_color = colour
	line.modulate.a = 0.0
	add_child(line)
	_glows.append([line, width, alpha])


# A white band whose alpha fades toward both edges; `soft` above 1 gives a wider haze.
func _band_texture(soft: float) -> Texture2D:
	var image := Image.create(4, 32, false, Image.FORMAT_RGBA8)
	for y in 32:
		var off := absf((y + 0.5) / 16.0 - 1.0)
		var alpha := pow(clampf(1.0 - off, 0.0, 1.0), soft) if soft >= 1.0 else clampf((1.0 - off) / soft, 0.0, 1.0)
		for x in 4:
			image.set_pixel(x, y, Color(1, 1, 1, alpha))
	return ImageTexture.create_from_image(image)


# One cloud of smoke: a few soft balls run together.
func _puff_texture(seed_value: int) -> Texture2D:
	var random := RandomNumberGenerator.new()
	random.seed = seed_value
	var size := 96
	var balls: Array = []
	for _ball in 12:
		balls.append([Vector2(random.randfn(48.0, 12.0), random.randfn(50.0, 9.0)), random.randf_range(10.0, 22.0),
			random.randf_range(0.35, 0.7)])
	var image := Image.create(size, size, false, Image.FORMAT_RGBA8)
	for y in size:
		for x in size:
			var clear := 1.0
			for ball: Array in balls:
				var near: float = 1.0 - Vector2(x, y).distance_to(ball[0]) / (ball[1] as float)
				if near > 0.0:
					clear *= 1.0 - smoothstep(0.0, 0.7, near) * (ball[2] as float)
			var edge := clampf((48.0 - Vector2(x - 48, y - 48).length()) / 12.0, 0.0, 1.0)
			image.set_pixel(x, y, Color(1, 1, 1, (1.0 - clear) * edge))
	return ImageTexture.create_from_image(image)


func _process(_delta: float) -> void:
	var zoom: float = maxf(map.zoom, 0.0001)
	var appear := clampf((time - 0.3) / 1.0, 0.0, 1.0)
	var pulse := 0.72 + 0.28 * sin(time * 5.5)
	for glow: Array in _glows:
		var line: Line2D = glow[0]
		if not is_equal_approx(line.width, glow[1] / zoom):
			line.width = glow[1] / zoom
		line.modulate.a = glow[2] * appear * (pulse if glow[1] > 6.0 else 1.0)
	_figures.queue_redraw()


static func _ease(value: float) -> float:
	return 1.0 - pow(1.0 - clampf(value, 0.0, 1.0), 3.0)


# Screen offsets are turned into map units here, so a figure keeps its size at any zoom.
func _at(point: Vector2) -> void:
	var zoom: float = maxf(map.zoom, 0.0001)
	_figures.draw_set_transform(point, 0.0, Vector2.ONE / zoom)


func _draw_figures() -> void:
	if facts.is_empty():
		return
	var sprites: Array = []  # [screen y, anchor, offset, horse, nation, alpha]
	var plates: Array = []  # [anchor, offset, count, nation, edge, alpha]
	var dust: Array = []
	var banners: Array = []  # [anchor, pole foot, nation, alpha]
	for index in facts.columns.size():
		_column(index, facts.columns[index], sprites, plates, dust, banners)
	_our_line(sprites, plates, banners)
	for cloud: Array in dust:
		_cloud(cloud[0], cloud[1], cloud[2], Color(0.84, 0.70, 0.48, cloud[3]))
	sprites.sort_custom(func(a: Array, b: Array) -> bool: return a[0] < b[0])
	for sprite: Array in sprites:
		_figure(sprite[1], sprite[2], sprite[3], sprite[4], sprite[5])
	for banner: Array in banners:
		_banner(banner[0], banner[1], banner[2], banner[3])
	for plate: Array in plates:
		_plate(plate[0], plate[1], plate[2], plate[3], plate[4], plate[5])
	_guns()


func _column(index: int, column: Dictionary, sprites: Array, plates: Array, dust: Array, banners: Array) -> void:
	var start := 2.2 + index * 0.25
	var alpha := clampf((time - start) / 0.4, 0.0, 1.0)
	if alpha <= 0.0:
		return
	var walked := _ease((time - start) / 3.6)
	var toward: Vector2 = column.toward
	var head := toward * lerpf(column.from, column.halt, walked)
	var anchor: Vector2 = column.at
	# The road behind them, dashed.
	_at(anchor)
	var tail := toward * float(column.from)
	for dash in 7:
		var from := tail.lerp(head, dash / 7.0)
		_figures.draw_line(from, tail.lerp(head, (dash + 0.55) / 7.0), Color(1.0, 0.35, 0.24, 0.65 * alpha), 4.0, true)
	var marching: bool = walked < 0.97 and column.from > column.halt
	if marching:
		for puff in 3:
			dust.append([anchor, head + toward * (puff * 7.0) + Vector2(sin(time * 4.0 + puff) * 5.0, 0),
				44.0 + puff * 8.0, alpha * 0.5])
	var spots := [Vector2(-25, 18), Vector2(25, 18), Vector2(0, 4), Vector2(-20, -18), Vector2(20, -18)]
	var men := clampi(column.count, 1, 5)
	var order := [2, 0, 1, 3, 4]
	var lowest := 0.0
	for man in men:
		var spot: Vector2 = spots[order[man]]
		var bob := -absf(sin(time * 8.0 + man + index)) * 4.0 if marching else 0.0
		var place := head + spot + Vector2(0, bob)
		var horse: bool = column.cavalry and man == 0
		sprites.append([(map.map_rect.position + anchor * map.zoom).y + place.y, anchor, place, horse, column.owner, alpha])
		lowest = maxf(lowest, spot.y)
	banners.append([anchor, head + Vector2(8, -10), column.owner, alpha])
	plates.append([anchor, head + Vector2(0, lowest + FOOT * 0.5 + 8.0), column.count, column.owner, LOOK.PLATE_ENEMY, alpha])


func _our_line(sprites: Array, plates: Array, banners: Array) -> void:
	var line: Dictionary = facts.line
	var men := mini(int(line.count), 6)
	if men <= 0:
		return
	var toward: Vector2 = line.toward
	var along := toward.orthogonal()
	if along.x < 0.0:
		along = -along
	var back := -toward * float(line.halt)
	var anchor: Vector2 = line.at
	# Side by side across a front that faces up or down; two files deep across one that faces sideways.
	var files := 1 if absf(along.x) > 0.85 else 2
	var ranks := ceili(men / float(files))
	var lowest := Vector2(0, -INF)
	for man in men:
		var alpha := clampf((time - 3.4 - man * 0.12) / 0.4, 0.0, 1.0)
		var file := man % files
		var rank := man / files
		var place := back + along * (rank - (ranks - 1) * 0.5) * (40.0 if files == 1 else 44.0) \
			- toward * file * 34.0 + Vector2(0, (man % 2) * 9.0)
		if place.y > lowest.y:
			lowest = place
		if alpha > 0.0:
			sprites.append([(map.map_rect.position + anchor * map.zoom).y + place.y, anchor, place, false, facts.me, alpha])
	banners.append([anchor, back + Vector2(-8, -10), facts.me, clampf((time - 3.4) / 0.4, 0.0, 1.0)])
	plates.append([anchor, Vector2(back.x, lowest.y + FOOT * 0.5 + 6.0), int(line.count), facts.me, LOOK.PLATE_YOURS,
		clampf((time - 3.6) / 0.4, 0.0, 1.0)])


func _figure(anchor: Vector2, offset: Vector2, horse: bool, nation: String, alpha: float) -> void:
	var art := HORSE_ART if horse else LINE_ART
	var height := HORSE if horse else FOOT
	var size := Vector2(height * art.get_width() / art.get_height(), height)
	var rect := Rect2(offset - Vector2(size.x * 0.5, size.y * 0.55), size)
	_at(anchor)
	var foot := offset + Vector2(0, size.y * 0.42)
	_figures.draw_texture_rect(_puff, Rect2(foot - Vector2(24, 11), Vector2(48, 22)), false, Color(0, 0, 0, 0.6 * alpha))
	for edge: Vector2 in [Vector2(-1.5, 0), Vector2(1.5, 0), Vector2(0, -1.5), Vector2(0, 1.5)]:
		_figures.draw_texture_rect(art, Rect2(rect.position + edge, rect.size), false, Color(0, 0, 0, 0.4 * alpha))
	_figures.draw_texture_rect(art, rect, false, Color(1.3, 1.3, 1.3, alpha))
	var colour: Color = colours.get(nation, Color("b5a780"))
	_figures.draw_texture_rect(HORSE_COAT if horse else LINE_COAT, rect, false, Color(colour.lightened(0.25), alpha))


# A standard in the nation's own colour, flying above its men: the two sides read apart at a glance.
func _banner(anchor: Vector2, foot: Vector2, nation: String, alpha: float) -> void:
	if alpha <= 0.0:
		return
	_at(anchor)
	var colour: Color = colours.get(nation, Color("b5a780"))
	var top := foot + Vector2(0, -66)
	_figures.draw_line(foot, top, Color(0.1, 0.07, 0.03, alpha), 4.0, true)
	_figures.draw_line(foot, top, Color(0.85, 0.68, 0.34, alpha), 2.0, true)
	var cloth := PackedVector2Array([top])
	for step in range(1, 7):
		cloth.append(top + Vector2(step * 7.0, sin(time * 5.0 - step * 0.9) * step * 0.55))
	for step in range(6, -1, -1):
		cloth.append(top + Vector2(step * 7.0, 27.0 + sin(time * 5.0 - step * 0.9) * step * 0.55))
	_figures.draw_colored_polygon(cloth, Color(colour.lightened(0.05), alpha))
	cloth.append(top)
	_figures.draw_polyline(cloth, Color(1.0, 0.92, 0.7, alpha), 2.0, true)
	_figures.draw_circle(top, 3.0, Color(0.95, 0.8, 0.4, alpha))


func _plate(anchor: Vector2, offset: Vector2, count: int, nation: String, edge: Color, alpha: float) -> void:
	if alpha <= 0.0:
		return
	_at(anchor)
	var text := str(count)
	var width := _font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, 14).x
	var box := Rect2(offset - Vector2((width + 30.0) * 0.5, 0.0), Vector2(width + 30.0, 20.0))
	var style := StyleBoxFlat.new()
	style.bg_color = Color(LOOK.PLATE, alpha)
	style.set_corner_radius_all(4)
	style.border_color = Color(edge, alpha)
	style.border_width_bottom = 3
	_figures.draw_style_box(style, box)
	var colour: Color = colours.get(nation, Color("b5a780"))
	_figures.draw_rect(Rect2(box.position + Vector2(6, 4), Vector2(12, 10)), Color(colour, alpha))
	_figures.draw_string(_font, box.position + Vector2(23, 15), text, HORIZONTAL_ALIGNMENT_LEFT, -1, 14,
		Color(1, 1, 1, alpha))


func _cloud(anchor: Vector2, offset: Vector2, size: float, colour: Color) -> void:
	_at(anchor)
	_figures.draw_texture_rect(_puff, Rect2(offset - Vector2.ONE * size * 0.5, Vector2.ONE * size), false, colour)


func _guns() -> void:
	var line: Dictionary = facts.line
	var toward: Vector2 = line.toward
	var along := toward.orthogonal()
	if along.x < 0.0:
		along = -along
	for index in GUNS.size():
		var gun: Array = GUNS[index]
		var since: float = time - float(gun[0])
		if since < 0.0:
			continue
		since = fmod(since, GUN_REPEAT * 1.5)
		if since > 2.2:
			continue
		# They fire from the ground between the two sides.
		var muzzle := along * float(gun[1]) * 1.3 + toward * (-8.0 + float(gun[2])) + Vector2(0, -8)
		_at(line.at)
		if since < 0.16:
			_figures.draw_texture_rect(_puff, Rect2(muzzle - Vector2(44, 44), Vector2(88, 88)), false, Color(1.0, 0.62, 0.16, 0.95))
			_figures.draw_circle(muzzle, 13.0, Color(1.0, 0.82, 0.3, 0.95))
			_figures.draw_circle(muzzle, 6.0, Color(1.0, 0.97, 0.82))
		var grown := 62.0 + since * 52.0
		_cloud(line.at, muzzle + Vector2(since * 18.0, -since * 30.0), grown,
			Color(0.95, 0.94, 0.92, clampf(1.15 - since / 2.2, 0.0, 1.0) * 0.95))
