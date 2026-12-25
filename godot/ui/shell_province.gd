extends RefCounted

## C5: the province panel a map tap opens. The shell owns this object and passes itself in.

const PROVINCE_SHEET = preload("res://ui/province_sheet.gd")

var shell: Control


func _init(owner_shell: Control) -> void:
	shell = owner_shell


## PLAY5c: a tap on a land shape opens its province; sea or an unknown shape closes an open province.
func _on_province_selected(id: int) -> void:
	var province := ""
	if is_instance_valid(shell._map) and shell._map.has_method("sim_province_at"):
		province = str(shell._map.call("sim_province_at", id))
	if _page_takes_map_taps():  # choosing provinces on the map keeps the page open
		if not province.is_empty():
			shell._campaign_page.call("map_tapped", province)
		return
	if province.is_empty():
		if is_instance_valid(shell._province_page):
			_clear_province()
			shell.set_sheet_open(false)
		return
	_show_province(province)

func _show_province(province: String) -> void:
	shell._clear_campaign_page()
	shell._province_id = province
	shell._province_page = PROVINCE_SHEET.new()
	shell._province_page.name = "Province"
	shell.get_node("Sheet").reset(tr("UI_PROVINCE"))
	shell.sheet_host.add_child(shell._province_page)
	shell._province_page.build_requested.connect(_open_build_for)
	if not shell._province_page.call("show_province", shell._campaign_view, shell._province_id):
		_clear_province()
		shell.set_sheet_open(false)
		return
	shell.set_sheet_open(true)

func _page_takes_map_taps() -> bool:
	return shell.get_node("Sheet").visible and is_instance_valid(shell._campaign_page) and shell._campaign_page.has_method("map_tapped")

## PLAY5c: a month passed while a province is open; refresh it in place, or close it if it is gone.
func _refresh_province() -> void:
	if not is_instance_valid(shell._province_page):
		return
	if not shell._province_page.call("show_province", shell._campaign_view, shell._province_id):
		_clear_province()
		shell.set_sheet_open(false)

func _clear_province() -> void:
	if is_instance_valid(shell._province_page):
		shell.sheet_host.remove_child(shell._province_page)
		shell._province_page.queue_free()
	shell._province_page = null
	shell._province_id = ""

## PLAY5c: Build here opens the build page with this province selected.
func _open_build_for(province: String) -> void:
	if province.is_empty():
		return
	if _page_takes_map_taps():
		shell._campaign_page.call("map_tapped", province)
		return
	shell.open_campaign_page("build")
	if is_instance_valid(shell._campaign_page):
		shell._campaign_page.call("toggle_province", province)
