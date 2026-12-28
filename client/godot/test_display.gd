extends SceneTree

var failures := {}
func _init() -> void:
	call_deferred("_check")

func inspect(page: Control) -> void:
	await process_frame
	await process_frame
	await process_frame
	for item in page.find_children("*", "Control", true, false):
		if not item.is_visible_in_tree() or item.get_viewport() != root:
			continue
		if item is Label or item is Button or item is TextEdit or item is LineEdit or item is RichTextLabel:
			var key := "normal_font_size" if item is RichTextLabel else "font_size"
			if item.get_theme_font_size(key) < preload("res://InterfaceReadability.gd").BODY:
				failures[item.get_path()] = "Text below body size"
		var bounds: Rect2 = item.get_global_rect()
		if item is ScrollContainer and item.get_h_scroll_bar().visible:
			failures[item.name] = "scroll " + str(item.get_h_scroll_bar().max_value) + " in " + str(item.size.x)
		if item is Button or item is Label or item is LineEdit or item is PanelContainer:
			var parent: Node = item.get_parent()
			while parent and not parent is ScrollContainer:
				parent = parent.get_parent()
			var frame := Rect2(Vector2.ZERO, Vector2(1920,1080))
			if parent:
				frame = parent.get_global_rect()
			if bounds.end.x > frame.end.x + 2 or bounds.position.x < frame.position.x - 2 or (not parent and (bounds.end.y > 1082 or bounds.position.y < -2)):
				failures[item.name] = str(bounds) + " in " + str(frame)

func _check() -> void:
	for resolution in [Vector2i(800, 600), Vector2i(1280, 720), Vector2i(1366, 768),
			Vector2i(1920, 1080), Vector2i(2560, 1080), Vector2i(900, 1200)]:
		root.size = resolution
		await process_frame
		print("Testing ", root.size, " canvas ", root.get_visible_rect().size)
		if not root.get_visible_rect().size.is_equal_approx(Vector2(1920, 1080)):
			failures[str(resolution)] = "Unexpected canvas"
		await check_screens()
	for key in failures:
		print(key, " ", failures[key])
	print("Offscreen: ", failures.size())
	quit(0 if failures.is_empty() else 1)

func check_screens() -> void:
	for screen in ["Auth", "Onboarding", "ExecutiveOffice", "PresidentialDesk"]:
		var page := (load("res://" + screen + ".tscn") as PackedScene).instantiate() as Control
		root.add_child(page)
		await inspect(page)
		if screen == "Auth":
			page.get_node("MainPanel").hide()
			var online := preload("res://OnlineOffice.gd").new()
			page.add_child(online)
			await inspect(page)
			var briefing := {"name":"Test Republic", "tick":120, "timeString":"Morning", "balance":100, "approvalRating":50,
				"crises":[], "projects":[{"title":"Market road", "due":720, "temporary":false}], "infrastructure":0.3,
				"cabinet":[{"name":"Bisi Adeyemi", "portfolio":"Finance", "competence":0.91, "integrity":0.94}],
				"recent":[{"initiator":"Residents", "headline":"Petition unanswered", "approvalChange":-3}],
				"career":{"played_seconds":120,"seconds_remaining":43080,"cycle":1,"outreach_wait":0,"last_accountability":"","opposition":false,"player_support":55},
				"readiness":80, "supplies":100, "listed":true, "ruling":"Union", "seats":48,
				"standings":[{"name":"Other Republic","home":false,"strength":0.53,"relation":"AllianceOffered","incoming":"AllianceOffered"}],
				"orders":["Test supply agreement   /   Shipment 1 of 4"], "frontier":["Border dispute   /   Battle in 10 min"],
				"actions":[], "decisions":[], "lines":[], "explanation":"Awaiting report"}
			for section in ["Cabinet", "Meetings", "Enterprise", "Assembly", "Industry", "Contracts", "Defense", "Frontier", "Diplomacy", "Intelligence"]:
				briefing.actions.append({"section":section,"text":"Test action in " + section,"id":section})
			online.pending = "office"
			online._received(HTTPRequest.RESULT_SUCCESS, 200, PackedStringArray(), JSON.stringify(briefing).to_utf8_buffer())
			await inspect(page)
			if not online.content.get_children().any(func(c): return c is Label and "10 min remaining" in c.text):
				failures["project"] = "Project timer missing"
			for section in ["Standings","Districts","Works","Infrastructure","Revenue","Business","Labour","Commodities","Debt","Exchange","Banking","Housing","Healthcare","Education","Safety","Transport","Grid","Agriculture","Environment","Population","Taxation","Budget","Procurement","Enterprise","Cabinet","Meetings","Assembly","Industry","Contracts","Defense","Frontier","Diplomacy","Intelligence"]:
				var tab = online.content.find_children("*", "Button", true, false).filter(func(b): return b.text == section)
				if tab.is_empty():
					failures[section] = "Navigation missing"
				else:
					tab[0].pressed.emit()
					await inspect(page)
			online._review("example", "fund", "Fund the contract and publish the findings. ".repeat(4))
			await process_frame
			if online.confirm.get_label().get_theme_font_size("font_size") < 21:
				failures["confirm"] = "Small confirmation"
			online.confirm.hide()
		if screen == "ExecutiveOffice":
			var layer := page.get_node("InterfaceLayer")
			var nav: Rect2 = layer.get_node("NavBarPanel").get_global_rect()
			for key in ["TopBar", "LeftDock", "RightDock"]:
				if nav.intersects(layer.get_node(key).get_global_rect()):
					failures[key] = "Navigation overlap"
			for section in ["briefing","media_desk","hotline","dossier","customisation","chat_popup","command_centre","development","policy","economy","security","messages","buffs"]:
				page.close_all_modals()
				page.call("open_" + section + "_modal")
				await inspect(page)
		if screen == "Onboarding":
			var screens := page.find_children("Screen*", "VBoxContainer", true, false)
			for current in screens:
				for other in screens:
					other.visible = other == current
				await inspect(page)
		if screen == "PresidentialDesk":
			for section in 6:
				page.switch_to_section(section)
				await inspect(page)
		page.free()
