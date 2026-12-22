class_name CrashReport
extends Node
## CRASH1b (#1515, B404): sends a crash report only after the player allowed it
## on the consent screen. The endpoint is empty until the owner sets it, so
## nothing is ever sent today.

const CRASH_REPORT_URL := ""
const SETTINGS_PATH := "user://crash_consent.cfg"

var settings_path := SETTINGS_PATH


func allowed() -> bool:
	var config := ConfigFile.new()
	if config.load(settings_path) != OK:
		return false
	return bool(config.get_value("crash", "allowed", false))


func submit(report: Dictionary) -> bool:
	if not allowed() or CRASH_REPORT_URL.is_empty():
		return false
	var payload := report.duplicate(true)
	payload["version"] = FileAccess.get_file_as_string("res://VERSION").strip_edges()
	payload["device_model"] = OS.get_model_name()
	payload["last_error"] = str(report.get("last_error", report.get("error", "")))
	var request := HTTPRequest.new()
	request.name = "CrashReportRequest"
	add_child(request)
	var err := request.request(
		CRASH_REPORT_URL, ["Content-Type: application/json"],
		HTTPClient.METHOD_POST, JSON.stringify(payload))
	if err != OK:
		request.queue_free()
		return false
	return true
