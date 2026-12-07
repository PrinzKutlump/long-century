extends RefCounted
# Colonization tint layer (GD33, B146). Render only: the simulation never reads it.
# Each inhospitable fill takes the owner colour of the neighbour that tint.gd chooses, by
# copying that neighbour's owner slot onto the fill. Land draws it in the same mesh as every
# other fill, so no overlay is drawn and no holes need cutting.

const TINT = preload("res://map/tint.gd")

var table: Dictionary = {}
var fill_of := {}      # tag -> fill index, in the order of the province index
var chosen := {}       # inhospitable tag -> neighbour tag, recomputed by load and refresh


func load_table(data: Dictionary, tags: Array) -> void:
	table = data
	fill_of = {}
	for index in tags.size():
		fill_of[tags[index]] = index
	chosen = {}
	for tag in TINT.sorted_keys(table.get("shapes", {})):
		chosen[tag] = TINT.choose(table.shapes[tag], table.colonizable)


# Returns { fill index: owner slot } for every inhospitable fill, from the owners given.
# Call again whenever an owner changes; the caller writes the result into the land fills.
func owners_for(fill_owner: PackedInt32Array) -> Dictionary:
	var result := {}
	for tag in chosen:
		var neighbour: String = chosen[tag]
		if neighbour == "" or not fill_of.has(neighbour) or not fill_of.has(tag):
			continue
		result[fill_of[tag]] = fill_owner[fill_of[neighbour]]
	return result


func neighbour_of(tag: String) -> String:
	return chosen.get(tag, "")
