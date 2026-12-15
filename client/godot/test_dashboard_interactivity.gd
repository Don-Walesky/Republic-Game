extends SceneTree

## Automated Headless Verification Suite for Republic:
## Comprehensive Dashboard & User Interface Interactivity Audit
##
## Validates:
## 1. TopBar Time Speed Controls (Pause, Play 1x, Fast 2x) & Visual Active State Feedback.
## 2. TopBar HUD Telemetry Cards (Treasury, Approval, Stability, Economy/Defcon, President Mandate).
## 3. Floating Telemetry Deck Cards (Yield, Tax, Capacity, Welfare, Decisions).
## 4. RightDock Events "View All →" and Objectives Card Navigation.
## 5. BottomDock "Projects" Button Navigation to Infrastructure Development.
## 6. All 9 Executive Cabinet Portfolios have active "Appoint / Reassign" buttons and candidate commissioning.
## 7. Office rail and bottom navigation routing.

func _init() -> void:
	run.call_deferred()

func run() -> void:
	print("==============================================================")
	print("   REPUBLIC - DASHBOARD INTERACTIVITY VERIFICATION SUITE      ")
	print("==============================================================")

	var scene_res := load("res://ExecutiveOffice.tscn")
	if scene_res == null:
		printerr("[FAIL]: Failed to load res://ExecutiveOffice.tscn")
		quit(1)
		return

	var office = scene_res.instantiate()
	if office == null:
		printerr("[FAIL]: Failed to instantiate ExecutiveOffice node")
		quit(1)
		return

	office.cli_processor_override = "none"
	root.add_child(office)
	office.playing.enabled = false
	office.journal.set_layout(false)
	office.journal.sync({"country_name":"Nav test"})
	office._init_controls()
	office._connect_signals()
	office._apply_tooltips()
	office._update_speed_controls_ui()

	var t1 := test_time_speed_controls(office)
	print("Test 1 (TopBar Speed Controls - Pause/Play/Fast): ", "PASS" if t1 else "FAIL")

	var t2 := test_topbar_metric_cards_interactivity(office)
	print("Test 2 (TopBar Metric Cards Direct Inspection): ", "PASS" if t2 else "FAIL")

	var t3 := test_topbar_country_metrics_and_scenery(office)
	print("Test 3 (TopBar Country Metrics & Scenery Wealth Scaling): ", "PASS" if t3 else "FAIL")

	var t4 := test_right_dock_events_and_objectives(office)
	print("Test 4 (RightDock Events View-All & Objectives): ", "PASS" if t4 else "FAIL")

	var t5 := test_bottom_dock_projects_button(office)
	print("Test 5 (BottomDock Projects Button Navigation): ", "PASS" if t5 else "FAIL")

	var t6 := test_all_nine_cabinet_portfolio_appointments(office)
	print("Test 6 (All 9 Cabinet Portfolio Commissioning): ", "PASS" if t6 else "FAIL")

	var t7 := test_bottom_navigation_destinations(office)
	print("Test 7 (Distinct office destinations): ", "PASS" if t7 else "FAIL")

	office.queue_free()

	if t1 and t2 and t3 and t4 and t5 and t6 and t7:
		print("==============================================================")
		print("   ALL DASHBOARD INTERACTIVITY TESTS PASSED (7/7)            ")
		print("==============================================================")
		quit(0)
	else:
		printerr("[FAIL]: One or more dashboard interactivity tests failed.")
		quit(1)

func _simulate_card_click(card: Control) -> void:
	if card == null: return
	var ev := InputEventMouseButton.new()
	ev.button_index = MOUSE_BUTTON_LEFT
	ev.pressed = true
	ev.position = Vector2(5, 5)
	card.gui_input.emit(ev)

func test_time_speed_controls(office) -> bool:
	# Verify speed pause button
	if office.speed_pause_btn == null or office.speed_play_btn == null or office.speed_fast_btn == null:
		printerr("[FAIL]: Speed buttons missing on TopBar")
		return false

	# 1. Test Pause
	office.speed_pause_btn.emit_signal("pressed")
	if office.simulation_speed != 0:
		printerr("[FAIL]: Simulation speed not 0 after pause. Got: ", office.simulation_speed)
		return false
	if office.poll_timer and not office.poll_timer.paused:
		printerr("[FAIL]: Poll timer not paused when speed is 0")
		return false
	if not office.status_ticker_label.text.contains("PAUSED"):
		printerr("[FAIL]: Status ticker did not announce PAUSED")
		return false

	# 2. Test Play (1x)
	office.speed_play_btn.emit_signal("pressed")
	if office.simulation_speed != 1:
		printerr("[FAIL]: Simulation speed not 1 after play. Got: ", office.simulation_speed)
		return false
	if office.poll_timer and office.poll_timer.paused:
		printerr("[FAIL]: Poll timer remained paused when speed set to 1")
		return false

	# 3. Test Fast (2x)
	office.speed_fast_btn.emit_signal("pressed")
	if office.simulation_speed != 2:
		printerr("[FAIL]: Simulation speed not 2 after fast. Got: ", office.simulation_speed)
		return false
	if not office.status_ticker_label.text.contains("2.0x"):
		printerr("[FAIL]: Status ticker did not announce 2.0x")
		return false

	# Return to 1x
	office.speed_play_btn.emit_signal("pressed")
	return true

func test_topbar_metric_cards_interactivity(office) -> bool:
	office.close_all_modals()

	var seen := []
	for title in office.journal.REPORTS:
		var report = office.journal.REPORTS[title]
		var card = office.get(report.card)
		if card == null or report.card in seen:
			return false
		seen.append(report.card)
		_simulate_card_click(card)
		if not office.journal.shade.visible or office.journal.page != title or office.journal.body.get_child_count() < 4:
			printerr("Missing indicator report ", title)
			return false
		office.journal.close()
	return seen.size() == 11

func test_topbar_country_metrics_and_scenery(office) -> bool:
	# 4. Confirm FloatingTelemetryDeck removed from dashboard
	var floating_deck: Node = office.get_node_or_null("InterfaceLayer/FloatingTelemetryDeck")
	if floating_deck != null and (floating_deck is CanvasItem and floating_deck.visible):
		printerr("[FAIL]: FloatingTelemetryDeck should be removed or hidden from dashboard")
		return false

	# 5. Confirm standing office flag standard exists
	if office.office_flag_banner == null:
		printerr("[FAIL]: Standing office flag standard banner not found in OfficeEnvironment")
		return false

	# 6. Confirm capital window scenery wealth scaling
	if office.city_scenery == null:
		printerr("[FAIL]: City scenery not found")
		return false
	office.city_scenery.set_wealth_metrics(50000000.0, 100.0)
	if not is_equal_approx(office.city_scenery.wealth_level, 1.0):
		printerr("[FAIL]: Expected baseline wealth_level 1.0 on winning first election, got: ", office.city_scenery.wealth_level)
		return false

	return true

func test_right_dock_events_and_objectives(office) -> bool:
	office.close_all_modals()

	if not office.events_view_all.pressed.is_connected(office._on_events_view_all_pressed):
		return false
	_simulate_card_click(office.card_objectives)
	var opened: bool = office.journal.page == "National objectives"
	office.journal.close()
	return opened

func test_bottom_dock_projects_button(office) -> bool:
	office.close_all_modals()

	if office.open_projects_button == null:
		printerr("[FAIL]: open_projects_button node not found")
		return false
	office.open_projects_button.emit_signal("pressed")
	if office.development_modal == null or not office.development_modal.visible:
		printerr("[FAIL]: Pressing OpenProjectsButton did not open DevelopmentModal")
		return false
	office.close_all_modals()
	return true

func test_all_nine_cabinet_portfolio_appointments(office) -> bool:
	office.close_all_modals()

	var portfolios := [
		{"name": "Finance", "btn": office.appoint_finance_button},
		{"name": "Defense", "btn": office.appoint_defense_button},
		{"name": "ForeignAffairs", "btn": office.appoint_foreign_affairs_button},
		{"name": "Interior", "btn": office.appoint_interior_button},
		{"name": "Health", "btn": office.appoint_health_button},
		{"name": "Infrastructure", "btn": office.appoint_infrastructure_button},
		{"name": "Education", "btn": office.appoint_education_button},
		{"name": "OilAndGas", "btn": office.appoint_oil_and_gas_button},
		{"name": "Resources", "btn": office.appoint_resources_button}
	]

	for p in portfolios:
		var pname: String = p["name"]
		var btn: Button = p["btn"]
		if btn == null:
			printerr("[FAIL]: Appoint button for portfolio '", pname, "' is null")
			return false

		office.close_all_modals()
		btn.emit_signal("pressed")

		if office.cabinet_appointment_modal == null or not office.cabinet_appointment_modal.visible:
			printerr("[FAIL]: Appoint button for '", pname, "' did not open CabinetAppointmentModal")
			return false

		if office.current_appointment_portfolio != pname:
			printerr("[FAIL]: Current appointment portfolio mismatch. Expected: ", pname, ", Got: ", office.current_appointment_portfolio)
			return false

		if not office.CANDIDATE_DEFINITIONS.has(pname):
			printerr("[FAIL]: CANDIDATE_DEFINITIONS missing portfolio '", pname, "'")
			return false

		# Verify candidate definitions have technocrat, loyalist, dismiss
		var pdefs: Dictionary = office.CANDIDATE_DEFINITIONS[pname]
		if not pdefs.has("technocrat") or not pdefs.has("loyalist") or not pdefs.has("dismiss"):
			printerr("[FAIL]: Portfolio '", pname, "' is missing candidate types in CANDIDATE_DEFINITIONS")
			return false

	office.close_all_modals()
	return true

func test_bottom_navigation_destinations(office) -> bool:
	office.close_all_modals()

	for duplicate in [office.btn_nav_overview, office.btn_nav_government, office.btn_nav_economy, office.btn_nav_diplomacy]:
		if duplicate.visible:
			return false
	office.nav_cabinet_button.pressed.emit()
	if office.journal.page != "Cabinet" or not office.journal.shade.visible:
		return false
	office.journal.close()
	var nav_tests := [
		{"btn": office.nav_overview_button, "sec": office.Section.OVERVIEW},
		{"btn": office.nav_economy_button, "sec": office.Section.ECONOMY},
		{"btn": office.nav_briefings_button, "sec": office.Section.BRIEFINGS},
		{"btn": office.nav_customise_button, "sec": office.Section.CUSTOMISE},
		{"btn": office.btn_nav_policy, "sec": office.Section.POLICY},
		{"btn": office.btn_nav_development, "sec": office.Section.DEVELOPMENT},
		{"btn": office.btn_nav_security, "sec": office.Section.SECURITY},
		{"btn": office.btn_nav_messages, "sec": office.Section.MESSAGES},
		{"btn": office.btn_nav_buffs, "sec": office.Section.BUFFS},
		{"btn": office.btn_nav_command, "sec": office.Section.COMMAND_CENTRE}
	]

	for nt in nav_tests:
		var btn: Button = nt["btn"]
		var expected_sec = nt["sec"]
		if btn == null:
			printerr("[FAIL]: Nav button missing for section: ", expected_sec)
			return false

		btn.emit_signal("pressed")
		if office.active_nav_section != expected_sec:
			printerr("[FAIL]: active_nav_section mismatch for ", expected_sec, ". Got: ", office.active_nav_section)
			return false

	office.close_all_modals()
	return true

