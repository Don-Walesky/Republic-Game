extends Control

# All three paintings share the same camera. Coordinates use the original artboard.
const BOARD := Vector2(1672, 941)
const CLASSIC := preload("res://assets/offices/state_study.png")
const MODERN := preload("res://assets/offices/modern_study.png")
const HERITAGE := preload("res://assets/offices/heritage_study.png")
const FINISHES := {
	"desk_mahogany_classic": CLASSIC, "desk_obsidian_modern": MODERN, "desk_heritage_oak": HERITAGE,
	"visitor_leather_armchairs": CLASSIC, "visitor_teak_conference": MODERN, "visitor_lounge_suite": HERITAGE,
	"wall_slate_parquet": CLASSIC, "wall_marble_herringbone": MODERN, "wall_walnut_granite": HERITAGE,
	"carpet_crimson_state": CLASSIC, "carpet_navy_crest": MODERN, "carpet_emerald_runner": HERITAGE,
	"decor_legal_archives": MODERN, "decor_global_cartography": CLASSIC, "decor_modernist_sculpture": HERITAGE,
	"art_founding_charter": MODERN, "art_sovereign_landscape": CLASSIC, "art_diplomatic_tributes": HERITAGE
}
const CROPS := {
	"desk_and_chair": Rect2(410, 438, 885, 402),
	"visitor_seating": Rect2(23, 535, 315, 332),
	"wall_and_flooring": Rect2(280, 160, 235, 543),
	"carpets_and_lighting": Rect2(455, 831, 750, 110),
	"bookshelves_and_decor": Rect2(5, 176, 288, 361),
	"artwork_and_gifts": Rect2(1498, 224, 155, 234)
}
var installed := {}
const Flag = preload("res://FlagRenderer.gd")
var national_standard: Control
var republic_standard: Control

func _standard(is_republic: bool) -> Control:
	var field := Flag.new()
	field.name = "RepublicStandard" if is_republic else "NationalStandard"
	field.ceremonial = true
	field.republic_standard = is_republic
	field.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if is_republic:
		field.set_flag_data({"pattern":"solid_emblem", "primary_color":"071d39", "accent_color":"dbb465", "emblem":"none"})
	add_child(field)
	place(field, Rect2(934 if is_republic else 622, 202, 116, 357))
	return field

func _draw_standard_mount(x: float, direction: float) -> void:
	var brass := Color("#ab7133")
	var glint := Color("#ffe59b")
	var dark := Color("#492507")
	draw_line(Vector2(x, 191), Vector2(x, 580), dark, 12)
	draw_line(Vector2(x, 191), Vector2(x, 580), brass, 9)
	draw_line(Vector2(x-2, 191), Vector2(x-2, 580), glint, 2)
	for y in [189, 202, 560, 569]:
		draw_rect(Rect2(x-9,y,18,6), brass)
		draw_line(Vector2(x-9,y), Vector2(x+9,y), glint, 2)
	draw_circle(Vector2(x,178), 12, dark)
	draw_circle(Vector2(x,177), 11, brass)
	draw_circle(Vector2(x-3,173), 5, glint)
	for y in [206, 270, 344, 418, 492]:
		draw_line(Vector2(x-5*direction,y), Vector2(x+10*direction,y), glint, 3)

static func thumbnail(item: Dictionary) -> AtlasTexture:
	var crop := AtlasTexture.new()
	crop.atlas = FINISHES[item.id]
	crop.region = CROPS[item.category]
	crop.filter_clip = true
	return crop

func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	resized.connect(queue_redraw)
	national_standard = _standard(false)
	republic_standard = _standard(true)

func furnish(items: Dictionary) -> void:
	installed = ExecutiveOfficeCatalog.get_default_customization().installed_items.duplicate()
	for category in items:
		if FINISHES.has(items[category]) and ExecutiveOfficeCatalog.get_item(items[category]).category == category:
			installed[category] = items[category]
	queue_redraw()

func _piece(texture: Texture2D, coords: Array, tint := Color.WHITE, widen_desk := false) -> void:
	var points := PackedVector2Array()
	var uvs := PackedVector2Array()
	for i in range(0, coords.size(), 2):
		var uv := Vector2(coords[i], coords[i+1]) / BOARD
		uvs.append(uv)
		var position_uv := uv
		# The glass model has a wider left pedestal. Cover its footprint when
		# swapping in a carved desk over the marble room.
		if widen_desk and coords[i] < 440:
			position_uv.x -= 26.0 / BOARD.x
		points.append(position_uv * size)
	draw_polygon(points, PackedColorArray([tint]), uvs, texture)

var night := 0.0
var city_lights := 0

func update_capital(snapshot: Dictionary) -> void:
	var clock := str(snapshot.get("simulation_time", "")).get_slice(", ", 1)
	var hour := clock.get_slice(":", 0)
	night = 0.0
	if hour.is_valid_int():
		var t := float(hour) + float(clock.get_slice(":", 1).get_slice(" ", 0)) / 60.0
		night = smoothstep(5.0, 7.5, absf(t - 12.5))
	city_lights = clampi(roundi(float(snapshot.get("infrastructure_condition", 0)) * 48), 0, 48)
	queue_redraw()

func _draw() -> void:
	if installed.is_empty():
		return
	var shell: Texture2D = FINISHES[installed.wall_and_flooring]
	var desk: Texture2D = FINISHES[installed.desk_and_chair]
	var seats: Texture2D = FINISHES[installed.visitor_seating]
	var lighting: Texture2D = FINISHES[installed.carpets_and_lighting]
	var shelves: Texture2D = FINISHES[installed.bookshelves_and_decor]
	draw_texture_rect(shell, Rect2(Vector2.ZERO, size), false)
	# Ceiling, pendant and woven floor covering.
	_piece(lighting, [0,0,1672,0,1344,174,976,174,969,236,907,236,893,264,774,264,756,236,706,236,706,174,325,174])
	_piece(lighting, [318,725,1354,725,1663,941,9,941])
	_piece(shelves, [18,188,171,237,171,515,18,529])
	_piece(shelves, [1379,282,1464,247,1464,517,1379,509])
	var painting: Texture2D = FINISHES[installed.artwork_and_gifts]
	_piece(painting, [1504,271,1646,228,1646,433,1504,442])
	# Fill the original painted flag area with the adjacent curtain folds.
	draw_texture_rect_region(shell, Rect2(Vector2(399, 209) / BOARD * size, Vector2(89, 409) / BOARD * size),
		Rect2(409, 192, 73, 14))
	draw_set_transform(Vector2.ZERO, 0, size / BOARD)
	_draw_standard_mount(619, 1)
	_draw_standard_mount(1053, -1)
	draw_set_transform(Vector2.ZERO)
	# Visitor seating and side lamps. Follow the silhouettes at the rug boundary.
	_piece(seats, [16,691,54,682,54,613,30,605,57,529,109,528,132,581,191,577,249,654,332,664,345,778,320,853,144,857,62,876,23,853])
	_piece(seats, [1339,780,1352,663,1423,650,1480,580,1544,577,1563,526,1614,526,1647,608,1614,612,1614,677,1660,692,1655,857,1583,877,1355,849])
	# The working surface and chair are always changed together.
	_piece(desk, [742,583,742,438,934,438,934,583])
	if desk == MODERN:
		_piece(desk, [392,646,481,583,493,566,519,557,559,556,586,565,595,583,1066,583,1066,550,1190,550,1190,583,1224,583,1224,552,1243,552,1243,583,1293,644,1293,665,1260,685,1260,831,407,831,407,682,392,662])
	else:
		_piece(desk, [417,641,483,584,493,565,519,557,559,556,586,565,595,583,1066,583,1066,550,1190,550,1190,583,1224,583,1224,552,1243,552,1243,583,1295,642,1295,654,1270,663,1270,831,430,831,430,663,417,654], Color.WHITE, shell == MODERN or lighting == MODERN)

	if night > 0:
		draw_set_transform(Vector2.ZERO, 0, size / BOARD)
		draw_rect(Rect2(0, 0, BOARD.x, BOARD.y), Color(0.035, 0.06, 0.18, 0.31 * night))
		# Keep the velvet curtains, chair and hanging standards in the foreground.
		for pane in [Rect2(488, 205, 120, 319), Rect2(736, 205, 200, 314), Rect2(1065, 205, 120, 319)]:
			var tint := Color(0.02, 0.055, 0.16, 0.60 * night)
			var fade := Color(tint, 0)
			var a: Vector2 = pane.position
			var b: Vector2 = pane.end
			draw_polygon(PackedVector2Array([a, Vector2(b.x,a.y), b, Vector2(a.x,b.y)]),
				PackedColorArray([tint, tint, fade, fade]))
		for i in city_lights:
			var pt := Vector2(746 + (i * 67) % 178, 413 + (i * 13) % 33)
			draw_circle(pt, 1.45, Color(1, 0.83, 0.48, night * 0.9))
		draw_set_transform(Vector2.ZERO)

func place(node: Control, area: Rect2) -> void:
	node.set_anchors_and_offsets_preset(Control.PRESET_TOP_LEFT)
	node.anchor_left = area.position.x / BOARD.x
	node.anchor_top = area.position.y / BOARD.y
	node.anchor_right = area.end.x / BOARD.x
	node.anchor_bottom = area.end.y / BOARD.y
	node.offset_left = 0
	node.offset_right = 0
	node.offset_top = 0
	node.offset_bottom = 0

func hotspot(title: String, area: Rect2, callback: Callable, existing: Button = null) -> Button:
	var button := existing if existing else Button.new()
	if not existing:
		add_child(button)
		button.pressed.connect(callback)
	place(button, area)
	button.text = ""
	button.tooltip_text = title
	button.accessibility_name = title
	button.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	button.add_theme_stylebox_override("normal", StyleBoxEmpty.new())
	var glow := StyleBoxFlat.new()
	glow.bg_color = Color(1, 0.81, 0.4, 0.08)
	glow.border_color = Color(1, 0.87, 0.52, 0.8)
	glow.set_border_width_all(2)
	glow.set_corner_radius_all(12)
	for state in ["hover", "focus", "pressed"]:
		button.add_theme_stylebox_override(state, glow)
	return button
