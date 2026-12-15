extends SceneTree

var failures := 0

func _init() -> void:
	call_deferred("_run")

func check(condition: bool, description: String) -> void:
	if not condition:
		print("FAIL ", description)
		failures += 1

func _run() -> void:
	var setup = load("res://Onboarding.tscn").instantiate()
	root.add_child(setup)
	setup.opt_flag_pattern.item_selected.emit(1)
	setup.opt_flag_primary.item_selected.emit(2)
	setup.opt_flag_secondary.item_selected.emit(4)
	setup.opt_flag_accent.item_selected.emit(5)
	setup.opt_flag_emblem.item_selected.emit(1)
	var design: Dictionary = setup.flag_preview.to_flag_data()
	check(design.accent_color == setup.flag_preview.PALETTE[5].to_html(false), "Accent selection")
	setup.free()
	var office = load("res://ExecutiveOffice.tscn").instantiate()
	root.add_child(office)
	office.poll_timer.stop()
	office.journal.set_layout(false)
	var state: Dictionary = office.latest_state.duplicate(true)
	state.flag_data = design
	state.media_reports = [{"headline":"Public report"}, {"headline":"Withheld", "is_suppressed":true}]
	state.international_news = [{"category":"Trade", "summary":"Deal signed"}]
	state.opposition_party = "Test Party"
	state.shareable_projects = [{"id":"example", "name":"Road"}]
	office.apply_state(state)
	office.dismiss_session_briefing()
	for i in 8:
		await process_frame
	check(office.study.national_standard.to_flag_data() == design, "Founding design in office")
	for field in [office.study.national_standard, office.study.republic_standard]:
		for pane in [Vector2(488,609), Vector2(752,920), Vector2(1070,1184)]:
			check(field.anchor_right * 1672 <= pane.x or field.anchor_left * 1672 >= pane.y, "Clear glass")
	var news = office.news_rail
	var copy := ""
	for label in news.find_children("*", "Label", true, false):
		copy += label.text
	check("Test Party" in copy and "Public report" in copy and "Withheld" not in copy, "Domestic press")
	check("Deal signed" in copy and "DEVELOPER" in copy, "World press")
	check(news.get_global_rect().end.y <= 1015, "News stays above dock")
	check(office.study.get_global_rect().encloses(office.left_dock.get_global_rect()), "Desk control inside study")
	office.toggle_left_dock_button.pressed.emit()
	check(office.is_left_dock_expanded(), "Open desk")
	office.toggle_left_dock_button.pressed.emit()
	check(not office.is_left_dock_expanded(), "Close desk")
	current_scene = office
	office.nav_campaign_button.pressed.emit()
	await scene_changed
	check(current_scene.section_campaign.visible, "Campaign navigation")
	current_scene.switch_to_executive_office_button.pressed.emit()
	await scene_changed
	check(current_scene.has_node("InterfaceLayer/OfficeNews"), "Return to office")
	for pair in [["nav_diplomacy_button","diplomacy"],["open_cabinet_button","cabinet"],["briefing_desk_button","briefings"],["econ_desk_link_button","economy"],["switch_to_desk_button","overview"]]:
		var source = current_scene.get(pair[0])
		if source == null:
			check(false, pair[0])
			continue
		source.pressed.emit()
		await scene_changed
		check(current_scene.get("section_" + pair[1]).visible, pair[0] + " opens " + pair[1])
		check(not current_scene.jump_cabinet_button.get_parent().visible, "No duplicate quick jumps")
		current_scene.switch_to_executive_office_button.pressed.emit()
		await scene_changed
	print("Office news failures ", failures)
	quit(failures)
