class_name ShellCues
extends RefCounted

## PLAY7 (#2088): which sound cue the shell plays. Pure helpers so the rules can be tested without a scene.
## Only one cue plays per frame: the most important pending cue wins.

const PRIORITY: PackedStringArray = ["drum", "victory", "bell", "seal", "tap", "tick"]


## Returns the cue to play for the pending set (a Dictionary of name -> true), or "" when none.
static func pick(pending: Dictionary) -> String:
	for cue_name: String in PRIORITY:
		if pending.has(cue_name):
			return cue_name
	return ""


## Cues for a change of campaign view: "drum" when a new war with the player appears,
## "victory" when a war with the player ends and the player gained at least one province.
static func war_cues(previous: Dictionary, view: Dictionary) -> Array[String]:
	var cues: Array[String] = []
	if previous.is_empty() or view.is_empty():
		return cues
	var country := str(view.get("country", ""))
	if country == "":
		return cues
	var before := _player_wars(previous, country)
	var after := _player_wars(view, country)
	for key: String in after:
		if not before.has(key):
			cues.append("drum")
			break
	var ended := false
	for key: String in before:
		if not after.has(key):
			ended = true
			break
	if ended and province_count(view, country) > province_count(previous, country):
		cues.append("victory")
	return cues


static func province_count(view: Dictionary, country: String) -> int:
	var count := 0
	var provinces: Variant = view.get("provinces", [])
	if provinces is Array:
		for province: Variant in provinces:
			if province is Dictionary and str((province as Dictionary).get("owner", "")) == country:
				count += 1
	return count


static func _player_wars(view: Dictionary, country: String) -> Dictionary:
	var keys := {}
	var world: Variant = view.get("world", {})
	if not world is Dictionary:
		return keys
	var wars: Variant = (world as Dictionary).get("wars", [])
	if not wars is Array:
		return keys
	for war: Variant in wars:
		if not war is Dictionary:
			continue
		var attackers: Array = (war as Dictionary).get("att", [])
		var defenders: Array = (war as Dictionary).get("def", [])
		if country in attackers or country in defenders:
			keys["%s|%s|%s" % [attackers, defenders, (war as Dictionary).get("start", 0)]] = true
	return keys
