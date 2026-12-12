extends VBoxContainer

const STANCES := {
	"attack": "Attack", "probe": "Probe", "hold": "Hold",
	"dig": "Dig in", "fall": "Fall back", "garr": "Garrison",
}
const INTENSITIES := ["Cautious", "Normal", "All-out"]
const PRIORITIES := ["Low", "Normal", "High"]
const NO_ORDERS := "Theatre orders are unavailable until the campaign supports them."


func show_theatres(view: Dictionary, brigades: Dictionary) -> void:
	var military: Dictionary = view["military"]
	var orders: Dictionary = military["theatres"].get(view["country"], {})
	var names := {"res": "The reserve"}
	for region: Dictionary in military["regions"]:
		names[region["id"]] = region.get("name", str(region["id"]).capitalize())
	for province: Dictionary in view.get("provinces", []):
		names[province["id"]] = province["name"]

	_add_label("Theatres")
	if brigades.is_empty():
		_add_label("No brigades in the field.")
		return
	_add_label(NO_ORDERS)
	var regions := brigades.keys()
	regions.erase("res")
	regions.sort_custom(func(a: String, b: String) -> bool: return brigades[a] > brigades[b])
	for region: String in regions:
		var order: Dictionary = orders.get(region, {})
		_add_label("%s · %d brigades" % [names.get(region, region), brigades[region]])
		var stance: String = order.get("st", "hold")
		_add_control("Stance", STANCES.values(), STANCES.keys().find(stance))
		var objective: String = order.get("ob", "")
		var target := str(names.get(objective, objective))
		if stance not in ["attack", "probe", "fall"]:
			target = "No objective for this stance"
		elif objective.is_empty():
			target = "Our hub" if stance == "fall" else "Nearest enemy ground"
		_add_control("Objective", [target], 0)
		_add_control("Intensity", INTENSITIES, int(order.get("it", 1)))
		_add_control("Priority", PRIORITIES, int(order.get("pr", 1)))
	if brigades.has("res"):
		_add_label("The reserve · %d brigades" % brigades["res"])


func _add_control(title: String, options: Array, selected: int) -> void:
	_add_label(title)
	var picker := OptionButton.new()
	for option: String in options:
		picker.add_item(option)
	picker.select(clampi(selected, 0, options.size() - 1))
	picker.custom_minimum_size.y = 44
	picker.fit_to_longest_item = false
	picker.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	picker.disabled = true
	picker.tooltip_text = NO_ORDERS
	add_child(picker)


func _add_label(value: String) -> void:
	var label := Label.new()
	label.text = value
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	add_child(label)
