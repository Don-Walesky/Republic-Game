extends SceneTree

const Profiles := preload("res://LocalProfiles.gd")
var failures := 0

func _init() -> void:
	preload("res://LocalProfiles.gd").profile_root = "user://tests/" + Crypto.new().generate_random_bytes(12).hex_encode()
	call_deferred("_run")

func check(ok: bool, label: String) -> void:
	print("PASS " if ok else "FAIL ", label)
	if not ok:
		failures += 1

func _run() -> void:
	change_scene_to_file("res://Auth.tscn")
	await scene_changed
	var auth = current_scene
	auth.input_email.text = Profiles.TEST_EMAIL
	auth.btn_email_login.pressed.emit()
	check(auth.get_node("MainPanel/VBox/StartingScenarios").visible, "Tester menu")
	auth.btn_go_to_sign_up.pressed.emit()
	await scene_changed
	var form = current_scene
	var email := "alex" + Crypto.new().generate_random_bytes(5).hex_encode() + "@example.test"
	form.input_first_name.text = "Alex"
	form.input_last_name.text = "Morgan"
	form.input_username.text = "alexm"
	form.input_email.text = email
	form.btn_register.pressed.emit()
	check(form.verify_panel.visible, "Registration " + form.lbl_register_feedback.text)
	if form.verify_panel.visible:
		change_scene_to_file("res://Auth.tscn")
		await scene_changed
		current_scene.btn_resume_session.pressed.emit()
		await scene_changed
		form = current_scene
		check(form.verify_panel.visible and not form.verification_token.is_empty(), "Resume pending verification")
		form.btn_verify_email_action.pressed.emit()
		check(form.name_panel.visible, "Verify " + form.lbl_verify_feedback.text)
		change_scene_to_file("res://Auth.tscn")
		await scene_changed
		current_scene.btn_resume_session.pressed.emit()
		await scene_changed
		form = current_scene
		check(form.name_panel.visible, "Resume verified account before founding")
		form.input_country_name.text = "Republic of Neravia"
		form._on_confirm_founding_pressed()
		check(form.confirmed_panel.visible, "Founding " + form.lbl_name_feedback.text)
		change_scene_to_file("res://Auth.tscn")
		await scene_changed
		current_scene.input_email.text = email
		current_scene.btn_email_login.pressed.emit()
		await scene_changed
		check(current_scene.confirmed_panel.visible, "Return to own country")
	for i in 4:
		change_scene_to_file("res://Auth.tscn")
		await scene_changed
		var error := await Profiles.launch_test(i, self)
		check(error.is_empty(), Profiles.STAGES[i] + " " + error)
		if error.is_empty():
			await scene_changed
			var data := Profiles.session(Profiles.active())
			print("Stage ", data.get("onboarding_step"), " day ", data.get("simulation_day"), " treasury ", data.get("treasury_balance"))
			if i == 0:
				check(current_scene.get_node("PanelContainer/VBox/ScreenCampaignHq").visible and data.get("campaign_purse", 0) > 0, "Campaign ready")
			else:
				check(int(data.next_election_day) > int(data.simulation_day), "Future election")
				check(data.shareable_projects.size() == [0, 0, 2, 5][i], "Completed projects")
				check(data.cabinet.filter(func(seat): return seat.is_appointed).size() == [0, 0, 3, 9][i], "Minister appointments")
				check(current_scene.latest_state.get("country_name") == "Republic of Neravia" and data.onboarding_step == "InOffice", "Office ready")
			await process_frame
	print("Finished onboarding checks ", failures)
	quit(failures)
