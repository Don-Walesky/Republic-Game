extends SceneTree

const Profiles := preload("res://LocalProfiles.gd")
var failures := 0

func _init() -> void:
	Profiles.profile_root = "user://tests/" + Crypto.new().generate_random_bytes(12).hex_encode()
	run.call_deferred()

func check(ok: bool, label: String) -> void:
	if not ok:
		failures += 1
	print("PASS " if ok else "FAIL ", label)

func run() -> void:
	for mode in 3:
		var form = load("res://Onboarding.tscn").instantiate()
		root.add_child(form)
		form._show_stage(form.ScreenStage.LEADERSHIP)
		form._on_random_leadership_pressed()
		check(form.selected_archetypes.size() == 2, "Random leadership still available")
		form._show_stage(form.ScreenStage.DEVELOPMENT_PLANS)
		form._on_random_plans_pressed()
		check(form.selected_plans.size() == 4, "Four random promises")
		form._show_stage(form.ScreenStage.ADVISERS)
		form.active_advisers_data = {"selected_development_plan_names":["Industrialisation First"]}
		var adviser = form.lbl_general_guidance.get_parent()
		adviser.get_child(-2).button_pressed = true
		check("Industrialisation First" in adviser.get_child(-1).text, "Adviser remembers promise")
		form.road.pace.select(mode)
		form.road.launch()
		form._populate_campaign_hq_view({"campaign_time_remaining_seconds":1800, "election_resolved":false})
		form._show_stage(form.ScreenStage.CAMPAIGN_HQ)
		check(form.campaign_panel.visible and form.campaign_timer_active == (mode != 0), "Campaign pace %d" % mode)
		check(form.campaign_time_remaining == (900 if mode == 2 else 1800), "Time budget %d" % mode)
		form._on_assume_office_pressed()
		check(form.campaign_panel.visible and not form.btn_assume_office.visible, "No office before election")
		if mode == 0:
			form.road.skip.pressed.emit()
			check(form.campaign_timer_active and not form.road.skip.visible, "Skip guidance starts the clock")
		form._populate_campaign_hq_view({"election_resolved":true, "election_won":false, "election_tally":42.0, "election_breakdown":{"Player":42.0,"Rival":58.0}})
		check(not form.campaign_timer_active and form.btn_assume_office.text == "Lead the opposition" and not form.card_executive_address.visible, "Loss leads to opposition")
		form.queue_free()
		await process_frame
	print("Road to Power failures ", failures)
	quit(failures)
