extends Control
## Start-of-game help (round 9, option A of both pictures). Three guided steps light up the thing to tap,
## and each is finished by really doing it; time stands still while one waits. Later, small tips point at
## what they explain, once each. Progress is kept in guide.cfg, so "Show tips again" brings it all back.

const T = preload("res://ui/kit/tokens.gd")
const BUBBLE = preload("res://ui/kit/bubble.gd")
const BUILD_PAGE = preload("res://ui/build_places.gd")
const PREFERENCES := "user://guide.cfg"
const SECTION := "help"
const STEPS := 3
const GUIDE_MONTHS := 12  # a campaign older than this is not a first game
const BUILD_KINDS := ["rail", "school", "fort", "irr"]
## A tip that was on screen this long counts as seen even if its thing went away before "Got it".
const SEEN_SECONDS := 1.5

var tip_gap := 6.0  # seconds of quiet between two tips
var bubble: BUBBLE
var tip := ""  # the tip on screen
var step := -1  # the guided step on screen, 0..2

var _shell: Control
var _preferences := ConfigFile.new()
var _ring := Rect2()
var _dim := false
var _quiet := 0.0
var _shown_for := 0.0
var _checked_step := -1
var _kind_guided := false


func setup(shell: Control) -> void:
	_shell = shell
	name = "FirstSteps"
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	bubble = BUBBLE.new()
	bubble.visible = false
	bubble.pressed.connect(_on_button)
	add_child(bubble)
	reload()


## Read the saved progress again; the Guide page's "Show tips again" wipes it.
func reload() -> void:
	_preferences = ConfigFile.new()
	_preferences.load(PREFERENCES)
	tip = ""
	_checked_step = -1
	_kind_guided = false


## The shell reports every order the game accepted.
func order_done(order: Dictionary) -> void:
	var kind := str(order.get("kind", ""))
	if _current_step() == 0 and kind in ["rail", "building", "queue"]:
		_advance(0)
	elif _current_step() == 1 and kind in ["research", "researchQueue"]:
		_advance(1)


func guiding() -> bool:
	return step >= 0


func _process(delta: float) -> void:
	_update(delta)
	# The shade stops at an open sheet, which slides in, so it is drawn again each frame while it shows.
	if bubble.visible and _dim:
		queue_redraw()


## How far the shade reaches from the left: the whole screen, or up to an open sheet.
func shade_width() -> float:
	var sheet_left := _sheet_left()
	if sheet_left < 0.0:
		return size.x
	return clampf(sheet_left - global_position.x, 0.0, size.x)


## Where an open sheet starts on screen (the shade stops there), or -1 when no sheet is open.
func _sheet_left() -> float:
	if not is_instance_valid(_shell):
		return -1.0
	var sheet: Control = _shell.get_node_or_null("Sheet")
	if sheet == null or not sheet.visible:
		return -1.0
	return sheet.get_global_rect().position.x


func _update(delta: float) -> void:
	var host := get_node_or_null("/root/CampaignHost")
	var view: Dictionary = _shell._campaign_view
	step = -1
	# Only the real game screen: a shell that a test or a tool builds on the side has no first minutes.
	if host == null or view.is_empty() or get_tree().current_scene != _shell or _covered():
		_hide()
		return
	var wanted := _current_step()
	if wanted >= 0 and int(view.get("month", 0)) < GUIDE_MONTHS:
		if _already_done(wanted, host, view):
			_advance(wanted)
			return
		_guide(wanted, host)
		return
	_tips(delta, view)


## A decision card, the settings page and the parts sample sit over the game; help waits for them.
func _covered() -> bool:
	if _shell._has_pending_decision() and is_instance_valid(_shell._event_card) and _shell._event_card.visible:
		return true
	if is_instance_valid(_shell._sample) and _shell._sample.visible:
		return true
	return is_instance_valid(_shell._menu._settings_page)


func _current_step() -> int:
	if bool(_preferences.get_value(SECTION, "done", false)):
		return -1
	return int(_preferences.get_value(SECTION, "step", 0))


func _advance(from: int) -> void:
	_preferences.set_value(SECTION, "step", from + 1)
	if from + 1 >= STEPS:
		_finish()
	else:
		_preferences.save(PREFERENCES)


func _finish() -> void:
	_preferences.set_value(SECTION, "done", true)
	_preferences.save(PREFERENCES)
	_quiet = 0.0
	_hide()


## A step that cannot be done, or is done already, is passed over so that nobody is stuck on it.
func _already_done(wanted: int, host: Node, view: Dictionary) -> bool:
	match wanted:
		0:
			if _checked_step == 0:
				return false
			_checked_step = 0
			return _affordable_kind(host) == ""
		1:
			var nation: Dictionary = view.get("nation", {})
			var pick: Variant = (view.get("research", {}) as Dictionary).get("pick")
			return nation.get("res") != null or pick == null
		_:
			# Time may only be started by the player: it is paused for the two steps before.
			return not _shell.get_node("Sheet").visible and not bool(host.call("ClockState").get("paused", true))


func _affordable_kind(host: Node) -> String:
	for kind: String in BUILD_KINDS:
		var quotes: Dictionary = host.call("BuildQuotes", kind)
		var treasury := float(quotes.get("treasury", 0.0))
		for row: Dictionary in (quotes.get("rows", {}) as Dictionary).values():
			if not row.has("why") and float(row.get("cost", 0.0)) <= treasury:
				return kind
	return ""


func _guide(wanted: int, host: Node) -> void:
	step = wanted
	tip = ""
	# Time stands still while a step waits. The last step is the one that starts it.
	if wanted < 2 and not bool(host.call("ClockState").get("paused", true)):
		host.call("ClockPause")
		_shell.sync_clock_buttons()
	var found: Array = [_build_target.bind(host), _research_target, _time_target][wanted].call()
	var target: Rect2 = found[0]
	_ring = target
	_dim = bool(found[2]) and target.has_area()
	bubble.say(tr("FS_STEP") % [wanted + 1, STEPS, tr("FS_STEP_%d" % (wanted + 1))], tr(found[1]),
		tr("FS_SKIP"), tr("FS_COUNT") % [wanted + 1, STEPS])
	_show_bubble(target)


# Each target is [the thing to tap, what to say, dim the rest].
func _build_target(host: Node) -> Array:
	var page: Control = _shell._campaign_page
	var sheet: Control = _shell.get_node("Sheet")
	if not sheet.visible or _shell._group != "economy":
		return [_rect(_shell.get_node("Rail/Economy")), "FS_BUILD_OPEN", true]
	if not is_instance_valid(page) or page.get_script() != BUILD_PAGE:
		return [_named(sheet, "Tab_build"), "FS_BUILD_TAB", true]
	if page.chosen.is_empty() and not _kind_guided:
		_kind_guided = true
		var kind := _affordable_kind(host)
		if kind != "" and page.kind != kind:
			page.choose_kind(kind)
	if not page.chosen.is_empty():
		return [_named(sheet, "BuildAll"), "FS_BUILD_PAY", true]
	var tag := _price_tag()
	return [tag, "FS_BUILD_PICK" if tag.has_area() else "FS_BUILD_FIND", false]


func _research_target() -> Array:
	var sheet: Control = _shell.get_node("Sheet")
	if not sheet.visible or _shell._group != "reform":
		return [_rect(_shell.get_node("Rail/Reform")), "FS_STUDY_OPEN", true]
	var pick := _named(sheet, "Pick")
	if pick.has_area():
		return [pick, "FS_STUDY_PICK", true]
	return [_named(sheet, "Tab_research"), "FS_STUDY_TAB", true]


func _time_target() -> Array:
	var sheet: Control = _shell.get_node("Sheet")
	if sheet.visible:
		return [_rect(sheet.get_node("Body/Header/Close")), "FS_TIME_CLOSE", true]
	return [_named(_shell._speed_bar, "Speed1"), "FS_TIME_START", true]


func _rect(control: Control) -> Rect2:
	return control.get_global_rect() if control.is_visible_in_tree() else Rect2()


func _named(parent: Node, node_name: String) -> Rect2:
	var found := parent.find_child(node_name, true, false) as Control
	return _rect(found) if found != null else Rect2()


## A price tag the player can see: clear of the panel, the rail and the boxes along the top. The one
## nearest the middle of the open map, so the bubble has room beside it.
func _price_tag() -> Rect2:
	var map: Node = _shell._map
	if not is_instance_valid(map) or not map.get("price_tags"):
		return Rect2()
	var left: float = _shell.get_node("Rail").get_global_rect().end.x
	var right: float = _shell.get_node("Sheet").get_global_rect().position.x
	var top: float = _shell.get_node("TopStrip").get_global_rect().end.y + T.TOUCH
	var open := Rect2(left, top, right - left, size.y - top - T.EDGE)
	var best := Rect2()
	for group: Dictionary in map.price_tags.groups:
		var rect := _on_screen(map.price_tags.rect_of(group))
		if open.encloses(rect) and (not best.has_area()
				or rect.get_center().distance_to(open.get_center()) < best.get_center().distance_to(open.get_center())):
			best = rect
	return best


## From the map's own pixels to this screen's.
func _on_screen(rect: Rect2) -> Rect2:
	var frame := _shell.get_node("Map") as SubViewportContainer
	var inside := Vector2((frame.get_node("Viewport") as SubViewport).size)
	if inside.x <= 0.0 or inside.y <= 0.0:
		return rect
	var scale_by := frame.size / inside
	return Rect2(frame.global_position + rect.position * scale_by, rect.size * scale_by)


## The first tip whose thing is on screen and that has not been shown before.
func _tips(delta: float, view: Dictionary) -> void:
	_dim = false
	# A tip waits while the war or danger notice is up: one thing to read at a time.
	if _shell._stop_notice.visible or _shell._war.active() or bool(_preferences.get_value("tips", "all", false)):
		_hide()
		return
	if tip != "":
		var now := _tip_target(tip, view)
		if now.has_area():
			_shown_for += delta
			_ring = Rect2()
			_show_bubble(now)
		else:
			if _shown_for >= SEEN_SECONDS:
				_seen(tip)
			_hide()
			tip = ""
		return
	_hide()
	_quiet += delta
	if _quiet < tip_gap:
		return
	for id: String in ["paused", "front", "menu", "army", "flag"]:
		if bool(_preferences.get_value(SECTION, "tip_" + id, false)):
			continue
		var target := _tip_target(id, view)
		if target.has_area():
			tip = id
			_shown_for = 0.0
			bubble.say(tr("FS_TIP_" + id.to_upper()), tr("FS_TIP_%s_BODY" % id.to_upper()), tr("FS_GOT_IT"))
			_show_bubble(target)
			return


func _tip_target(id: String, view: Dictionary) -> Rect2:
	var sheet: Control = _shell.get_node("Sheet")
	match id:
		"paused":
			return _rect(_shell._speed_bar.tag) if sheet.visible else Rect2()
		"front":
			if not sheet.visible or _shell._group != "army":
				return Rect2()
			var page: Control = _shell._campaign_page
			var details := page.find_child("Details", true, false) if is_instance_valid(page) else null
			if details != null:
				for card: Node in details.get_children():
					if String(card.name).begins_with("Front_"):
						return _rect(card as Control).intersection(_rect(sheet.get_node("Body/Scroll")))
			return Rect2()
		_:
			if sheet.visible:
				return Rect2()
	match id:
		"menu":
			return _rect(_shell.get_node("TopRight/Menu")) if _shell._unread.total > 0 else Rect2()
		"army":
			return _own_army(str(view.get("country", "")))
		"flag":
			return _rect(_shell.get_node("TopStrip/Gauges/Flag"))
	return Rect2()


func _own_army(player: String) -> Rect2:
	var map: Node = _shell._map
	if not is_instance_valid(map) or not map.get("units"):
		return Rect2()
	var open := Rect2(Vector2.ZERO, size)
	var keep_out := [_shell.get_node("Rail"), _shell.get_node("TopStrip"), _shell.get_node("TopRight"),
		_shell._speed_bar]
	for spot: Dictionary in map.units.spots():
		if spot.badge.owner != player or spot.badge.naval:
			continue
		var local: Rect2 = spot.rect
		var rect := _on_screen(Rect2(map.map_rect.position + local.position, local.size))
		if open.encloses(rect) and not keep_out.any(func(box: Control): return box.get_global_rect().intersects(rect)):
			return rect
	return Rect2()


func _show_bubble(target: Rect2) -> void:
	bubble.visible = true
	if target.has_area():
		var clear_of := [_shell.get_node("Sheet"), _shell.get_node("TopStrip"), _shell._speed_bar] \
			.filter(func(box: Control): return box.is_visible_in_tree()) \
			.map(func(box: Control): return box.get_global_rect())
		bubble.point_at(target.grow(4.0), size, clear_of)
	else:  # nothing to point at: the foot of the screen, clear of the rail
		bubble.target = Rect2()
		bubble.size = bubble.get_combined_minimum_size()
		bubble.position = Vector2(_shell.get_node("Rail").get_global_rect().end.x + T.GAP, size.y - bubble.size.y - T.EDGE)
		bubble.queue_redraw()


func _hide() -> void:
	bubble.visible = false
	_ring = Rect2()
	_dim = false


func _seen(id: String) -> void:
	_preferences.set_value(SECTION, "tip_" + id, true)
	_preferences.save(PREFERENCES)
	_quiet = 0.0


## "Skip the guide" during the steps, "Got it" on a tip.
func _on_button() -> void:
	if guiding():
		_finish()
		step = -1
	elif tip != "":
		_seen(tip)
		tip = ""
		_hide()
	queue_redraw()


## Darkens the map but the thing to tap and rings it in gold. Taps still pass through.
## An open sheet stays at full strength: the shade stops at its left edge.
func _draw() -> void:
	if not _ring.has_area() or not bubble.visible:
		return
	var hole := _ring.grow(4.0)
	if _dim:
		var shade := T.GUIDE_SHADE
		var width := shade_width()
		draw_rect(Rect2(0, 0, width, maxf(0, hole.position.y)), shade)
		draw_rect(Rect2(0, hole.end.y, width, maxf(0, size.y - hole.end.y)), shade)
		draw_rect(Rect2(0, hole.position.y, maxf(0, hole.position.x), hole.size.y), shade)
		draw_rect(Rect2(hole.end.x, hole.position.y, maxf(0, width - hole.end.x), hole.size.y), shade)
	var glow := StyleBoxFlat.new()
	glow.draw_center = false
	glow.border_color = T.GUIDE_RING
	glow.set_border_width_all(4)
	glow.set_corner_radius_all(T.RADIUS_PANEL)
	glow.shadow_color = Color(T.ACC, 0.55)
	glow.shadow_size = 8
	draw_style_box(glow, hole)
