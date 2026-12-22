extends SceneTree

const Prefs := preload("res://InterfacePreferences.gd")
var failures := 0

func _init() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failures += 1
		print("FAIL ",message)

func run() -> void:
	var saved := ConfigFile.new()
	var existed := saved.load(Prefs.PATH) == OK
	for screen in ["Auth", "Onboarding", "ExecutiveOffice", "PresidentialDesk"]:
		var scene = load("res://" + screen + ".tscn").instantiate()
		root.add_child(scene)
		await process_frame
		await process_frame
		var settings = scene.find_child("DisplayModeButton", true, false)
		check(settings != null, screen)
		if screen != "Auth":
			check(settings.zoom == 1.3 and settings.filter_layer.visible and Prefs.reduced, "Restore in " + screen)
		settings.pressed.emit()
		await process_frame
		check(settings.dialog.visible, "Open")
		settings.choices[1].pressed.emit()
		check(settings.zoom == 1.15, "Large")
		settings.choices[2].pressed.emit()
		settings.contrast.button_pressed = true
		settings.reduced.button_pressed = true
		settings.dialog.hide()
		settings._move_to(Vector2(5000,5000))
		var size := root.get_visible_rect().size
		check((root.global_canvas_transform * size).is_equal_approx(size), "Reach lower right")
		settings._move_to(Vector2.ZERO)
		check(root.global_canvas_transform.origin == Vector2.ZERO, "Reach upper left")
		var key := InputEventKey.new()
		key.keycode = KEY_RIGHT
		key.alt_pressed = true
		key.pressed = true
		settings._input(key)
		check(settings.pan.x > 0, "Keyboard pan")
		var drag := InputEventScreenDrag.new()
		drag.index = 1
		drag.relative = Vector2(-50, -50)
		settings._input(drag)
		check(settings.pan.y > 0, "Touch pan")
		Prefs.loaded = false
		Prefs.percent = 100
		Prefs.contrast = false
		Prefs.reduced = false
		Prefs.load_once()
		check(Prefs.percent == 130, "Saved size")
		if screen == "PresidentialDesk":
			settings.dialog.custom_action.emit(&"reset")
			check(root.global_canvas_transform == Transform2D.IDENTITY and not Prefs.reduced and not Prefs.contrast, "Reset")
		scene.free()
	if existed:
		saved.save(Prefs.PATH)
	else:
		DirAccess.remove_absolute(ProjectSettings.globalize_path(Prefs.PATH))
	print("Settings failures ", failures)
	quit(failures)
