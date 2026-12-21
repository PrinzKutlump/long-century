extends SceneTree

## UI5a (#1499, B388): three eight-colour owner palettes, distinct and wraparound safe.

const Palettes = preload("res://map/palettes.gd")
const EXPECTED := {
	"normal": ["#1f77b4", "#d62728", "#2ca02c", "#ff7f0e", "#9467bd", "#8c564b", "#e377c2", "#17becf"],
	"red_green": ["#E69F00", "#56B4E9", "#009E73", "#F0E442", "#0072B2", "#D55E00", "#CC79A7", "#999999"],
	"blue_yellow": ["#D55E00", "#009E73", "#CC79A7", "#5A2A82", "#7A0403", "#2F4F4F", "#E69F00", "#999999"],
}

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var names: Array = Palettes.names()
	_expect(names == ["normal", "red_green", "blue_yellow"], "palette names or order differ")
	names.append("extra")
	_expect(Palettes.names() == ["normal", "red_green", "blue_yellow"], "names() must return a copy")
	for name in ["normal", "red_green", "blue_yellow"]:
		var cols: Array[Color] = Palettes.colors(name)
		_expect(cols.size() == 8, name + ": expected 8 colours")
		var expected: Array = EXPECTED[name]
		for index in mini(cols.size(), expected.size()):
			_expect(cols[index] == Color(expected[index]), "%s[%d] colour differs" % [name, index])
		for i in range(cols.size()):
			for j in range(i + 1, cols.size()):
				var a: Color = cols[i]
				var b: Color = cols[j]
				var distance := Vector3(a.r - b.r, a.g - b.g, a.b - b.b).length()
				_expect(distance >= 0.15, "%s: slots %d and %d are too close" % [name, i, j])
	_expect(Palettes.colors("nonsense") == Palettes.colors("normal"), "unknown palette must use normal")
	_expect(Palettes.color_at("red_green", 9) == Palettes.color_at("red_green", 1), "index must wrap forward")
	_expect(Palettes.color_at("normal", -1) == Palettes.color_at("normal", 7), "index must wrap backward")
	_check_palette_api()
	for failure in failures:
		push_error(failure)
	print("palettes_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_palette_api() -> void:
	var palette_names: Array = Palettes.names()
	var first_colours: Array[Color] = []
	for name: String in palette_names:
		var cols: Array[Color] = Palettes.colors(name)
		_expect(not cols.is_empty(), name + ": colors() must not be empty")
		if cols.is_empty():
			continue
		_expect(Palettes.color_at(name, 0) == cols[0],
			name + ": color_at(name, 0) must equal colors(name)[0]")
		first_colours.append(cols[0])
	var distinct := false
	for i in first_colours.size():
		for j in range(i + 1, first_colours.size()):
			if first_colours[i] != first_colours[j]:
				distinct = true
	_expect(distinct, "at least two palettes must give different colour 0")


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
