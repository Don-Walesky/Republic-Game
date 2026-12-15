extends RefCounted
const ICONS := [
	"M2 9L12 3L22 9Z M5 11V18 M10 11V18 M14 11V18 M19 11V18 M2 21H22",
	"M3 7H21V20H3Z M8 7V4H16V7 M3 12L12 14L21 12 M12 12V16",
	"M3 3V21H22 M7 17V13 M12 17V9 M17 17V5",
	"M7 11L3 17V21H21V17L17 11 M3 17H21 M6 3H18V14H6Z M9 8L11 10L15 6",
	"M2 12A10 10 0 1 0 22 12A10 10 0 1 0 2 12 M2 12H22 M12 2Q3 12 12 22Q21 12 12 2",
	"M5 3H15L20 8V21H5Z M14 3V9H20 M9 13H16 M9 17H14",
	"M3 3H18V10H3Z M18 6H21V13H11V16 M9 16H13V22H9Z"
]
const RAIL := ["Executive\nOffice", "Cabinet", "Economy\n& Taxes", "Campaign\n& Election", "Diplomacy\n& Trade", "Presidential\nBriefings", "Office\nDecor"]
const DESK := ["Overview", "Cabinet", "Economy\n& Taxes", "Campaign\n& Elections", "Diplomacy\n& Trade", "Briefings\n& Decrees"]
const DOCK := ["Overview", "Government", "Economy", "Policy", "Development", "Diplomacy", "Security", "Messages", "Buffs", "Command"]
const SYMBOLS := [
	"M3 3H10V10H3Z M14 3H21V10H14Z M3 14H10V21H3Z M14 14H21V21H14Z",
	"M8 8A4 4 0 1 0 16 8A4 4 0 1 0 8 8 M4 21Q4 14 12 14T20 21 M4 6Q0 9 4 12 M20 6Q24 9 20 12",
	ICONS[2], ICONS[5],
	"M3 21H21 M5 21V4H9V21 M7 4H18L22 8H9 M18 8V13Q18 17 15 15",
	ICONS[4], "M12 2L21 6V11Q21 18 12 22Q3 18 3 11V6Z M8 11L11 14L16 9",
	"M2 5H22V19H2Z M2 6L12 14L22 6",
	"M14 2L4 14H11L10 22L20 10H13Z",
	"M2 12H7 M17 12H22 M12 2V7 M12 17V22 M4 12A8 8 0 1 0 20 12A8 8 0 1 0 4 12 M11 12H13"
]

static func install(row: Container, labels: Array, paths: Array, diameter: int) -> void:
	for i in labels.size():
		var button := row.get_child(i) as Button
		button.text = labels[i]
		button.autowrap_mode = TextServer.AUTOWRAP_OFF
		button.custom_minimum_size = Vector2.ZERO
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.alignment = HORIZONTAL_ALIGNMENT_CENTER
		button.icon_alignment = HORIZONTAL_ALIGNMENT_CENTER
		button.vertical_icon_alignment = VERTICAL_ALIGNMENT_TOP
		button.add_theme_constant_override("v_separation", 3)
		button.add_theme_font_size_override("font_size", 15 if diameter > 50 else 14)
		button.add_theme_stylebox_override("normal", StyleBoxEmpty.new())
		for state in ["hover", "pressed", "hover_pressed", "focus"]:
			var style := StyleBoxFlat.new()
			style.bg_color = Color("29466090")
			style.set_corner_radius_all(16)
			style.set_content_margin_all(0)
			button.add_theme_stylebox_override(state, style)
		for active in [false, true]:
			var image := Image.new()
			var svg := '<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 48 48"><circle cx="24" cy="24" r="22.5" fill="%s" stroke="%s" stroke-width="1.5"/><path transform="translate(9 9) scale(1.25)" fill="none" stroke="%s" stroke-width="1.7" stroke-linejoin="round" stroke-linecap="round" d="%s"/></svg>' % [diameter, diameter, "#edc479" if active else "#193950", "#ffe1a3" if active else "#43627a", "#102639" if active else "#f4ce89", paths[i]]
			image.load_svg_from_string(svg)
			button.set_meta("selected_icon" if active else "idle_icon", ImageTexture.create_from_image(image))
		select(button, i == 0)

static func select(button: Button, active: bool) -> void:
	if not button.has_meta("idle_icon"):
		return
	button.icon = button.get_meta("selected_icon" if active else "idle_icon")
	button.modulate = Color.WHITE
	button.add_theme_color_override("font_color", Color("ffda91" if active else "e2ecf4"))
