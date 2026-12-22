extends SceneTree
const Profiles := preload("res://LocalProfiles.gd")
var failures := 0
func _init() -> void:
	call_deferred("run")

func check(ok: bool, label: String) -> void:
	if not ok:
		failures += 1
		print("FAIL ", label)

func inspect_tab(tab: String) -> void:
	current_scene._select_campaign_tab(tab)
	await create_timer(0.5).timeout
	var panel = current_scene.get_node("PanelContainer")
	print(tab, " panel ", panel.get_global_rect())
	check(root.get_visible_rect().encloses(panel.get_global_rect()), tab + " fits viewport")
	for node in panel.find_children("*", "Control", true, false):
		if node.is_visible_in_tree() and (node.size.x > 1856 or node.get_global_rect().end.x > 1920):
			print(node.name, " ", node.get_global_rect(), " min ", node.get_combined_minimum_size())
	if "--capture" in OS.get_cmdline_user_args():
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("res://../../artifacts/guide-check/campaign-" + tab + ".png")

func run() -> void:
	change_scene_to_file("res://Auth.tscn")
	await scene_changed
	var error := await Profiles.launch_test(0, self)
	if not error.is_empty():
		print(error)
		quit(1)
		return
	await scene_changed
	var form = current_scene
	check(form.campaign_panel.visible and form.staff.visible, "Campaign loaded")
	check(form.decisions_box.get_child_count() > 0, "Available proposals")
	for tab in ["decisions", "groups", "opponents", "election"]:
		await inspect_tab(tab)
		check(form.get_node("PanelContainer").get_global_rect().end.x < form.staff.position.x, tab + " clears staff")
	form._select_campaign_tab("decisions")
	for i in form.staff.ROLES.size():
		form.staff.get_child(i + 1).pressed.emit()
		check(form.guide.tag.text.begins_with(form.staff.ROLES[i].to_upper()), "Speaker " + str(i))
		await process_frame
	var count: int = form.decisions_box.get_child_count()
	var buttons: Array = form.decisions_box.get_child(0).find_children("*","Button",true,false)
	check(buttons[0].get_theme_stylebox("normal").bg_color != buttons[1].get_theme_stylebox("normal").bg_color, "Action colours")
	buttons[1].pressed.emit()
	check(form.decisions_box.get_child_count() == count - 1 and form.staff.archive.visible, "Reject")
	form.staff.archive.pressed.emit()
	check(form.decisions_box.get_child_count() == count, "Restore")
	form._select_campaign_tab("election")
	form.btn_start_election.pressed.emit()
	check(form.guide.last_key == "lost" and "Short by" in form.guide.title.text, "Defeat report")
	await inspect_tab("election")
	form._select_campaign_tab("decisions")
	# A resolved election closes the campaign. Test approval in a fresh race.
	change_scene_to_file("res://Auth.tscn")
	await scene_changed
	error = await Profiles.launch_test(0, self)
	if not error.is_empty():
		print(error)
		quit(1)
		return
	await scene_changed
	form = current_scene
	form._select_campaign_tab("decisions")
	count = form.decisions_box.get_child_count()
	var before: float = form.campaign_time_remaining
	form.decisions_box.get_child(0).find_children("*","Button",true,false)[0].pressed.emit()
	check(form.decisions_box.get_child_count() == count - 1 and form.staff.last_change != "", "Approve and report")
	check(form.campaign_time_remaining <= before, "Campaign time never increases")
	await inspect_tab("decisions")
	form._select_campaign_tab("election")
	form.btn_start_election.pressed.emit()
	check(form.input_official_address.text.strip_edges() == "President Morgan", "Resumed candidate name")
	check(form.guide.last_key == "won" and "Victory" in form.guide.title.text, "Victory report")
	await inspect_tab("election")
	print("Campaign UI failures ", failures)
	quit(failures)
