extends PanelContainer

var _title: Label
var _rows: VBoxContainer


func _ready() -> void:
	visible = false
	var body := VBoxContainer.new()
	body.name = "Body"
	add_child(body)
	_title = Label.new()
	_title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	body.add_child(_title)
	_rows = VBoxContainer.new()
	_rows.name = "Rows"
	body.add_child(_rows)


func show_breakdown(title: String, rows: Array) -> void:
	_title.text = title
	for child in _rows.get_children():
		_rows.remove_child(child)
		child.queue_free()
	for row: Array in rows:
		var label := Label.new()
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		label.text = tr("UI_PROV_STAT") % [str(row[0]), str(row[1])]
		_rows.add_child(label)
	visible = true
