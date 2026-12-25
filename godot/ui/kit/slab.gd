extends StyleBox
## The owner's "heavy slab, glossy enamel" shape (23 Dec 2026): a vertical gloss gradient on a solid
## underside, a dark rim, a 1px inner highlight and a soft shadow. Pressed, the face drops onto its
## underside and is shaded from above. All values come from tokens.gd.

const T = preload("res://ui/kit/tokens.gd")
const CORNER_STEPS := 5

# Exported so duplicate() keeps them.
@export var stops: Array = T.PANEL_STOPS  # [[offset 0..1, Color], ...]
@export var under := T.PANEL_UNDER
@export var radius := T.RADIUS_PANEL
@export var depth := T.PANEL_DEPTH
@export var sunk := 0  # how far a pressed face has dropped
@export var alpha := 1.0


func _draw(item: RID, rect: Rect2) -> void:
	var face := Rect2(rect.position + Vector2(0, sunk), rect.size)
	if sunk == 0:
		var base := StyleBoxFlat.new()
		base.bg_color = Color(under, alpha)
		base.set_corner_radius_all(radius)
		base.shadow_color = Color(T.SHADOW, T.SHADOW.a * alpha)
		base.shadow_size = T.SHADOW_SIZE
		base.shadow_offset = Vector2(0, T.SHADOW_DROP)
		base.draw(item, Rect2(rect.position + Vector2(0, depth), rect.size))
	_gradient(item, face)
	_rim(item, face, Color(T.RIM, alpha))
	_rim(item, face.grow(-1.0), Color(T.GLOSS, T.GLOSS.a * alpha))
	if sunk > 0:
		for step in T.INSET_DEPTH:
			var shade := Color(0, 0, 0, T.INSET_ALPHA * (1.0 - float(step) / T.INSET_DEPTH))
			RenderingServer.canvas_item_add_rect(item, Rect2(face.position + Vector2(radius * 0.5, 1 + step),
				Vector2(face.size.x - radius, 1)), shade)


func _rim(item: RID, rect: Rect2, colour: Color) -> void:
	var line := StyleBoxFlat.new()
	line.draw_center = false
	line.set_border_width_all(1)
	line.border_color = colour
	line.set_corner_radius_all(radius)
	line.draw(item, rect)


## The rounded face, cut into one band per pair of stops so each band blends exactly.
func _gradient(item: RID, rect: Rect2) -> void:
	var outline := _outline(rect)
	for index in stops.size() - 1:
		var top: float = rect.position.y + rect.size.y * stops[index][0]
		var bottom: float = rect.position.y + rect.size.y * stops[index + 1][0]
		var band := PackedVector2Array([Vector2(rect.position.x - 1, top), Vector2(rect.end.x + 1, top),
			Vector2(rect.end.x + 1, bottom), Vector2(rect.position.x - 1, bottom)])
		for polygon: PackedVector2Array in Geometry2D.intersect_polygons(outline, band):
			var colours := PackedColorArray()
			for point in polygon:
				var share := clampf((point.y - top) / maxf(bottom - top, 0.001), 0.0, 1.0)
				var colour: Color = (stops[index][1] as Color).lerp(stops[index + 1][1], share)
				colour.a *= alpha
				colours.append(colour)
			RenderingServer.canvas_item_add_polygon(item, polygon, colours)


func _outline(rect: Rect2) -> PackedVector2Array:
	var r := minf(radius, minf(rect.size.x, rect.size.y) / 2.0 - 0.5)
	var points := PackedVector2Array()
	var corners := [
		[Vector2(rect.end.x - r, rect.position.y + r), -PI / 2.0], [Vector2(rect.end.x - r, rect.end.y - r), 0.0],
		[Vector2(rect.position.x + r, rect.end.y - r), PI / 2.0], [Vector2(rect.position.x + r, rect.position.y + r), PI],
	]
	for corner: Array in corners:
		for step in CORNER_STEPS + 1:
			var angle: float = corner[1] + PI / 2.0 * step / CORNER_STEPS
			points.append(corner[0] + Vector2(cos(angle), sin(angle)) * r)
	return points
