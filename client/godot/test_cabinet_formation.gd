extends SceneTree

const Profiles := preload("res://LocalProfiles.gd")
var failures := 0
var book

func check(ok: bool, title: String) -> void:
	if not ok: failures += 1
	print("PASS " if ok else "FAIL ", title)

func press(prefix: String) -> bool:
	for control in book.body.find_children("*", "Button", true, false):
		if control.text.trim_prefix("✓  ").begins_with(prefix) and not control.disabled:
			control.pressed.emit()
			return true
	check(false, "Missing action " + prefix + " on " + book.page + " " + book.notice.text)
	return false

func order(prefix: String, approve := "Authorize") -> void:
	if not press(prefix): return
	if prefix == "Instant":
		check(book.page == "Review decision" and "Approval" in book.body.get_child(2).text, "Gem benefits shown before expense")
	if not press(approve): return
	var until := Time.get_ticks_msec() + 35000
	while not current_scene.office_directive_id.is_empty() and Time.get_ticks_msec() < until:
		await create_timer(0.15).timeout
	print(book.notice.text)

func _init() -> void:
	Profiles.profile_root = "user://tests/" + Crypto.new().generate_random_bytes(12).hex_encode()
	run.call_deferred()

func run() -> void:
	change_scene_to_file("res://Auth.tscn")
	await scene_changed
	var error := await Profiles.launch_test(0, self)
	if not error.is_empty():
		check(false, error)
		quit(1)
		return
	await scene_changed
	var form = current_scene
	form._on_decision_clicked("dec_meet_business")
	form._on_decision_clicked("dec_meet_labor")
	form._on_contest_election_pressed()
	if not form.active_campaign_data.get("election_won", false):
		check(false, "Founding election victory")
		quit(1)
		return
	form._on_assume_office_pressed()
	await scene_changed
	for i in 6: await process_frame
	book = current_scene.journal
	check(book.page == "Appointments" and book.shade.visible, "First win opens appointments")
	if not book.state.has("cabinet_formation"):
		check(false, "Missing appointment report")
		quit(1)
		return
	for seat in ["Finance", "Interior", "Health", "Infrastructure", "Education"]:
		book.appointments(seat)
		var before := int(book.state.cabinet_formation.free)
		await order("Appoint free")
		check(book.state.cabinet_formation.free == before - 1, seat + " commissioned free")
	book.appointments("Defense")
	await order("Nominate")
	check(book.state.cabinet_formation.portfolio == "Defense", "Sixth candidate under review")
	await order("Finish hearing")
	check(book.state.cabinet_formation.speed_ups == 0 and book.state.cabinet_formation.portfolio == "Defense", "Speed-up leaves final signature")
	await order("Confirm appointment")
	check(book.state.cabinet_formation.portfolio == "", "Presidential signature")
	book.appointments("Resources")
	var balance := int(book.state.cabinet_formation.gems)
	await order("Instant", "Spend 25 gems")
	var saved := Profiles.session(Profiles.active())
	check(saved.cabinet_formation.gems == balance - 25 and saved.cabinet_formation.free == 0, "Gem purchase saved")
	print("Cabinet formation failures ", failures)
	quit(failures)
