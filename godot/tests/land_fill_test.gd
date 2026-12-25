extends SceneTree

## PLAY5a (B588): rings that Geometry2D cannot triangulate are grown slightly and filled.

const Land = preload("res://map/land.gd")
const VECTOR_PATH := "res://map/generated/vector.json"

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var square := PackedVector2Array([Vector2(0, 0), Vector2(10, 0), Vector2(10, 10), Vector2(0, 10)])
	var shape_l := PackedVector2Array([
		Vector2(0, 0), Vector2(10, 0), Vector2(10, 4), Vector2(4, 4), Vector2(4, 10), Vector2(0, 10)])
	_check_unchanged("square", square)
	_check_unchanged("L shape", shape_l)

	var repeated := PackedVector2Array([
		Vector2(0, 0), Vector2(10, 0), Vector2(10, 10), Vector2(0, 10), Vector2(10, 10), Vector2(0, 0)])
	_expect(Geometry2D.triangulate_polygon(repeated).is_empty(),
		"repeated-point figure should fail without repair")
	var expected_area := _polygon_area(repeated)
	var repaired_area := _corner_area(Land.triangles_for(repeated))
	_expect(repaired_area >= 0.98 * expected_area,
		"repeated-point figure keeps %.2f of %.2f area" % [repaired_area, expected_area])

	_check_vector()
	for failure in failures:
		push_error(failure)
	print("land_fill_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_unchanged(name: String, outline: PackedVector2Array) -> void:
	var raw := Geometry2D.triangulate_polygon(outline)
	var before := PackedVector2Array()
	for corner in raw:
		before.append(outline[corner])
	var old_area := _corner_area(before)
	var new_area := _corner_area(Land.triangles_for(outline))
	_expect(absf(new_area - old_area) <= 0.01,
		"%s area changed from %.4f to %.4f" % [name, old_area, new_area])
	_expect(absf(new_area - _polygon_area(outline)) <= 0.01,
		"%s area %.4f differs from outline %.4f" % [name, new_area, _polygon_area(outline)])


func _check_vector() -> void:
	if not FileAccess.file_exists(VECTOR_PATH):
		print("SKIP vector.json: run python3 godot/map/bake_shapes.py")
		return
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(VECTOR_PATH))
	if typeof(parsed) != TYPE_DICTIONARY or not parsed.has("fills"):
		_expect(false, "vector.json has no fills")
		return
	_check_outlines(parsed)
	var checked := 0
	var minimum := 1e9
	var low: Array[String] = []
	for fill in parsed["fills"]:
		var expected := 0.0
		var filled := 0.0
		for ring in fill["rings"]:
			var outline := PackedVector2Array()
			for index in range(0, ring.size(), 2):
				outline.append(Vector2(float(ring[index]), float(ring[index + 1])))
			if outline.size() < 3:
				continue
			expected += _polygon_area(outline)
			filled += _corner_area(Land.triangles_for(outline))
		if expected <= 0.0:
			continue
		var share := filled / expected
		minimum = minf(minimum, share)
		checked += 1
		if share < 0.95:
			low.append("%d: %.3f" % [int(fill["o"]), share])
	_expect(low.is_empty(), "provinces under 95%% filled: %d %s" % [low.size(), str(low.slice(0, 10))])
	print("vector.json: %d provinces checked, lowest filled share %.4f" % [checked, minimum])


# Every outline drawn (provinces, empty land, lakes) must fill; one that fails leaves a hole of sea.
func _check_outlines(data: Dictionary) -> void:
	var rings: Array = data.get("empty", []) + data.get("water", [])
	for fill in data["fills"]:
		rings += fill["rings"]
	var broken := 0
	for ring in rings:
		var outline := Land._outline(ring)
		var area := _polygon_area(outline)
		if area > 1.0 and absf(_corner_area(Land.triangles_for(outline)) - area) > area * 0.02:
			broken += 1
	_expect(broken == 0, "%d of %d outlines do not fill" % [broken, rings.size()])


func _polygon_area(outline: PackedVector2Array) -> float:
	var total := 0.0
	for index in outline.size():
		var a := outline[index]
		var b := outline[(index + 1) % outline.size()]
		total += a.x * b.y - b.x * a.y
	return absf(total) * 0.5


func _corner_area(corners: PackedVector2Array) -> float:
	var total := 0.0
	for index in range(0, corners.size() - 2, 3):
		var a := corners[index]
		total += absf((corners[index + 1] - a).cross(corners[index + 2] - a)) * 0.5
	return total


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
