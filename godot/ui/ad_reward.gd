extends Node

## ADS1d (#1508): rewarded-video reward ledger and grant.
## A completion token is accepted at most once. The grant is sent through the normal
## ExecCommand callable supplied by the host (the same path as a player order), and the
## token and last log line are stored in player settings so a save/load or retry of the
## same completion cannot pay twice. Cancel, failure and an empty token grant nothing.

signal reward_granted(reward_id: String, token: String, result: Dictionary)
signal reward_refused(reason: String)

const SETTINGS_PATH := "user://ads_reward.cfg"
const REWARD_TABLE := {
	"watch": {
		"id": "watch",
		"title": "Rewarded video ad",
		"command": {"kind": "reward", "reward": "watch"},
	},
}

var exec_command: Callable
var settings_path := SETTINGS_PATH
var rewards: Dictionary = REWARD_TABLE.duplicate(true)
var month_running := false
var _settings := ConfigFile.new()
var _loaded := false


func _ready() -> void:
	_load_settings()


## The host supplies the ExecCommand callable and optionally a settings file for tests.
func configure(command: Callable, settings_file: String = "") -> void:
	exec_command = command
	if not settings_file.is_empty():
		settings_path = settings_file
	_settings = ConfigFile.new()
	_loaded = false
	_load_settings()


func set_month_running(running: bool) -> void:
	month_running = running


## Accepts a completion token once and grants its reward through ExecCommand.
## Returns {ok, granted, reward, token, result, log} or {ok: false, granted: false, why}.
func grant(token: String, month: int = -1, reward_id: String = "watch") -> Dictionary:
	_load_settings()
	if month_running:
		return _refuse("Pause the game before claiming a reward.")
	if token.strip_edges().is_empty():
		return _refuse("The ad did not return a completion token.")
	if not rewards.has(reward_id):
		return _refuse("Unknown ad reward.")
	if not exec_command.is_valid():
		return _refuse("No reward command is available.")
	var key := _token_key(token)
	if _settings.has_section_key("tokens", key):
		return _refuse("This ad reward has already been claimed.")
	var row: Dictionary = rewards[reward_id]
	var command: Dictionary = (row.get("command", {}) as Dictionary).duplicate(true)
	command["reward"] = reward_id
	var result: Dictionary = exec_command.call(command)
	if not result.get("ok", false):
		var why := str(result.get("why", "The reward could not be granted."))
		return _refuse(why)
	_settings.set_value("tokens", key, reward_id)
	var message := "%s completed: %s granted." % [str(row.get("title", "Rewarded video ad")), reward_id]
	_settings.set_value("log", "last_token", token)
	_settings.set_value("log", "last_reward", reward_id)
	_settings.set_value("log", "last_month", month)
	_settings.set_value("log", "last_time", Time.get_unix_time_from_system())
	_settings.set_value("log", "last_text", message)
	_settings.save(settings_path)
	reward_granted.emit(reward_id, token, result)
	return {
		"ok": true, "granted": true, "reward": reward_id, "token": token,
		"result": result, "log": message,
	}


## Alias used by hosts that call the watch result a claim.
func claim(token: String, month: int = -1, reward_id: String = "watch") -> Dictionary:
	return grant(token, month, reward_id)


## Cancel and failure paths grant nothing and do not burn the token.
func cancel_watch() -> Dictionary:
	return _refuse("The ad was closed before it finished.")


func fail_watch(reason: String = "The ad could not be loaded.") -> Dictionary:
	return _refuse(reason)


func is_claimed(token: String) -> bool:
	_load_settings()
	return _settings.has_section_key("tokens", _token_key(token))


func last_log() -> String:
	_load_settings()
	return str(_settings.get_value("log", "last_text", ""))


func _load_settings() -> void:
	if _loaded:
		return
	_settings.load(settings_path)
	_loaded = true


func _token_key(token: String) -> String:
	return token.sha256_text()


func _refuse(reason: String) -> Dictionary:
	reward_refused.emit(reason)
	return {"ok": false, "granted": false, "why": reason}
