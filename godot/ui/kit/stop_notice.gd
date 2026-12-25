extends PanelContainer
## Why time stopped, with one tap to start it again (round 5d). This is only the look: the rules are in
## ui/time_stops.gd, so a banner or newspaper extra can replace this file.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const STOPS = preload("res://ui/time_stops.gd")
const WIDTH := 420.0

signal war_declared(war_id: String)  # a war has its own scene (ui/war/war_scene.gd), not a notice

var _stops: RefCounted = STOPS.new()
var _bar: Node  # the speed bar
var _rows: VBoxContainer
var _waiting: Array = []  # reasons the player has not answered yet


func build(bar: Node) -> void:
	name = "StopNotice"
	_bar = bar
	visible = false
	var body := PARTS.row(T.GAP)
	body.name = "Body"
	add_child(body)
	_rows = PARTS.column(4)
	_rows.name = "Reasons"
	body.add_child(_rows)
	var resume := PARTS.button(tr("UI_STOP_RESUME"), "Primary", "Resume")
	resume.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	resume.pressed.connect(_resume)
	body.add_child(resume)


## Looks at a new campaign view and stops the clock if a war or danger has just begun.
func watch(view: Dictionary) -> void:
	var found: Array = _stops.check(view, self)
	if found.is_empty():
		return
	_bar.call("stop")
	var has_scene := not war_declared.get_connections().is_empty()
	for reason: Dictionary in found.filter(func(row: Dictionary): return has_scene and row.has("war")):
		war_declared.emit(reason["war"])
		found.erase(reason)
	if found.is_empty():
		return
	_waiting.append_array(found)
	for child: Node in _rows.get_children():
		_rows.remove_child(child)
		child.queue_free()
	_rows.add_child(PARTS.label(tr("UI_STOP_HEAD"), "Muted", "Head"))
	for index in _waiting.size():
		var reason: Dictionary = _waiting[index]
		_rows.add_child(PARTS.label(reason["title"], "Figure", "Title%d" % index, true))
		_rows.add_child(PARTS.label(reason["detail"], "Small", "Detail%d" % index, true))


## Every frame: shown inside `area` while unanswered, hidden behind an open panel. It goes away when the
## player starts the clock, here or with the pause key.
func refresh(area: Rect2, panel_open: bool) -> void:
	var host := get_node_or_null("/root/CampaignHost")
	if not _waiting.is_empty() and not panel_open and host != null and _done_with(host.call("ClockState")):
		_waiting.clear()
	visible = not _waiting.is_empty() and not panel_open
	if not visible:
		return
	var width := minf(WIDTH, area.size.x)
	size = Vector2(width, 0.0)
	size = Vector2(width, get_combined_minimum_size().y)
	position = Vector2(area.position.x + floorf((area.size.x - width) / 2.0), area.end.y - size.y)


## Time is running again, or can never run again.
func _done_with(clock: Dictionary) -> bool:
	return not bool(clock.get("paused", true)) or bool(clock.get("failed", false)) \
		or not str(clock.get("ending", "")).is_empty()


func _resume() -> void:
	var host := get_node_or_null("/root/CampaignHost")
	if host != null:
		host.call("ClockResume")
	_waiting.clear()
	visible = false
	_bar.call("sync")
