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
		form.back_button.pressed.emit()
		check(form.register_panel.visible and form.input_email.text == email and form.btn_register.disabled, "Back to registered details")
		form.forward_button.pressed.emit()
		check(form.verify_panel.visible, "Continue after registration review")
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
		form = current_scene
		form._on_proceed_leadership_pressed()
		form.road.start_quiz()
		form.road.quiz.get_child(3).pressed.emit()
		form.road.quiz.get_child(4).pressed.emit()
		form.road.quiz.get_child(4).pressed.emit()
		check(form.selected_archetypes == ["technocrat", "visionary"], "Interview suggests two traits")
		form.road.start_quiz()
		form.back_button.pressed.emit()
		check(form.leadership_panel.visible and form.selected_archetypes.size() == 2, "Cancel interview without losing choices")
		form._on_confirm_leadership_pressed()
		form._on_plan_clicked("industrialisation_first",form.btn_plan_1)
		form._on_plan_clicked("agricultural_transformation",form.btn_plan_2)
		form._on_plan_clicked("technology_and_innovation",form.btn_plan_3)
		form._on_plan_clicked("infrastructure_revolution",form.btn_plan_4)
		form.back_button.pressed.emit()
		check(form.leadership_panel.visible and form.selected_archetypes.size() == 2, "Back to leadership")
		form._on_confirm_leadership_pressed()
		check(form.plans_panel.visible and form.selected_plans.size() == 4, "Back retains plans")
		form._on_confirm_plans_pressed()
		form._on_proceed_phase4_pressed()
		form._on_confirm_advisers_pressed()
		check(form.campaign_panel.visible,"Founding campaign opens before government")
		check(form.road.actions_left == 3 and not form.campaign_timer_active, "First campaign starts untimed")
		form.back_button.pressed.emit()
		check(form.advisers_panel.visible and form.btn_confirm_advisers.disabled, "Back to council review")
		form.forward_button.pressed.emit()
		check(form.campaign_panel.visible and not form.campaign_timer_active, "Review preserves the guided clock")
		form._on_decision_clicked("dec_meet_business")
		check(form.road.actions_left == 2, "Campaign action advances the introduction")
		change_scene_to_file("res://Auth.tscn")
		await scene_changed
		current_scene.btn_resume_session.pressed.emit()
		await scene_changed
		# Campaign restoration runs deferred after the scene enters the tree.
		await process_frame
		form = current_scene
		check(form.campaign_panel.visible and form.road.actions_left == 2 and not form.campaign_timer_active, "Resume guided campaign before election")
		form._on_decision_clicked("dec_meet_labor")
		form._on_decision_clicked("dec_media_blitz")
		check(form.campaign_timer_active and form.road.actions_left == 0, "Three actions start the campaign clock")
		form._on_contest_election_pressed()
		check(form.active_campaign_data.get("election_resolved",false),"Founding ballot resolved")
		form._on_assume_office_pressed()
		for frame in 8:
			await process_frame
		check(current_scene != form and current_scene.has_node("OfficeEnvironment"),"Enter the national game after the founding ballot")
		var first := Profiles.session(Profiles.active())
		check(first.get("onboarding_step","") == "InOffice","First term recorded")
		check(first.get("election_resolved",false),"Founding result persists")
		check(first.get("enterprise",{}).get("paid_date") == first.get("enterprise",{}).get("independence"),"Founding gift on Independence Day")
		if current_scene.has_node("OfficeEnvironment"):
			var clock = current_scene.playing
			check(clock.enabled and clock.deadline == 18000000, "Play clock starts on first term")
			clock.advance(18000000.0)
			var until := Time.get_ticks_msec() + 20000
			while not current_scene.office_directive_id.is_empty() and Time.get_ticks_msec() < until:
				await create_timer(0.15).timeout
			check(current_scene.journal.career().get("cycle") == 2, "First recurring ballot through desktop CLI")
			check(current_scene.journal.page == "Election", "Scheduled result opens the broadcast")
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
				check(int(data.presidential_life.career.seconds_remaining) == 18000000, "Full playing-time election cycle")
				check(data.shareable_projects.size() == [0, 0, 2, 5][i], "Completed projects")
				check(data.cabinet.filter(func(seat): return seat.is_appointed).size() == [0, 0, 3, 9][i], "Minister appointments")
				check(current_scene.latest_state.get("country_name") == "Republic of Neravia" and data.onboarding_step == "InOffice", "Office ready")
			await process_frame
	print("Finished onboarding checks ", failures)
	quit(failures)
