extends SceneTree

## V24a (B350): no HTTP or network calls in any Godot script (godot/**/*.gd).
## Run: godot --headless --path godot --script res://tests/offline_http_test.gd

const FORBIDDEN := [
	"HTTP" + "Client", "HTTP" + "Request", "Web" + "Socket", "Web" + "RTC",
	"ENet" + "MultiplayerPeer", "Packet" + "Peer", "Stream" + "Peer",
	"Stream" + "PeerTCP", "Stream" + "PeerUDP", "TCP" + "Server", "UDP" + "Server",
	"JavaScript" + "Bridge", "OS.shell" + "_open", "http" + "://", "https" + "://",
]
const ROOTS := ["res://app", "res://ui", "res://map", "res://audio", "res://tests"]

var failures: Array[String] = []
var scanned := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_self_check()
	for root_path in ROOTS:
		_scan(root_path)
	for failure in failures:
		push_error(failure)
	print("Offline HTTP test: %d failures, %d .gd files scanned" % [failures.size(), scanned])
	quit(0 if failures.is_empty() else 1)


func _self_check() -> void:
	var sample := "var req = " + "HTTP" + "Client.new()"
	var hits := _scan_text("synthetic.gd", sample)
	_expect(not hits.is_empty(), "self-check: forbidden network call was not detected")
	var clean := "var label := Label.new()"
	_expect(_scan_text("clean.gd", clean).is_empty(), "self-check: clean script reported a failure")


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
			for hit in _scan_text(full, FileAccess.get_file_as_string(full)):
				_expect(false, hit)
		name = dir.get_next()
	dir.list_dir_end()


func _scan_text(path: String, text: String) -> Array[String]:
	var hits: Array[String] = []
	var lines := text.split("\n")
	for index in lines.size():
		for pattern in FORBIDDEN:
			if lines[index].contains(pattern):
				hits.append("%s:%d: network call or URL: %s" % [path, index + 1, pattern])
	return hits


func _expect(ok: bool, message: String) -> void:
	if not ok:
		failures.append(message)
