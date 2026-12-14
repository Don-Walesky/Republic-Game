extends Button

static var _restore_mode := Window.MODE_WINDOWED
static var _initial_fit_done := false

func _ready() -> void:
	name = "DisplayModeButton"
	add_theme_font_size_override("font_size", 13)
	custom_minimum_size = Vector2(126, 32)
	size_flags_vertical = Control.SIZE_SHRINK_CENTER
	pressed.connect(toggle_fullscreen)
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
	window.size_changed.connect(_sync)
	_sync()

func _is_fullscreen() -> bool:
	return get_window().mode in [Window.MODE_FULLSCREEN, Window.MODE_EXCLUSIVE_FULLSCREEN]

func _sync() -> void:
	text = "Exit fullscreen" if _is_fullscreen() else "Fullscreen"
	tooltip_text = text + " (F11 or Alt+Enter)"

func toggle_fullscreen() -> void:
	var window := get_window()
	if _is_fullscreen():
		window.mode = _restore_mode
	else:
		_restore_mode = Window.MODE_MAXIMIZED if window.mode == Window.MODE_MAXIMIZED else Window.MODE_WINDOWED
		window.mode = Window.MODE_FULLSCREEN
	_sync()

func _input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_F11 or (event.alt_pressed and event.keycode == KEY_ENTER):
			get_viewport().set_input_as_handled()
			toggle_fullscreen()
