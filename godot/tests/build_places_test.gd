extends SceneTree

## B620: "Build in many places" with real touch events on the live map: tags pick provinces, drags and
## pinches that start on a tag only move the map, crowded tags merge, and one Build places the orders.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")

var _failures: Array[String] = []
var _shell: Control
var _map: Node
var _host: Node


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func(): quit(1))  # watchdog: a script error must not hang CI
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_host = root.get_node("CampaignHost")
	_host.call("StartNewGame", 7, "OTT")
	root.size = Vector2i(915, 412)
	_shell = SHELL.instantiate()
	root.add_child(_shell)
	_shell.set_process(false)
	await _frames(2)
	_shell.call("set_campaign_view", _host.call("GetCampaignView"))
	_map = _shell.get("_map")
	await _frames(2)

	await _tap((_shell.get_node("Rail").find_child("*conomy*", true, false) as Control).get_global_rect().get_center())
	var page: Control = _shell.get("_campaign_page")
	_expect(page != null and page.name == "BuildPlaces", "the Economy button did not open Build in many places")
	if _failures.size() > 0:
		return _finish()
	await create_timer(0.4).timeout  # the panel slides in
	# The page above was opened by a real InputEventScreenTouch (_tap).
	_check_quote_calls()
	var tags = _map.price_tags
	var build := (_shell.get_node("Sheet") as Control).find_child("BuildAll", true, false) as Button
	_expect(build.disabled, "Build is on with nothing chosen")
	_expect(not tags.groups.is_empty(), "no price tags are on the map")
	_check_targets(tags)

	# A tap on a single tag chooses it; a second tap drops it.
	var group := await _single_tag(tags)
	var id := str(group.members[0].id)
	var at: Vector2 = tags.rect_of(group).get_center()
	await _tap(at)
	_expect(page.chosen == [id], "a tap on a tag chose %s, not %s" % [page.chosen, id])
	await _tap(tags.rect_of(tags.group_at(at)).get_center())
	_expect(page.chosen.is_empty(), "a second tap did not drop the province")

	# A drag that starts on a tag pans the map and chooses nothing.
	var before: Vector2 = _map.map_rect.position
	await _drag(at, at + Vector2(-90, 30))
	_expect(_map.map_rect.position.distance_to(before) > 40.0, "a drag from a tag did not move the map")
	_expect(page.chosen.is_empty(), "a drag chose a province")

	# Two fingers pinch the map out: tags merge and stay tappable; nothing is chosen.
	var zoom: float = _map.zoom
	var places := _count(tags)
	await _pinch(Vector2(330, 220), 130.0, 30.0)
	_expect(_map.zoom < zoom * 0.5, "a pinch did not zoom the map out")
	_expect(page.chosen.is_empty(), "a pinch chose a province")
	_expect(_count(tags) == places and tags.groups.size() < places,
		"zoomed out, %d places still show %d tags" % [places, tags.groups.size()])
	_check_targets(tags)
	var cluster: Dictionary = {}
	for entry: Dictionary in tags.groups:
		if entry.members.size() > 1 and _clear_of_chrome(tags.rect_of(entry).get_center()):
			cluster = entry
			break
	_expect(not cluster.is_empty(), "no merged tag to tap")
	if not cluster.is_empty():
		zoom = _map.zoom
		await _tap(tags.rect_of(cluster).get_center())
		_expect(_map.zoom > zoom * 1.4, "tapping a merged tag did not zoom in")
		_expect(page.chosen.is_empty(), "tapping a merged tag chose a province")
	await _pinch(Vector2(330, 220), 40.0, 120.0)

	# Choose two, then a long press on a tag must not reopen the page and lose them.
	for index in 2:
		group = await _single_tag(tags, page.chosen)
		await _tap(tags.rect_of(group).get_center())
	_expect(page.chosen.size() == 2, "could not choose two provinces: %s" % [page.chosen])
	group = await _single_tag(tags, page.chosen)
	await _hold(tags.rect_of(group).get_center())
	_expect(_shell.get("_campaign_page") == page and page.chosen.size() == 3, "a long press on a tag lost the choice")
	_expect("3" in build.text and "£" in build.text, "Build says %s" % build.text)

	var was := JSON.stringify(_host.call("GetCampaignView").construction)
	await _tap(build.get_global_rect().get_center())
	await _frames(3)
	_expect(JSON.stringify(_host.call("GetCampaignView").construction) != was, "Build placed no order")
	_expect(page.chosen.is_empty(), "the choice stayed after Build")

	# Clear, then closing the panel takes the tags away.
	group = await _single_tag(tags)
	await _tap(tags.rect_of(group).get_center())
	var clear := (_shell.get_node("Sheet") as Control).find_child("Clear", true, false) as Button
	await _tap(clear.get_global_rect().get_center())
	_expect(page.chosen.is_empty(), "Clear did not undo the choice")
	# Only farm works show a money figure, named as crops; other buildings show no pound value.
	for kind: String in ["irr", "school"]:
		page.choose_kind(kind)
		var open: Array = page._open_places()
		_expect(not open.is_empty(), "nowhere can take " + kind)
		if open.is_empty():
			continue
		page.toggle_province(str(open[0]))
		var tile: Node = (_shell.get_node("Sheet") as Control).find_child("Worth", true, false)
		var heading: String = (tile.find_child("Name", true, false) as Label).text
		var figure: String = (tile.find_child("Figure", true, false) as Label).text
		if kind == "irr":
			_expect(heading == "Crops" and "£" in figure, "farm works show %s %s" % [heading, figure])
		else:
			_expect(figure == "—", "a school shows %s as money" % figure)
	page.clear_choice()
	await _tap((_shell.get_node("Sheet/Body/Header/Close") as Control).get_global_rect().get_center())
	_expect(tags.groups.is_empty(), "tags stayed after the panel closed")
	_finish()


func _count(tags) -> int:
	var total := 0
	for group: Dictionary in tags.groups:
		total += group.members.size()
	return total


# O4: the host calls behind the build page: the kind list, a factory's effect and price, a great work's price.
func _check_quote_calls() -> void:
	var kinds: Dictionary = _host.call("QuoteKinds")
	_expect(kinds.buildings[0] == "rail", "QuoteKinds puts %s first, not rail" % [kinds.buildings[0]])
	var clothes: Dictionary = _host.call("FactoryQuotes", "clothes")
	_expect(clothes.effect == "Makes clothes from fabric.", "the clothes effect is %s" % [clothes.effect])
	_expect(_host.call("FactoryQuotes", "nope").is_empty(), "an unknown factory good was not refused")
	var works: Dictionary = _host.call("GreatWorkQuotes")
	_expect(works.rows.univ.cost == 50000, "the university costs %s" % [works.rows.univ.cost])


func _check_targets(tags) -> void:
	for i in tags.groups.size():
		var a: Rect2 = tags.rect_of(tags.groups[i])
		_expect(a.size.x >= 48.0 and a.size.y >= 48.0, "a tag is only %s" % a.size)
		for j in range(i + 1, tags.groups.size()):
			var b: Rect2 = tags.rect_of(tags.groups[j])
			_expect(not a.has_point(b.get_center()), "one tag hides another")


# The open part of the map: right of the rail, left of the panel, under the top box.
func _clear_of_chrome(point: Vector2) -> bool:
	return Rect2(115, 80, 430, 300).has_point(point)


# A tag for one province in the open part of the map, zooming or panning to find one.
func _single_tag(tags, taken: Array = []) -> Dictionary:
	for attempt in 8:
		for group: Dictionary in tags.groups:
			if group.members.size() == 1 and not str(group.members[0].id) in taken \
					and _clear_of_chrome(tags.rect_of(group).get_center()):
				return group
		for item: Dictionary in tags.items:
			if not str(item.id) in taken:
				_map.focus(item.anchor, _map.fit_scale * (7.0 + 2.0 * attempt))
				break
		await _frames(2)
	_expect(false, "no single tag found")
	return tags.groups[0]


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _touch(position: Vector2, pressed: bool, index := 0) -> void:
	var event := InputEventScreenTouch.new()
	event.index = index
	event.position = position
	event.pressed = pressed
	Input.parse_input_event(event)


func _move(position: Vector2, previous: Vector2, index := 0) -> void:
	var event := InputEventScreenDrag.new()
	event.index = index
	event.position = position
	event.relative = position - previous
	Input.parse_input_event(event)


func _tap(point: Vector2) -> void:
	await create_timer(0.35).timeout  # apart from the last tap, so it is not a double tap
	_touch(point, true)
	await _frames(1)
	_touch(point, false)
	await _frames(3)


func _hold(point: Vector2) -> void:
	await create_timer(0.35).timeout
	_touch(point, true)
	await create_timer(0.8).timeout
	_touch(point, false)
	await _frames(3)


func _drag(from: Vector2, to: Vector2) -> void:
	_touch(from, true)
	var last := from
	for step in range(1, 6):
		var next := from.lerp(to, step / 5.0)
		_move(next, last)
		last = next
		await _frames(1)
	_touch(to, false)
	await _frames(3)


func _pinch(centre: Vector2, from: float, to: float) -> void:
	_touch(centre - Vector2(from, 0), true, 0)
	_touch(centre + Vector2(from, 0), true, 1)
	var last := from
	for step in range(1, 9):
		var half := lerpf(from, to, step / 8.0)
		_move(centre - Vector2(half, 0), centre - Vector2(last, 0), 0)
		_move(centre + Vector2(half, 0), centre + Vector2(last, 0), 1)
		last = half
		await _frames(1)
	_touch(centre - Vector2(to, 0), false, 0)
	_touch(centre + Vector2(to, 0), false, 1)
	await _frames(3)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(message)


func _finish() -> void:
	if _failures.is_empty():
		print("build_places_test: ok")
		quit(0)
	else:
		for failure in _failures:
			print(" - " + failure)
		print("build_places_test: %d failure(s)" % _failures.size())
		quit(1)
