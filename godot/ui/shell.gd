extends Control

const RAIL_WIDTH := 56.0
const STRIP_HEIGHT := 44.0
const MAP_FRACTION := 0.55
const MAX_SHEET_WIDTH := 420.0
const ENGLISH = preload("res://ui/strings.en.translation")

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
	var strip_height := maxf(STRIP_HEIGHT, $TopStrip.get_combined_minimum_size().y)
	var rail_width := maxf(RAIL_WIDTH, $Rail.get_combined_minimum_size().x)
	var body_height := maxf(0.0, size.y - strip_height)
	var sheet_width := minf(MAX_SHEET_WIDTH, maxf(0.0, floorf(size.x * (1.0 - MAP_FRACTION) - rail_width)))
	var visible_sheet_width := sheet_width if $Sheet.visible else 0.0
	$TopStrip.size = Vector2(size.x, strip_height)
	$Rail.position = Vector2(0, strip_height)
	$Rail.size = Vector2(rail_width, $Rail.get_combined_minimum_size().y)
	$Map.position = Vector2(rail_width, strip_height)
	$Map.size = Vector2(maxf(0.0, size.x - rail_width - visible_sheet_width), body_height)
	$Sheet.position = Vector2(size.x - sheet_width, strip_height)
	$Sheet.size = Vector2(sheet_width, body_height)
