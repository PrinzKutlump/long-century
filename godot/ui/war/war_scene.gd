extends Control
## War arrival (round 10): when a war is declared on the player the clock is already stopped; the camera
## flies to the frontier, the map plays the war (map/war_layer.gd), recorded drums and guns sound, and a low
## bar gives the war's name, the numbers, "Offer terms" and "Send armies".

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const SLAB = preload("res://ui/kit/slab.gd")
const FACTS = preload("res://ui/war/war_facts.gd")
const LAYER = preload("res://map/war_layer.gd")
const ALERTS = preload("res://ui/nation_alerts.gd")
const DRUMS = preload("res://audio/war/drums.ogg")
const CANNON = preload("res://audio/war/cannon.ogg")
const BOOM = preload("res://audio/war/boom.ogg")
# seconds into the scene, stream, volume in dB
const SOUNDS := [[0.0, DRUMS, -4.0], [3.8, CANNON, 0.0], [5.1, CANNON, -3.0], [5.7, BOOM, -4.0], [6.9, CANNON, -3.0]]
const FLY_FROM := 0.3
const FLY_SECONDS := 2.0
const BAR_AT := 2.2
const BAR_WIDTH := 660.0

var time := 0.0
var facts: Dictionary = {}
var layer: Node2D
var _shell: Control
var _queue: Array[String] = []
var _bar: PanelContainer
var _title: Label
var _words: Label
var _buttons: HBoxContainer
var _step := "call"  # call, offer, answer
var _answer := ""
var _answer_ok := false
var _sounds: Array = []
var _players: Array[AudioStreamPlayer] = []
var _from_point := Vector2.ZERO
var _from_zoom := 1.0
var _flying := false


func attach(shell: Control) -> void:
	name = "WarScene"
	_shell = shell
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	set_anchors_preset(Control.PRESET_FULL_RECT)
	visible = false
	shell.add_child(self)
	_bar = PanelContainer.new()
	_bar.name = "Bar"
	var style := StyleBoxFlat.new()
	style.bg_color = Color("1d0f12ee")
	style.set_corner_radius_all(T.RADIUS_PANEL)
	style.set_border_width_all(2)
	style.border_color = Color("a8823f")
	style.shadow_color = T.SHADOW
	style.shadow_size = T.SHADOW_SIZE
	style.set_content_margin_all(T.PAD)
	style.content_margin_left = 16
	_bar.add_theme_stylebox_override("panel", style)
	add_child(_bar)
	var body := PARTS.row(T.GAP)
	_bar.add_child(body)
	var text := PARTS.column(2)
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	body.add_child(text)
	_title = PARTS.label("", "Title", "WarName", true)
	_title.add_theme_color_override("font_color", Color("ff9d8c"))
	_title.add_theme_font_size_override("font_size", T.SIZE_FIGURE)
	text.add_child(_title)
	_words = PARTS.label("", "Small", "Numbers", true)
	_words.add_theme_color_override("font_color", T.INK)
	text.add_child(_words)
	_buttons = PARTS.row(T.GAP)
	_buttons.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	body.add_child(_buttons)


func active() -> bool:
	return visible


## A war has just been declared on us; the scene starts as soon as nothing else is in front of the map.
func declare(war_id: String) -> void:
	_shell._pending_cues.erase("drum")  # the recorded drums replace the short synth one
	if not war_id in _queue and facts.get("war", "") != war_id:
		_queue.append(war_id)


## Every frame from the shell; `blocked` is true while a panel or a decision card is up.
func refresh(blocked: bool) -> void:
	if visible:
		if _war_gone():
			finish()
		elif is_instance_valid(_shell._decision_button):
			_shell._decision_button.visible = false
		return
	if blocked or _queue.is_empty() or not is_instance_valid(_shell._map):
		return
	var found: Dictionary = FACTS.gather(_shell._campaign_view, _queue.pop_front(), _shell._map)
	if not found.is_empty():
		_start(found)


func _war_gone() -> bool:
	var view: Dictionary = _shell._campaign_view
	if str(view.get("country", "")) != facts.get("me", ""):
		return true
	return _step != "answer" and not facts.war in (view.get("nation", {}) as Dictionary).get("war", [])


func _start(found: Dictionary) -> void:
	facts = found
	time = 0.0
	_step = "call"
	visible = true
	_bar.position.y = size.y
	var map: Node = _shell._map
	layer = LAYER.new()
	layer.setup(map, facts)
	map.map_rect.add_child(layer)
	map.units.visible = false
	map.stars.visible = false
	map.land._names_layer.visible = false  # province names would crowd the front
	_from_zoom = map.zoom
	_from_point = (map._visible_centre() - map.map_rect.position) / map.zoom
	_flying = true
	_sounds = SOUNDS.duplicate()
	_cover_hud(true)
	_fill()
	_process(0.0)


## Ends the scene and gives the screen back. The clock stays stopped until the player starts it.
func finish() -> void:
	if not visible:
		return
	visible = false
	facts = {}
	_sounds.clear()
	for player in _players:
		player.queue_free()
	_players.clear()
	if is_instance_valid(layer):
		layer.queue_free()
	layer = null
	if is_instance_valid(_shell._map):
		_shell._map.units.visible = true
		_shell._map.stars.visible = true
		_shell._map.land._names_layer.visible = true
	_cover_hud(false)
	_shell._set_decision_button(_shell._has_pending_decision() and _shell._decision_set_aside)


# The mock-up gives the whole screen to the map: the top box, rail and buttons step aside.
func _cover_hud(covered: bool) -> void:
	var bar: Control = _shell._speed_bar
	for part: Control in [_shell.get_node("TopStrip"), _shell.get_node("Rail"), _shell.get_node("TopRight"), bar]:
		part.visible = not covered
	if covered:
		bar.tag.visible = false
		if is_instance_valid(_shell._decision_button):
			_shell._decision_button.visible = false
	else:
		bar.sync()
		_shell._layout()


func _process(delta: float) -> void:
	if not visible:
		return
	time += delta
	_fly()
	if is_instance_valid(layer):
		layer.time = time
	while not _sounds.is_empty() and time >= _sounds[0][0]:
		var row: Array = _sounds.pop_front()
		_play(row[1], row[2])
	var width := minf(BAR_WIDTH, size.x - 4.0 * T.EDGE)
	_bar.size = Vector2(width, 0.0)
	_bar.size = Vector2(width, _bar.get_combined_minimum_size().y)
	var up := 1.0 - pow(1.0 - clampf((time - BAR_AT) / 0.45, 0.0, 1.0), 3.0)
	_bar.modulate.a = 1.0 if time >= BAR_AT else 0.0  # hidden this way, so its height is already right
	_bar.position = Vector2(floorf((size.x - width) * 0.5),
		size.y - _shell._safe_margins()["bottom"] - (_bar.size.y + 2.0 * T.EDGE) * up)


# The camera glides to the front; a finger on the map takes it over at once.
func _fly() -> void:
	var map: Node = _shell._map
	if not _flying or time < FLY_FROM:
		return
	if not map.touches.is_empty() or map.mouse_down:
		_flying = false
		return
	var screen: Vector2 = map.get_viewport_rect().size
	var focus: Rect2 = facts.focus
	var zoom: float = facts.zoom
	var raw := clampf((time - FLY_FROM) / FLY_SECONDS, 0.0, 1.0)
	var eased := raw * raw * (3.0 - 2.0 * raw)
	var now := _from_zoom * pow(zoom / _from_zoom, eased)
	# The bar takes the foot of the screen, so the front sits a little above the middle.
	var goal := focus.get_center() + Vector2(0, screen.y * 0.08) / zoom
	map.focus(_from_point.lerp(goal, eased), now)
	_flying = raw < 1.0


func _play(stream: AudioStream, volume: float) -> void:
	var level: float = _shell._audio.level
	if level <= 0.0:
		return
	var player := AudioStreamPlayer.new()
	player.stream = stream
	player.volume_db = volume + linear_to_db(clampf(level * 1.6, 0.0, 1.0))
	add_child(player)
	_players.append(player)
	player.play()


func _name(tag: String) -> String:
	return ALERTS._name(_shell._campaign_view, tag)


func _fill() -> void:
	if not visible:
		return
	var enemy := _name(facts.enemy)
	if _step == "answer":
		_title.text = tr("WAR_ACCEPTED" if _answer_ok else "WAR_REFUSED")
	else:
		_title.text = tr("WAR_NAME") % enemy if facts.others == 0 else tr("WAR_NAME_MANY") % [enemy, facts.others]
	var words := ""
	match _step:
		"offer":
			words = tr("WAR_OFFER_WHY")
		"answer":
			words = _answer
		_:
			words = tr("WAR_NUMBERS_ONE" if facts.enemy_total == 1 else "WAR_NUMBERS") % [enemy, facts.enemy_total]
			words += " " + (tr("WAR_OURS_FRONT") % facts.our_front if facts.land_border
				else tr("WAR_OURS_SEA") % facts.our_total)
	if _step == "answer":
		_words.add_theme_font_size_override("font_size", T.SIZE_BODY + 2)
		_words.add_theme_font_override("font", load(T.MEDIUM_FONT))
		_words.add_theme_color_override("font_color", T.GOOD if _answer_ok else T.BAD)
	else:
		_words.remove_theme_font_size_override("font_size")
		_words.remove_theme_font_override("font")
		_words.add_theme_color_override("font_color", T.INK)
	_words.text = words
	for child: Node in _buttons.get_children():
		_buttons.remove_child(child)
		child.queue_free()
	match _step:
		"call":
			if facts.lead:  # only the leader of a side may make peace
				_key("OfferTerms", "WAR_OFFER", "", _show_step.bind("offer"))
			_key("SendArmies", "WAR_SEND", "Primary", _send_armies)
			_key("Later", "WAR_LATER", "", finish)
		"offer":
			_key("Back", "WAR_BACK", "", _show_step.bind("call"))
			_key("Offer", "WAR_OFFER_NOW", "Primary", _offer)
		_:
			_key("Done", "WAR_DONE", "Primary", finish)


func _key(node_name: String, words: String, variant: String, action: Callable) -> void:
	var button := PARTS.button(tr(words), variant, node_name)
	button.pressed.connect(action)
	_buttons.add_child(button)


func _show_step(step: String) -> void:
	_step = step
	_fill.call_deferred()  # not while the pressed button is still handling the finger


func _send_armies() -> void:
	finish()
	_shell.open_campaign_page("mil")


func _offer() -> void:
	_step = "answer"  # set first: a signed peace removes the war from the view
	var result: Dictionary = _shell._issue_order({"kind": "diplomacy", "action": "peace", "war": facts.war,
		"offer": "white"})
	_shell._pages._hide_order_notice()
	_answer_ok = bool(result.get("ok", false))
	_answer = str(result.get("txt", result.get("why", "")))
	_fill.call_deferred()
