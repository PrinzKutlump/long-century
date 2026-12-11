extends Control

const RAIL_WIDTH := 56.0
const STRIP_HEIGHT := 44.0
const MAP_FRACTION := 0.55
const MAX_SHEET_WIDTH := 420.0
const ENGLISH = preload("res://ui/strings.en.translation")
const ANDROID_LIFECYCLE = preload("res://app/android_lifecycle.gd")
const NO_MARGINS := {"left": 0, "top": 0, "right": 0, "bottom": 0}

@export var map_scene: PackedScene
@onready var sheet_host: VBoxContainer = $Sheet/Body/Scroll/SheetHost


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	$Rail/Menu.text = tr("UI_MENU")
	$Sheet/Body/Close.text = tr("UI_CLOSE")
	$TopStrip/Gauges/DateLabel.text = tr("UI_DATE")
	$TopStrip/Gauges/TreasuryLabel.text = tr("UI_TREASURY")
	set_gauges(tr("UI_UNAVAILABLE"), tr("UI_UNAVAILABLE"))
	$Rail/Menu.pressed.connect(func(): set_sheet_open(not $Sheet.visible))
	$Sheet/Body/Close.pressed.connect(func(): set_sheet_open(false))
	resized.connect(_layout)
	_layout()
	if map_scene:
		$Map/Viewport.add_child(map_scene.instantiate())


func set_gauges(date_text: String, treasury_text: String) -> void:
	$TopStrip/Gauges/DateValue.text = date_text
	$TopStrip/Gauges/TreasuryValue.text = treasury_text


func set_sheet_open(is_open: bool) -> void:
	$Sheet.visible = is_open
	_layout()


func _layout() -> void:
	var margins := _safe_margins()
	var origin := Vector2(margins["left"], margins["top"])
	var inner := Vector2(
		maxf(0.0, size.x - margins["left"] - margins["right"]),
		maxf(0.0, size.y - margins["top"] - margins["bottom"]))
	var strip_height := maxf(STRIP_HEIGHT, $TopStrip.get_combined_minimum_size().y)
	var rail_width := maxf(RAIL_WIDTH, $Rail.get_combined_minimum_size().x)
	var body_height := maxf(0.0, inner.y - strip_height)
	var sheet_width := minf(MAX_SHEET_WIDTH, maxf(0.0, floorf(inner.x * (1.0 - MAP_FRACTION) - rail_width)))
	var visible_sheet_width := sheet_width if $Sheet.visible else 0.0
	$TopStrip.position = origin
	$TopStrip.size = Vector2(inner.x, strip_height)
	$Rail.position = origin + Vector2(0, strip_height)
	$Rail.size = Vector2(rail_width, $Rail.get_combined_minimum_size().y)
	$Map.position = origin + Vector2(rail_width, strip_height)
	$Map.size = Vector2(maxf(0.0, inner.x - rail_width - visible_sheet_width), body_height)
	$Sheet.position = origin + Vector2(inner.x - sheet_width, strip_height)
	$Sheet.size = Vector2(sheet_width, body_height)


func _safe_margins() -> Dictionary:
	if not OS.has_feature("mobile"):
		return NO_MARGINS
	var window := DisplayServer.window_get_size()
	if window.x <= 0 or window.y <= 0:
		return NO_MARGINS
	var raw := ANDROID_LIFECYCLE.compute_safe_margins(window, DisplayServer.get_display_safe_area())
	var scale := size / Vector2(window)
	return {
		"left": roundi(raw["left"] * scale.x),
		"top": roundi(raw["top"] * scale.y),
		"right": roundi(raw["right"] * scale.x),
		"bottom": roundi(raw["bottom"] * scale.y),
	}
