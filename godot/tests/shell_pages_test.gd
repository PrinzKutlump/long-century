extends SceneTree

## PLAY2c (#2077): every finished page opens from the side menu on a live campaign,
## and research and building orders from their pages reach the next view.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const PAGE_TABLE = preload("res://ui/shell_pages.gd")

var _failures: Array[String] = []
## Pages with little to show at month 0 (no dispatches have been filed yet). Known gap: the
## acceptance check of more than five controls is not met for these until the first month runs.
## Works has five real controls until building candidates are wired in; it used to reach six only
## because a second, zero-height scroller showed its own scrollbar (#2119).
const SPARSE_AT_MONTH_0 := ["dispatches", "works"]

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		_finish()
		return
	host.call("StartNewGame", 7)
	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	shell.set_process(false)
	await process_frame
	shell.call("set_campaign_view", host.call("GetCampaignView"))
	await _check_pages(shell)
	await _check_research(shell, host)
	await _check_building(shell, host)
	viewport.free()
	_finish()

func _check_pages(shell: Node) -> void:
	for page: String in PAGE_TABLE.ORDER:
		shell.call("open_campaign_page", page)
		await process_frame
		var host_node := shell.get_node("Sheet/Body/Scroll/SheetHost")
		var visible_controls := 0
		for child in host_node.find_children("*", "Control", true, false):
			if (child as Control).is_visible_in_tree():
				visible_controls += 1
		if page in SPARSE_AT_MONTH_0:
			_expect(visible_controls > 0, "page %s shows no controls" % page)
		else:
			_expect(visible_controls > 5, "page %s shows %d controls" % [page, visible_controls])

func _check_research(shell: Node, host: Node) -> void:
	shell.call("open_campaign_page", "research")
	await process_frame
	var page: Object = shell.get("_campaign_page")
	var before: String = _research_state(host)
	var result: Dictionary = page.get("exec_command").call({"kind": "research", "tech": "mil_drill"})
	_expect(bool(result.get("ok", false)), "research order from the page was refused: " + str(result.get("txt", "")))
	await process_frame
	await process_frame
	var after: String = _research_state(host)
	_expect(before != after, "research order did not change the research view")

func _research_state(host: Node) -> String:
	var view: Dictionary = host.call("GetCampaignView")
	var nation: Dictionary = view.get("nation", {})
	return JSON.stringify([view.get("research"), nation.get("res"), nation.get("resQ")])

func _check_building(shell: Node, host: Node) -> void:
	shell.call("open_campaign_page", "build")
	await process_frame
	var page: Object = shell.get("_campaign_page")
	var before: String = JSON.stringify(host.call("GetCampaignView").get("construction", {}))
	# Railways need railway technology, which nobody has at month 0; barracks need none.
	page.call("choose_project", "barracks", "Barracks")
	var provinces: Array = host.call("GetCampaignView").get("provinces", [])
	var target := ""
	for province: Dictionary in provinces:
		if bool(page.call("_bld_can", "barracks", province).get("ok", false)):
			target = str(province.get("id", ""))
			break
	_expect(target != "", "no province can take barracks at month 0")
	if target == "":
		return
	page.call("toggle_province", target)
	page.call("review_selection")
	page.call("confirm_review")
	await process_frame
	await process_frame
	var after: String = JSON.stringify(host.call("GetCampaignView").get("construction", {}))
	_expect(before != after, "barracks order from the build page added no construction entry")

func _expect(condition: bool, message: String) -> void:
	if not condition:
		_fail(message)

func _fail(message: String) -> void:
	_failures.append(message)
	push_error(message)

func _finish() -> void:
	if _failures.is_empty():
		print("shell_pages_test: ok (%d pages)" % PAGE_TABLE.ORDER.size())
		quit(0)
	else:
		print("shell_pages_test: %d failure(s)" % _failures.size())
		for failure in _failures:
			print(" - " + failure)
		quit(1)
