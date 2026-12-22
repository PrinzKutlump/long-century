extends SceneTree

const ERA_LOOK = preload("res://map/era_look.gd")
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_expect(ERA_LOOK.era_for_year(1836) == 1, "1836 should be era 1")
	_expect(ERA_LOOK.era_for_year(1847) == 1, "1847 should be era 1")
	_expect(ERA_LOOK.era_for_year(1848) == 2, "1848 should be era 2")
	_expect(ERA_LOOK.era_for_year(1870) == 2, "1870 should be era 2")
	_expect(ERA_LOOK.era_for_year(1871) == 3, "1871 should be era 3")
	_expect(ERA_LOOK.era_for_year(1913) == 3, "1913 should be era 3")
	_expect(ERA_LOOK.era_for_year(1914) == 4, "1914 should be era 4")
	_expect(ERA_LOOK.era_for_year(1936) == 4, "1936 should be era 4")
	_expect(ERA_LOOK.STYLES.size() == 4, "expected four era styles")
	for field in ["ground", "sea", "border"]:
		var first: Variant = ERA_LOOK.STYLES[1].get(field)
		_expect(first is Color, "style field %s should be a Color" % field)
		for era in range(2, 5):
			_expect(ERA_LOOK.STYLES[era].get(field) == first,
				"style field %s differs in era %d" % [field, era])
	for failure in failures:
		push_error(failure)
	print("era_look_test: %d failure(s)" % failures.size())
	quit(1 if not failures.is_empty() else 0)


func _expect(ok: bool, message: String) -> void:
	if not ok:
		failures.append(message)
