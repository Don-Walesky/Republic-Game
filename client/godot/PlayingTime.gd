extends Node

# Keep fractional seconds locally between scenes. The save owns role and election results.
const PERIOD := 5000 * 3600
const SAVE_INTERVAL := 10.0
var elapsed := 0.0
var saved := 0
var deadline := PERIOD
var path := ""
var next_save := 0.0
var next_sync := 0
var send: Callable
var enabled := false
var clock_label: Label
var last_second := -1
var next_activity := 0
var daily_due := false
var wait_label: Label

func attach(host: Node, callback := Callable()) -> void:
	send = callback
	host.add_child(self)

func start(state_path: String, report: Dictionary, founding := false) -> void:
	if state_path.is_empty():
		return
	var storage := "user://playing-" + ProjectSettings.globalize_path(state_path).sha256_text() + ".cfg"
	if path != storage:
		flush()
		path = storage
		var data := ConfigFile.new()
		data.load(path)
		elapsed = maxf(0,float(data.get_value("time","elapsed",0)))
		next_sync = 0
		last_second = -1
		next_save = 0
	saved = int(report.get("played_seconds",0))
	next_activity = saved + int(report.get("outreach_wait",0))
	elapsed = maxf(saved,elapsed)
	deadline = saved + int(report.get("seconds_remaining",PERIOD))
	daily_due = report.get("gift_due",false)
	enabled = founding or not report.is_empty()
	if not enabled and send.is_valid() and DisplayServer.get_name() != "headless":
		# A pre-clock snapshot needs one authoritative refresh before role checks.
		enabled = true
		next_sync = int(elapsed)
		saved = -300
	update_label()

func flush() -> void:
	if path.is_empty() or not enabled:
		return
	var data := ConfigFile.new()
	data.set_value("time","elapsed",elapsed)
	data.save(path)
	next_save = elapsed + SAVE_INTERVAL

func _exit_tree() -> void:
	flush()

func _process(delta: float) -> void:
	if not enabled or DisplayServer.get_name() == "headless" or not get_window().has_focus() or get_window().mode == Window.MODE_MINIMIZED:
		return
	advance(minf(delta,1.0))

func advance(seconds: float) -> void:
	elapsed += seconds
	if elapsed >= next_save:
		flush()
	if int(elapsed) == last_second:
		return
	last_second = int(elapsed)
	update_label()
	var target := mini(last_second, deadline)
	if send.is_valid() and (daily_due or target >= deadline or target - saved >= 300 or (next_activity > saved and target >= next_activity)) and last_second >= next_sync:
		flush()
		next_sync = last_second + (15 if send.call(target) else 1)

func update_label() -> void:
	if is_instance_valid(wait_label):
		wait_label.text = "Next activity in " + duration(maxi(0,next_activity-int(elapsed))) + " of play."
	if is_instance_valid(clock_label):
		clock_label.text = "Next election    /    " + duration(maxi(0, deadline - int(elapsed))) + " of play remaining"

static func duration(seconds: int) -> String:
	return "%dh %02dm %02ds" % [floori(seconds / 3600.0), (seconds / 60) % 60, seconds % 60]

static func report(state: Dictionary) -> Dictionary:
	var life = state.get("presidential_life")
	var career: Dictionary = life.get("career",{}).duplicate() if life is Dictionary else {}
	var economy = state.get("enterprise")
	if not career.is_empty() and economy is Dictionary:
		var date := Time.get_date_string_from_unix_time(int(Time.get_unix_time_from_system()) + 3600)
		career["gift_due"] = str(economy.get("paid_date","")) < date
	return career
