extends VBoxContainer

const FILTERS := {
	"GN_ALL": [], "GN_ABOUT_US": [], "GN_WAR": ["war"], "GN_DIPLOMACY": ["diplomacy"],
	"GN_POLITICS": ["politics"], "GN_ECONOMY": ["economy", "science"],
}

var _view: Dictionary
var _filters: OptionButton
var _reports: VBoxContainer
var _battles: VBoxContainer


func _ready() -> void:
	_add_text(self, tr("GN_CHRONICLE"))
	_add_text(self, tr("GN_NEWS"))
	_filters = OptionButton.new()
	_filters.custom_minimum_size = Vector2(44, 44)
	_filters.get_popup().add_theme_constant_override("v_separation", 24)
	_filters.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	for key in FILTERS:
		_filters.add_item(tr(key))
	_filters.item_selected.connect(_show_reports)
	add_child(_filters)
	_reports = VBoxContainer.new()
	add_child(_reports)
	_add_text(self, tr("GN_BATTLES"))
	_battles = VBoxContainer.new()
	add_child(_battles)
	_refresh()


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	if is_node_ready():
		_refresh()


func _refresh() -> void:
	_filters.visible = _view.has("reports")
	_show_reports(_filters.selected)
	_clear(_battles)
	if not _view.has("battles"):
		_add_text(_battles, tr("GN_BATTLES_UNAVAILABLE"))
		return
	var battles: Array = _view["battles"]
	for battle in battles.slice(0, 20):
		_add_text(_battles, str(battle["name"]))
		var result := [battle["winner"], battle["loser"], battle["winner_losses"], battle["loser_losses"]]
		_add_text(_battles, tr("GN_BATTLE_RESULT") % result)
	if battles.is_empty():
		_add_text(_battles, tr("GN_NO_BATTLES"))


func _show_reports(filter: int) -> void:
	_clear(_reports)
	if not _view.has("reports"):
		_add_text(_reports, tr("GN_NEWS_UNAVAILABLE"))
		return
	var reports: Array = _view["reports"]
	var key: String = FILTERS.keys()[filter]
	var shown := 0
	for report in reports.slice(0, 80):
		var copy: String = report["text"]
		if key == "GN_ABOUT_US" and not copy.contains(str(_view.get("name", ""))):
			continue
		if not FILTERS[key].is_empty() and report["category"] not in FILTERS[key]:
			continue
		_add_text(_reports, tr("GN_MONTH") % str(report["month"]))
		_add_text(_reports, copy)
		shown += 1
		if shown == 50:
			break
	if shown == 0:
		_add_text(_reports, tr("GN_NO_NEWS"))


func _clear(parent: VBoxContainer) -> void:
	for child in parent.get_children():
		parent.remove_child(child)
		child.queue_free()


func _add_text(parent: VBoxContainer, copy: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = copy
	parent.add_child(label)
