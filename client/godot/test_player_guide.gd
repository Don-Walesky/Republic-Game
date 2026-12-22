extends SceneTree

var failures := 0

func _init() -> void:
	call_deferred("run")

func check(ok: bool, label: String) -> void:
	if not ok:
		failures += 1
		print("FAIL ", label)

func capture(label: String) -> void:
	await create_timer(0.55).timeout
	if "--capture" in OS.get_cmdline_user_args():
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("res://../../artifacts/guide-check/" + label + ".png")

func run() -> void:
	change_scene_to_file("res://Auth.tscn")
	await scene_changed
	await capture("auth")
	check(current_scene.guide.card.visible, "Guide on arrival")
	current_scene.btn_go_to_sign_up.pressed.emit()
	await scene_changed
	var form = current_scene
	await capture("register")
	check(form.guide.last_key == "Register", "Guide follows registration")
	form.guide.point()
	check(form.guide.marker.visible and not form.guide.card.visible, "Locate a control")
	form._show_stage(form.ScreenStage.COUNTRY_NAME)
	check(form.guide.target == form.input_country_name, "Country name target")
	form._show_stage(form.ScreenStage.CAMPAIGN_HQ)
	form._on_campaign_timer_completed()
	check(form.guide.target == form.btn_tab_election, "Voting opens")
	form.guide.campaign({"election_resolved":true, "election_won":true})
	check(form.guide.target == form.btn_assume_office, "Election won")
	change_scene_to_file("res://ExecutiveOffice.tscn")
	await scene_changed
	var office = current_scene
	office.poll_timer.stop()
	var guide = office.guide
	var state: Dictionary = office.latest_state.duplicate(true)
	state.active_crisis = "Flooding"
	office.apply_state(state)
	await capture("office")
	check(guide.card.size.y < 400, "Compact guide")
	check(guide.target == office.nav_briefings_button, "Crisis target")
	guide.dismiss()
	office.apply_state(state.duplicate(true))
	check(not guide.card.visible, "Polling does not reopen dismissed tips")
	guide.replay()
	guide.point()
	await capture("point")
	var key := InputEventKey.new()
	key.keycode = KEY_F1
	key.pressed = true
	guide._unhandled_key_input(key)
	check(guide.card.visible, "F1 replays current guidance")
	guide._unhandled_key_input(key)
	check(not guide.card.visible, "F1 hides the guide")
	var update := state.duplicate(true)
	update.active_crisis = "None"
	update.pending_decision = "Budget review"
	guide.office(update, state)
	check(guide.last_key == "decisionBudget review", "New decision after crisis")
	var recovery := update.duplicate(true)
	recovery.pending_decision = ""
	recovery.approval_rating = 35
	update.approval_rating = 60
	guide.office(recovery, update)
	check(guide.target == office.nav_economy_button, "Approval drop")
	var build := recovery.duplicate(true)
	build.active_project = "National highway"
	guide.office(build, recovery)
	check(guide.target == office.btn_nav_development, "Construction begins")
	office.trigger_project_completion("National highway")
	check(guide.title.text == "Project complete", "Construction complete")
	office.journal.set_layout(false)
	await process_frame
	await process_frame
	await process_frame
	var room: Rect2 = office.get_node("OfficeEnvironment").get_global_rect()
	check(office.nav_bar_panel.get_global_rect().end.y <= room.end.y + 1, "Rail above dock")
	check(office.nav_bar_panel.get_global_rect().end.x <= room.position.x, "Rail fits")
	check(office.bottom_dock.get_global_rect().position.y >= room.end.y, "Dock fits")
	for row in [office.nav_overview_button.get_parent(), office.btn_nav_overview.get_parent()]:
		for button in row.get_children():
			check(button.icon != null and button.get_global_rect().end.x <= 1920 and button.get_global_rect().end.y <= 1080, button.name)
	office.btn_nav_development.pressed.emit()
	check(office.btn_nav_development.icon == office.btn_nav_development.get_meta("selected_icon"), "Active icon")
	office.nav_campaign_button.pressed.emit()
	await scene_changed
	await capture("desk")
	check(current_scene.guide.title.text == "Campaign & Elections", "Desk guide")
	print("Guide failures ", failures)
	quit(failures)
