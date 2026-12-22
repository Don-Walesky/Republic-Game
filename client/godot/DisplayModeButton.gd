extends Button

const Prefs := preload("res://InterfacePreferences.gd")
var dialog := AcceptDialog.new()
var choices: Array[Button] = []
var contrast := CheckButton.new()
var reduced := CheckButton.new()
var full := CheckButton.new()
var status := Label.new()
var filter_layer := CanvasLayer.new()
var pan := Vector2.ZERO
var zoom := 1.0
var edge_pan := false

static var _restore_mode := Window.MODE_WINDOWED
static var _initial_fit_done := false

func _ready() -> void:
	name = "DisplayModeButton"
	add_theme_font_size_override("font_size", 21)
	custom_minimum_size = Vector2(126, 32)
	size_flags_vertical = Control.SIZE_SHRINK_CENTER
	Prefs.load_once()
	text = "Settings"
	tooltip_text = "Interface settings (F10) · Fullscreen (F11)"
	pressed.connect(open_settings)
	_build_dialog()
	_build_filter()
	var window := get_window()
	if not _initial_fit_done and DisplayServer.get_name() != "headless" and not OS.has_feature("web"):
		_initial_fit_done = true
		if window.mode == Window.MODE_WINDOWED and not window.is_embedded():
			var work := DisplayServer.screen_get_usable_rect(window.current_screen)
			var available := work.size - Vector2i(40, 80)
			var ratio := minf(available.x / float(window.size.x), available.y / float(window.size.y))
			if ratio > 0.0 and ratio < 1.0:
				window.size = Vector2i(Vector2(window.size) * ratio)
				window.position = work.position + (work.size - window.size) / 2
	if Prefs.fullscreen and not OS.has_feature("web") and DisplayServer.get_name() != "headless" and not _is_fullscreen():
		window.mode = Window.MODE_FULLSCREEN
	window.size_changed.connect(_sync)
	window.gui_focus_changed.connect(_follow_focus)
	_apply()
	_sync()

func _is_fullscreen() -> bool:
	return get_window().mode in [Window.MODE_FULLSCREEN, Window.MODE_EXCLUSIVE_FULLSCREEN]

func toggle_fullscreen() -> void:
	var window := get_window()
	if _is_fullscreen():
		window.mode = _restore_mode
	else:
		_restore_mode = Window.MODE_MAXIMIZED if window.mode == Window.MODE_MAXIMIZED else Window.MODE_WINDOWED
		window.mode = Window.MODE_FULLSCREEN
	Prefs.fullscreen = _is_fullscreen()
	_save()
	_sync()

func _input(event: InputEvent) -> void:
	if zoom > 1.0 and not dialog.visible:
		if event is InputEventMouseMotion:
			edge_pan = event.device != InputEvent.DEVICE_ID_EMULATION
		elif event is InputEventScreenDrag and event.index == 1:
			edge_pan = false
			_move_to(pan - event.relative * zoom)
			get_viewport().set_input_as_handled()
		elif event is InputEventKey and event.pressed:
			edge_pan = false
			if event.alt_pressed:
				var directions := {KEY_LEFT: Vector2.LEFT, KEY_RIGHT: Vector2.RIGHT, KEY_UP: Vector2.UP, KEY_DOWN: Vector2.DOWN}
				if directions.has(event.keycode):
					_move_to(pan + directions[event.keycode] * 96)
					get_viewport().set_input_as_handled()
					return
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_F10:
			get_viewport().set_input_as_handled()
			open_settings()
		elif event.keycode == KEY_F11 or (event.alt_pressed and event.keycode == KEY_ENTER):
			get_viewport().set_input_as_handled()
			toggle_fullscreen()

func _build_dialog() -> void:
	dialog.title = "Interface settings"
	dialog.exclusive = true
	dialog.unresizable = true
	dialog.ok_button_text = "Done"
	add_child(dialog)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 16)
	dialog.add_child(box)
	var heading := Label.new()
	heading.text = "Interface size"
	heading.add_theme_font_size_override("font_size", 30)
	box.add_child(heading)
	var row := HBoxContainer.new()
	box.add_child(row)
	for percent in Prefs.SCALES:
		var option := Button.new()
		option.toggle_mode = true
		option.text = "%s  %d%%" % [{100:"Standard",115:"Large",130:"Extra large"}[percent],percent]
		option.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		option.custom_minimum_size.y = 60
		option.pressed.connect(_scale_to.bind(percent))
		choices.append(option)
		row.add_child(option)
	contrast.text = "High contrast"
	reduced.text = "Reduce motion"
	full.text = "Fullscreen    (F11)"
	for control in [contrast, reduced, full]:
		control.custom_minimum_size.y = 58
		box.add_child(control)
	contrast.toggled.connect(func(value): Prefs.contrast = value; _changed())
	reduced.toggled.connect(func(value): Prefs.reduced = value; _changed())
	full.pressed.connect(toggle_fullscreen)
	status.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	status.custom_minimum_size.x = 720
	box.add_child(status)
	dialog.add_button("Restore defaults", true, "reset")
	dialog.custom_action.connect(func(action):
		if action == &"reset":
			Prefs.contrast = false
			Prefs.reduced = false
			if _is_fullscreen():
				toggle_fullscreen()
			Prefs.fullscreen = false
			_scale_to(100))
	dialog.window_input.connect(func(event):
		if event is InputEventKey and event.pressed and not event.echo:
			if event.keycode == KEY_F10:
				dialog.hide()
			elif event.keycode == KEY_F11:
				toggle_fullscreen())

func _build_filter() -> void:
	filter_layer.layer = 120
	add_child(filter_layer)
	var rect := ColorRect.new()
	rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	filter_layer.add_child(rect)
	rect.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var material := ShaderMaterial.new()
	material.shader = Shader.new()
	material.shader.code = """
shader_type canvas_item;
uniform sampler2D screen : hint_screen_texture, filter_nearest, repeat_disable;
void fragment() {
	vec4 pixel = textureLod(screen, SCREEN_UV, 0.0);
	COLOR = vec4(clamp((pixel.rgb - vec3(0.5)) * 1.55 + vec3(0.5), vec3(0.0), vec3(1.0)), pixel.a);
}"""
	rect.material = material

func open_settings() -> void:
	_sync()
	edge_pan = false
	dialog.popup_centered(Vector2i(820, 560))
	choices[Prefs.SCALES.find(Prefs.percent)].grab_focus()

func _sync() -> void:
	for i in choices.size():
		choices[i].set_pressed_no_signal(Prefs.SCALES[i] == Prefs.percent)
	contrast.set_pressed_no_signal(Prefs.contrast)
	reduced.set_pressed_no_signal(Prefs.reduced)
	full.set_pressed_no_signal(_is_fullscreen())

func _scale_to(percent: int) -> void:
	Prefs.percent = percent
	_changed()

func _changed() -> void:
	_apply()
	_save()

func _save() -> void:
	if Prefs.save() != OK:
		status.text = "Settings applied for this session. Could not save on this device."

func _apply() -> void:
	filter_layer.visible = Prefs.contrast
	zoom = Prefs.percent / 100.0
	status.text = "Pan with the pointer at an edge, Alt + arrows or a two-finger drag. Tab follows controls. F10 opens settings."
	_move_to(pan)
	set_process(zoom > 1.0)
	_sync()

func _move_to(offset: Vector2) -> void:
	var viewport := get_viewport()
	pan = offset.clamp(Vector2.ZERO, viewport.get_visible_rect().size * (zoom - 1.0))
	viewport.global_canvas_transform = Transform2D(0, Vector2.ONE * zoom, 0, -pan)

func _follow_focus(control: Control) -> void:
	if zoom <= 1.0 or dialog.visible or Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
		return
	var center := control.get_global_transform_with_canvas() * (control.size * 0.5)
	var area := get_viewport().get_visible_rect()
	if not area.grow(-48).has_point(center * zoom - pan):
		_move_to(center * zoom - area.size * 0.5)

func _process(delta: float) -> void:
	if not edge_pan or dialog.visible or not get_window().has_focus() or Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
		return
	var viewport := get_viewport()
	var area := viewport.get_visible_rect()
	var cursor := viewport.global_canvas_transform * viewport.get_mouse_position()
	if not area.has_point(cursor):
		return
	var direction := cursor - cursor.clamp(Vector2.ONE * 42, area.size - Vector2.ONE * 42)
	if not direction.is_zero_approx():
		_move_to(pan + direction * delta * 22)

func _exit_tree() -> void:
	get_viewport().global_canvas_transform = Transform2D.IDENTITY
