extends SceneTree

## B30 TIP1: title screen shows one history tip from the string table.

const TITLE = preload("res://ui/title.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const TIPS := {
	"TIP_01": "The Liverpool and Manchester Railway opened in 1830 and carried passengers and freight by steam between two cities.",
	"TIP_02": "The Factory Act of 1833 barred children under nine from most textile mills in Britain.",
	"TIP_03": "The first message across the Atlantic by telegraph cable was sent in August 1858.",
	"TIP_04": "Italy was proclaimed a kingdom on 17 March 1861.",
	"TIP_05": "The Meiji Restoration of 1868 returned power to the emperor and began Japan's rapid modernisation.",
	"TIP_06": "The Suez Canal opened in November 1869, cutting the sea route from Europe to Asia.",
	"TIP_07": "Alfred Nobel patented dynamite in 1867, a stable explosive that changed mining and war.",
	"TIP_08": "The German Empire was proclaimed at Versailles on 18 January 1871.",
	"TIP_09": "The Paris Commune governed the city for about two months in 1871 before it was crushed.",
	"TIP_10": "Alexander Graham Bell's telephone patent was granted on 7 March 1876.",
	"TIP_11": "The Congress of Berlin in 1878 redrew the map of the Balkans.",
	"TIP_12": "The Titanic sank on 15 April 1912 after striking an iceberg on her maiden voyage.",
}
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_check_strings()
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360), Vector2i(360, 640)]:
		await _check_screen(target)
	for failure in failures:
		push_error(failure)
	print("title_tip_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_strings() -> void:
	var rows := FileAccess.get_file_as_string("res://ui/strings.csv").split("\n")
	var tip_rows: Array[String] = []
	for row: String in rows:
		if row.begins_with("TIP_"):
			tip_rows.append(row.strip_edges(false, true))
	_expect(tip_rows.size() == TIPS.size(), "strings.csv TIP row count %d" % tip_rows.size())
	for key: String in TIPS:
		var value: String = TIPS[key]
		var row := key + "," + ('"' + value + '"' if "," in value else value)
		_expect(tip_rows.has(row), "strings.csv missing %s" % key)
		_expect(TranslationServer.translate(key) == value, "translation mismatch %s" % key)


func _check_screen(target: Vector2i) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var screen := TITLE.instantiate()
	viewport.add_child(screen)
	await process_frame
	await process_frame
	var tips := screen.find_children("Tip", "Label", true, false)
	_expect(tips.size() == 1, "%s: Tip label count %d" % [target, tips.size()])
	if tips.size() == 1:
		var tip := tips[0] as Label
		_expect(tip != null, "%s: Tip is not a Label" % target)
		if tip != null:
			var text := str(tip.text)
			_expect(TIPS.values().has(text), "%s: unexpected tip %s" % [target, text])
			_expect(tip.autowrap_mode != TextServer.AUTOWRAP_OFF, "%s: Tip does not wrap" % target)
			var bounds := Rect2(Vector2.ZERO, Vector2(target))
			var page := tip.get_parent() as Control
			_expect(bounds.encloses(tip.get_global_rect()),
				"%s: Tip overflows %s in %s page %s" % [target, tip.get_global_rect(), bounds, page.size if page else Vector2.ZERO])
			_expect(tip.size.x > 0 and tip.size.y > 0, "%s: Tip has no size" % target)
			_expect(page != null and tip.size.x <= page.size.x + 0.5,
				"%s: Tip wider than page" % target)
			print("%s: tip ok (%s)" % [target, text])
	viewport.queue_free()
	await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
