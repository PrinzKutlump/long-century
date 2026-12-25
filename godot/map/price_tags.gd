extends Node2D
## Price tags over the map for "Build in many places" (B620). Drawn in screen pixels at a steady size.
## It takes no input itself: the map asks it about a tap, so a drag or pinch that starts on a tag still
## moves the map. Tags that would touch merge into one "3 places" tag; tapping that one zooms in.

const T = preload("res://ui/kit/tokens.gd")
const TAG_H := 32.0
const MIN_W := 58.0
const PAD_X := 14.0
const OPEN_UP := 1.8  # the most the map zooms by itself when the page opens

var map: Node
var on_pick := Callable()  # (province id)
var items: Array = []  # {id, anchor (map pixels), text, chosen}
var groups: Array = []  # {members: Array of items, anchor, text, gold}
var _font: Font
var _seen_zoom := 0.0
var _seen_at := Vector2.INF


func _ready() -> void:
	_font = load(T.BOLD_FONT)
	set_process(false)


func show_tags(list: Array, pick: Callable) -> void:
	items = list.duplicate()
	items.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return str(a.id) < str(b.id))
	on_pick = pick
	_regroup()
	set_process(not items.is_empty())
	queue_redraw()


func clear() -> void:
	show_tags([], Callable())


func _process(_delta: float) -> void:
	if map.zoom != _seen_zoom:
		_regroup()
		queue_redraw()
	elif map.map_rect.position != _seen_at:
		_seen_at = map.map_rect.position
		queue_redraw()


func screen_of(anchor: Vector2) -> Vector2:
	return map.map_rect.position + anchor * map.zoom


## The tap target of a tag: at least 48 high and as wide as its pill.
func rect_of(group: Dictionary) -> Rect2:
	var size := Vector2(_width(group.text), T.TOUCH)
	return Rect2(screen_of(group.anchor) - size * 0.5, size)


func group_at(point: Vector2) -> Dictionary:
	for group: Dictionary in groups:
		if rect_of(group).has_point(point):
			return group
	return {}


func covers(point: Vector2) -> bool:
	return not group_at(point).is_empty()


func take_tap(point: Vector2) -> bool:
	var group := group_at(point)
	if group.is_empty():
		return false
	var members: Array = group.members
	if members.size() == 1:
		on_pick.call(str(members[0].id))
	elif map.zoom >= map.fit_scale * map.MAX_ZOOM * 0.999:
		# Cannot zoom further apart: choose the next one that is not chosen yet.
		var next: Dictionary = members[0]
		for member: Dictionary in members:
			if not member.chosen:
				next = member
				break
		on_pick.call(str(next.id))
	else:
		_zoom_into(members)
	return true


## When the page opens on crowded tags, move in a little on the crowded ones (the view follows the page).
func open_up() -> void:
	var crowded: Array = []
	for group: Dictionary in groups:
		if group.members.size() > 1:
			crowded.append_array(group.members)
	if not crowded.is_empty():
		_zoom_into(crowded, OPEN_UP)


func _zoom_into(members: Array, most := 4.0) -> void:
	var centre := Vector2.ZERO
	var needed := 0.0
	for a: Dictionary in members:
		centre += a.anchor
		for b: Dictionary in members:
			if a.id == b.id:
				continue
			var apart: Vector2 = (a.anchor - b.anchor).abs()
			needed = maxf(needed, minf(_width(a.text) / maxf(apart.x, 0.01), T.TOUCH / maxf(apart.y, 0.01)))
	var scale_to := clampf(needed * 1.05, map.zoom * 1.6, map.zoom * most)
	map.focus(centre / members.size(), scale_to)


func _width(text: String) -> float:
	return maxf(MIN_W, _font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, T.SIZE_BODY).x + PAD_X * 2.0)


# A tag that would touch another first steps aside, if it stays on its own province's land. Failing
# that it merges with the one it touches, so no two tap targets ever overlap.
func _regroup() -> void:
	groups.clear()
	if map == null:
		return
	_seen_zoom = map.zoom
	_seen_at = map.map_rect.position
	for item: Dictionary in items:
		var width := _width(item.text)
		var home := _touching(item.anchor, width)
		if not home.is_empty():
			for nudge: Vector2 in [Vector2(0, -T.TOUCH), Vector2(0, T.TOUCH), Vector2(-width, 0), Vector2(width, 0)]:
				var spot: Vector2 = item.anchor + nudge / map.zoom
				if _touching(spot, width).is_empty() and _on_own_land(str(item.id), spot):
					groups.append({"members": [item], "anchor": spot, "text": item.text, "gold": item.chosen})
					home = {}
					break
			if home.is_empty():
				continue
			_join(home, item)
			continue
		groups.append({"members": [item], "anchor": item.anchor, "text": item.text, "gold": item.chosen})


func _touching(anchor: Vector2, width: float) -> Dictionary:
	for group: Dictionary in groups:
		var apart: Vector2 = (anchor - group.anchor).abs() * map.zoom
		if apart.x < (width + _width(group.text)) * 0.5 and apart.y < T.TOUCH - 0.5:
			return group
	return {}


func _on_own_land(id: String, spot: Vector2) -> bool:
	return map.sim_province_at(map.picker.province_at(Vector2i(spot))) == id


func _join(home: Dictionary, item: Dictionary) -> void:
	home.members.append(item)
	var picked: int = home.members.filter(func(member): return member.chosen).size()
	home.gold = picked > 0
	home.text = tr("PLACES_CLUSTER") % home.members.size() if picked == 0 else \
		tr("PLACES_CLUSTER_CHOSEN") % [picked, home.members.size()]


func _draw() -> void:
	var screen := Rect2(Vector2.ZERO, get_viewport_rect().size)
	for group: Dictionary in groups:
		var target := rect_of(group)
		if not screen.intersects(target):
			continue
		var pill := Rect2(target.position + Vector2(0, (T.TOUCH - TAG_H) * 0.5), Vector2(target.size.x, TAG_H))
		var style := StyleBoxFlat.new()
		style.bg_color = T.ACC if group.gold else Color("1c2740")
		style.border_color = Color("fff0c0") if group.gold else Color("8fa3c4")
		style.set_border_width_all(2)
		style.set_corner_radius_all(int(TAG_H / 2.0))
		style.shadow_color = T.SHADOW
		style.shadow_size = 4
		style.shadow_offset = Vector2(0, 3)
		draw_style_box(style, pill)
		draw_string(_font, Vector2(pill.position.x, pill.position.y + 21), group.text, HORIZONTAL_ALIGNMENT_CENTER,
			pill.size.x, T.SIZE_BODY, T.ACC_INK if group.gold else T.INK)
