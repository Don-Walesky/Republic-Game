extends SceneTree

func _init() -> void:
	call_deferred("_check")

func _check() -> void:
	var checked := 0
	var failures := 0
	for screen in ["Auth", "Onboarding", "ExecutiveOffice", "PresidentialDesk"]:
		var scene := load("res://" + screen + ".tscn") as PackedScene
		var page := scene.instantiate() as Control
		root.add_child(page)
		await process_frame
		for item in page.find_children("*", "Control", true, false):
			var states := []
			if item is Button or item is LineEdit:
				states = ["normal", "focus"]
				if item is Button:
					states.append_array(["disabled", "pressed", "hover"])
			elif item is PanelContainer or item is Panel:
				states = ["panel"]
			elif item is ProgressBar:
				states = ["background", "fill"]
			for state in states:
				var box := item.get_theme_stylebox(state) as StyleBoxFlat
				if box == null or (box.bg_color.a == 0 and box.get_border_width_min() == 0):
					continue
				if mini(mini(box.corner_radius_top_left, box.corner_radius_top_right),
						mini(box.corner_radius_bottom_left, box.corner_radius_bottom_right)) < 5:
					printerr("Square control: ", item.get_path(), " ", state)
					failures += 1
				checked += 1
		page.free()
	print("Checked ", checked, " visible styles across four screens.")
	quit(0 if checked > 500 and failures == 0 else 1)
