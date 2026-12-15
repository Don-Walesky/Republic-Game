extends Control

signal selected(id: int)

# Shared vertices keep adjacent districts connected at all viewport sizes.
const BORDERS := [
	[0,1,2,3,4,17,16,15,14],
	[14,15,16,19,20,21,22,12,13],
	[4,5,6,7,18,19,16,17],
	[12,22,21,23,24,11,10],
	[21,20,19,18,7,8,25,23],
	[11,24,23,25,8,9]
]
const POINTS := [
	Vector2(130,80),Vector2(270,52),Vector2(340,16),Vector2(564,38),
	Vector2(632,88),Vector2(820,68),Vector2(898,110),Vector2(936,202),
	Vector2(876,342),Vector2(598,441),Vector2(114,350),Vector2(370,406),
	Vector2(56,232),Vector2(92,184),Vector2(84,125),Vector2(260,148),
	Vector2(420,125),Vector2(538,148),Vector2(730,213),Vector2(490,208),
	Vector2(388,240),Vector2(410,295),Vector2(238,268),Vector2(612,319),
	Vector2(490,372),Vector2(774,304)
]
const CENTERS := [Vector2(360,84),Vector2(241,205),Vector2(692,145),Vector2(273,326),Vector2(635,267),Vector2(614,370)]
var districts: Array
var active := 0

func configure(data: Array, index: int) -> void:
	districts = data
	active = index
	custom_minimum_size.y = 391
	for record in districts:
		var id := int(record.id)
		var label := Button.new()
		label.flat = true
		label.text = record.name + "\n%d trust" % record.trust
		label.add_theme_font_size_override("font_size", 20)
		label.add_theme_color_override("font_color", Color("fff7de"))
		label.set_anchors_preset(Control.PRESET_TOP_LEFT)
		label.anchor_left = CENTERS[id].x / 1000
		label.anchor_right = label.anchor_left
		label.offset_left = -98
		label.offset_right = 98
		label.offset_top = CENTERS[id].y * 0.84 - 30
		label.offset_bottom = CENTERS[id].y * 0.84 + 30
		label.pressed.connect(selected.emit.bind(id))
		add_child(label)
	mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	resized.connect(queue_redraw)

func polygon(id: int) -> PackedVector2Array:
	var points := PackedVector2Array()
	for vertex in BORDERS[id]:
		points.append(POINTS[vertex] * Vector2(size.x / 1000.0, 0.84))
	return points

func _gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		for district in districts:
			if Geometry2D.is_point_in_polygon(event.position, polygon(int(district.id))):
				selected.emit(int(district.id))
				accept_event()
				return

func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, size), Color("091d30"))
	for x in range(0, int(size.x), 60):
		draw_line(Vector2(x,0),Vector2(x,size.y),Color("15314a"))
	for y in range(0, int(size.y), 60):
		draw_line(Vector2(0,y),Vector2(size.x,y),Color("15314a"))
	for district in districts:
		var id := int(district.id)
		var pts := polygon(id)
		var shade := Color("304b68").lerp(Color("217562"), float(district.development) / 3.0)
		draw_colored_polygon(pts, shade if id != active else Color("80582f"))
		pts.append(pts[0])
		draw_polyline(pts,Color("96b5c5"),2,true)
	var outline := polygon(active)
	outline.append(outline[0])
	draw_polyline(outline,Color("f9cb78"),4,true)
	draw_string(ThemeDB.fallback_font,Vector2(25,36),"N ↑",HORIZONTAL_ALIGNMENT_LEFT,-1,22,Color("edc57b"))
	draw_string(ThemeDB.fallback_font,Vector2(24,372),"DISTRICTS    /    SCHEMATIC",HORIZONTAL_ALIGNMENT_LEFT,-1,17,Color("aac3d8"))
