extends SceneTree

const Profiles := preload("res://LocalProfiles.gd")
var failures := 0

func check(ok: bool, message: String) -> void:
	if not ok: failures += 1
	print("PASS " if ok else "FAIL ", message)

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
	var desk = form.coalitions
	form._select_campaign_tab("groups")
	check("1 offer" in form.btn_tab_groups.text, "Union invitation visible at launch")
	desk.negotiate("ig_unions", "counter")
	check("discount" in form.lbl_campaign_feedback.text, "Counteroffer based on trust • " + form.lbl_campaign_feedback.text)
	desk.negotiate("ig_unions", "sign")
	check(form.active_campaign_data.campaign_purse == 4900000, "Signed pilot charged once • " + form.lbl_campaign_feedback.text)
	var saved := Profiles.session(Profiles.active())
	check(saved.campaign_interest_groups[2].endorsement_status == "EndorsingPlayer", "Endorsement persisted")
	var before := float(form.active_campaign_data.campaign_polling)
	form._process(60.1)
	check(desk.pending, "Rival acts automatically without a player action")
	while desk.pending: await process_frame
	check(form.active_campaign_data.campaign_polling < before, "Poll swing • " + form.lbl_campaign_feedback.text)
	check("32.9" in form.lbl_race_thorne.text, "Real rival totals • " + form.lbl_race_thorne.text)
	check("1 offer" in form.btn_tab_groups.text, "New partnership invitation")
	desk.negotiate("ig_unions", "organise")
	check(form.active_campaign_data.campaign_purse == 4825000, "Volunteer drive spends campaign funds")
	form._on_conclude_early_pressed()
	var locked := float(form.active_campaign_data.campaign_polling)
	desk.negotiate("ig_media", "open")
	form._on_decision_clicked("dec_meet_business")
	check(form.active_campaign_data.campaign_polling == locked, "No campaigning after polls close")
	form._on_contest_election_pressed()
	check(form.active_campaign_data.election_resolved and not form.active_campaign_data.election_won, "Weak coalition loses the ballot")
	check(form.btn_assume_office.text == "Lead the opposition", "Loss offers opposition leadership")
	print("Campaign coalition failures ", failures)
	quit(failures)
