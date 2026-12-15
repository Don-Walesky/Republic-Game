extends RefCounted

enum Action { APPROVE, REJECT, DEFER, REVIEW }
const COLORS := ["186344", "952f40", "80531a", "24547b"]

static func apply(button: Button, action: Action) -> void:
	if not button:
		return
	var base := Color(COLORS[action])
	for state in ["normal", "hover", "pressed", "focus", "disabled"]:
		var box := StyleBoxFlat.new()
		box.bg_color = base
		if state == "hover":
			box.bg_color = base.lightened(0.13)
		elif state == "pressed":
			box.bg_color = base.darkened(0.2)
		elif state == "disabled":
			box.bg_color = Color("354253")
		box.border_color = Color("ffd888") if state == "focus" else base.lightened(0.28)
		box.set_border_width_all(2 if state == "focus" else 1)
		box.set_corner_radius_all(9)
		box.content_margin_left = 10
		box.content_margin_right = 10
		box.content_margin_top = 5
		box.content_margin_bottom = 5
		button.add_theme_stylebox_override(state, box)
	button.add_theme_color_override("font_color", Color.WHITE)
	button.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
