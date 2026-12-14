extends SceneTree

var errors: Array[String] = []

func _init() -> void:
	call_deferred("_run")

func check(test: bool, message: String) -> void:
	if not test:
		errors.append(message)

func click(target: Control) -> void:
	var point := target.get_global_rect().get_center()
	var motion := InputEventMouseMotion.new()
	motion.position = point
	root.push_input(motion, true)
	for down in [true, false]:
		var mouse := InputEventMouseButton.new()
		mouse.button_index = MOUSE_BUTTON_LEFT
		mouse.pressed = down
		mouse.position = point
		root.push_input(mouse, true)
	await process_frame

func _run() -> void:
	var room = load("res://ExecutiveOffice.tscn").instantiate()
	room.custom_save_path = "user://study_check_" + str(Time.get_ticks_usec()) + ".json"
	room.cli_processor_override = "none"
	root.add_child(room)
	room.poll_timer.stop()
	room.dismiss_session_briefing()
	for i in 5:
		await process_frame

	await click(room.hotline_phone)
	check(room.hotline_modal.visible, "phone")
	room.close_all_modals()
	await click(room.intelligence_dossier)
	check(room.dossier_modal.visible, "briefing")
	room.close_all_modals()
	await click(room.executive_inbox)
	check(room.briefing_modal.visible, "inbox")
	room.close_all_modals()
	await click(room.diplomatic_folder)
	check(room.is_right_dock_expanded(), "diplomatic folder")
	room.collapse_all_docks()

	room.open_customisation_modal("desk_and_chair")
	var original: Dictionary = room.active_customization.installed_items.duplicate()
	var count := 0
	for category in original:
		for item in ExecutiveOfficeCatalog.get_items_by_category(category):
			count += 1
			room.preview_furniture_item(item.id)
			check(room.study.installed[category] == item.id, "preview " + item.id)
			check(room.active_customization.installed_items == original, "preview persisted")
			check(room.preview_return.visible, "preview controls")
			room.preview_return.pressed.emit()
			check(room.study.installed == original, "preview rollback")
	check(count == 18, "catalog coverage")
	room.close_all_modals()
	room.apply_state({"country_id":"study-a", "country_name":"Study A"})
	room.active_customization.owned_items.append("desk_heritage_oak")
	room.select_and_install_item("desk_heritage_oak")
	room.apply_state({"country_id":"study-b", "country_name":"Study B"})
	check(room.study.installed.desk_and_chair == "desk_mahogany_classic", "national isolation")
	room.apply_state({"country_id":"study-a", "country_name":"Study A"})
	check(room.study.installed.desk_and_chair == "desk_heritage_oak", "restoration")
	room.reset_customization_to_default()
	check(room.active_customization.owned_items.has("desk_heritage_oak"), "reset lost owned furniture")
	room.study_order = {"item_id":"desk_obsidian_modern","country_id":"study-a"}
	room._complete_study_order({"success": false})
	check(not room.active_customization.owned_items.has("desk_obsidian_modern"), "rejected order granted")
	DirAccess.remove_absolute(ProjectSettings.globalize_path(room.custom_save_path))
	room.free()
	for message in errors:
		printerr("FAIL ", message)
	print("Study checks completed. Failures: ", errors.size())
	quit(0 if errors.is_empty() else 1)
