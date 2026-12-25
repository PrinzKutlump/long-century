extends SceneTree

## V24b (B351): 1936 run in airplane mode.
## Runs the month-1200 (1936) campaign view and every campaign page with no network
## access, checking the local fixture is sufficient and no Godot script uses a
## network class, socket, shell_open or URL. Run:
##   godot --headless --path godot --script res://tests/airplane_mode_1936_test.gd

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
const PAGES := ["dispatches", "guide", "news", "chronicle", "ledger"]
const ROOTS := ["res://app", "res://ui", "res://map", "res://audio", "res://tests"]
const FORBIDDEN := [
	"HTTP" + "Client", "HTTP" + "Request", "Web" + "Socket", "Web" + "RTC",
	"ENet" + "MultiplayerPeer", "Packet" + "Peer", "Stream" + "Peer",
	"Stream" + "PeerTCP", "Stream" + "PeerUDP", "TCP" + "Server", "UDP" + "Server",
	"JavaScript" + "Bridge", "OS.shell" + "_open", "http" + "://", "https" + "://",
]

var failures: Array[String] = []
var scanned := 0
var view_month := -1


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_check_no_network_apis()
	await _check_1936_view_and_pages()
	_check_campaign_host_offline()
	for failure in failures:
		push_error(failure)
	print("Airplane 1936 test: %d failures, %d .gd files scanned, month %d" % [failures.size(), scanned, view_month])
	quit(0 if failures.is_empty() else 1)


func _check_no_network_apis() -> void:
	for root_path in ROOTS:
		_scan(root_path)


func _scan(path: String) -> void:
	var dir := DirAccess.open(path)
	if dir == null:
		return
	dir.list_dir_begin()
	var name := dir.get_next()
	while name != "":
		var full := path.path_join(name)
		if dir.current_is_dir():
			if not name.begins_with("."):
				_scan(full)
		elif name.ends_with(".gd"):
			scanned += 1
			var lines := FileAccess.get_file_as_string(full).split("\n")
			for index in lines.size():
				for pattern in FORBIDDEN:
					if lines[index].contains(pattern):
						_expect(false, "%s:%d: network call or URL: %s" % [full, index + 1, pattern])
		name = dir.get_next()
	dir.list_dir_end()


func _check_1936_view_and_pages() -> void:
	var fixture: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not fixture is Dictionary:
		_expect(false, "1936 fixture is missing or not valid JSON")
		return
	var view: Dictionary = fixture
	view_month = int(view.get("month", -1))
	_expect(view_month == 1200, "fixture is month %d, expected January 1936 (1200)" % view_month)
	_expect(str(view.get("country", "")) != "", "fixture country is missing")
	_expect(not (view.get("provinces", []) as Array).is_empty(), "fixture has no provinces")
	_expect(view.get("nation", {}) is Dictionary, "fixture has no nation block")

	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	await process_frame
	await process_frame
	shell.set_campaign_view(view)
	await process_frame
	for page: String in PAGES:
		shell.open_campaign_page(page)
		await process_frame
		var controls: bool = shell.sheet_host.get_child_count() > 0 and shell.sheet_host.find_children("*", "Control", true, false).size() > 0
		_expect(controls, "1936 page did not render offline: %s" % page)
		_expect(not _has_network_marker(shell), "1936 page contains a network marker: %s" % page)
	viewport.queue_free()
	await process_frame


func _check_campaign_host_offline() -> void:
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_expect(false, "CampaignHost autoload was not started")
		return
	host.call("StartNewGame", 7)
	var view: Dictionary = host.call("GetCampaignView")
	_expect(view.has("month") and int(view["month"]) == 0, "new campaign did not start at month 0")
	_expect(view.has("treasury"), "new campaign view has no treasury")


func _has_network_marker(node: Node) -> bool:
	for child in node.find_children("*", "", true, false):
		if child is Node:
			for property in child.get_property_list():
				if str(property.get("name", "")).to_lower().contains("http"):
					var value: Variant = child.get(property["name"])
					if value is String and value != "":
						return true
	return false


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
