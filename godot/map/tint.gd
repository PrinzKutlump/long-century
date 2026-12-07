extends RefCounted
# Colonization tint rule (GD33, B146). Pure functions: no nodes, no owners, no nation tags.
# Input is the table bake_tint.py writes (generated/tint.json). The inhospitable shape takes
# the owner colour of the colonizable shape chosen here: 1. its named neighbour, if that is
# colonizable; 2. the colonizable neighbour with the longest shared border (ties to the lower
# tag); 3. the nearest colonizable centre. Same table in, same answer out.


# Returns the tag of the neighbour whose owner colour the inhospitable shape takes, or "".
static func choose(shape: Dictionary, colonizable: Dictionary) -> String:
	var named: String = shape.get("named", "")
	if named != "" and colonizable.has(named):
		return named
	var borders: Dictionary = shape.get("borders", {})
	var best := ""
	var best_length := 0
	for other in sorted_keys(borders):
		var length: int = borders[other]
		if colonizable.has(other) and length > best_length:
			best = other
			best_length = length
	if best != "":
		return best
	return nearest(shape.get("centre", [0, 0]), colonizable)


# Nearest colonizable centre by squared distance; ties go to the lower tag.
static func nearest(centre: Array, colonizable: Dictionary) -> String:
	var best := ""
	var best_distance := INF
	for tag in sorted_keys(colonizable):
		var point: Array = colonizable[tag]
		var dx := float(point[0] - centre[0])
		var dy := float(point[1] - centre[1])
		var distance := dx * dx + dy * dy
		if distance < best_distance:
			best = tag
			best_distance = distance
	return best


static func sorted_keys(dictionary: Dictionary) -> Array:
	var keys := dictionary.keys()
	keys.sort()
	return keys
