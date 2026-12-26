extends Node2D
## A gold star on each nation's capital while that nation still holds it (round 7b).
## Steady size on screen; it steps above or below a name or army badge, and is left out if all are taken.

const LOOK = preload("res://map/look.gd")
# Screen pixels from the capital's centre, tried in order.
const NUDGES: Array[Vector2] = [Vector2.ZERO, Vector2(-28, 0), Vector2(28, 0), Vector2(0, -26), Vector2(0, 40),
	Vector2(-28, -22), Vector2(28, -22)]

var _capitals: Array[Dictionary] = []  # {point, shape, slot}
var _zoom := 1.0
var _fit := 1.0
var texture: ImageTexture
var picker: RefCounted
var land: Node2D
var units: Node2D
var buildings: Node2D


func _init() -> void:
	texture = _make_texture()
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS


func _make_texture() -> ImageTexture:
	var image := Image.create(64, 64, false, Image.FORMAT_RGBA8)
	image.fill(Color(0, 0, 0, 0))
	var star := PackedVector2Array()
	for index in 10:
		var reach := 28.0 * (1.0 if index % 2 == 0 else 0.45)
		star.append(Vector2(32, 32) + Vector2.from_angle(TAU * index / 10.0 - PI / 2.0) * reach)
	for y in 64:
		for x in 64:
			var point := Vector2(x + 0.5, y + 0.5)
			if _near_outline(point, star, 2.0):
				image.set_pixel(x, y, LOOK.COUNTER_EDGE_DARK)
			elif Geometry2D.is_point_in_polygon(point, star):
				image.set_pixel(x, y, LOOK.STAR)
	image.generate_mipmaps()
	return ImageTexture.create_from_image(image)


func _near_outline(point: Vector2, star: PackedVector2Array, width: float) -> bool:
	for index in star.size():
		var a := star[index]
		var b := star[(index + 1) % star.size()]
		var ab := b - a
		var along := clampf((point - a).dot(ab) / ab.length_squared(), 0.0, 1.0)
		if point.distance_to(a + ab * along) <= width:
			return true
	return false


func setup(capitals: Dictionary, slots: Dictionary) -> void:
	_capitals.clear()
	for tag: String in capitals:
		var point := Vector2(capitals[tag][0], capitals[tag][1])
		var shape: int = picker.province_at(Vector2i(point))
		if shape > 0 and slots.has(tag):
			_capitals.append({"point": point, "shape": shape, "slot": int(slots[tag])})


func set_zoom(zoom: float, fit: float = 1.0) -> void:
	_zoom = maxf(zoom, 0.0001)
	_fit = maxf(fit, 0.0001)
	visible = _zoom >= _fit * LOOK.STARS_FROM
	queue_redraw()


## Where the stars go at this zoom, in screen pixels of the zoomed map.
func spots() -> Array[Vector2]:
	var taken: Array = []
	if units != null:
		taken = units.spots().map(func(spot: Dictionary) -> Rect2: return spot.rect)
	if land != null and land.labels_on:
		taken.append_array(land.placed_names().map(func(name: Dictionary) -> Rect2: return name.rect))
	if buildings != null and buildings.visible:
		taken.append_array(buildings.house_rects)
	var result: Array[Vector2] = []
	for capital: Dictionary in _capitals:
		if land != null and land.fill_owner[capital.shape - 1] != capital.slot:
			continue
		for nudge in NUDGES:
			var at: Vector2 = capital.point * _zoom + nudge
			var rect := Rect2(at - Vector2.ONE * LOOK.STAR_RADIUS, Vector2.ONE * LOOK.STAR_RADIUS * 2.0)
			if picker.province_at(Vector2i(at / _zoom)) == 0:
				continue
			if not taken.any(func(other: Rect2) -> bool: return other.intersects(rect)):
				result.append(at)
				break
	return result


func _draw() -> void:
	var side := LOOK.STAR_RADIUS * 2.0 * 32.0 / 28.0 / _zoom
	for at: Vector2 in spots():
		var rect := Rect2(at / _zoom - Vector2.ONE * side * 0.5, Vector2.ONE * side)
		draw_texture_rect(texture, rect, false)
