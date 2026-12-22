@tool
extends RefCounted

const ACTION := 10
const CARD := 14
const SURFACE := 20
const DETAIL := 6

# Inherit Godot's metrics and colours, including focus and disabled states.
static func apply(root: Control) -> void:
	if not Engine.is_editor_hint():
		preload("res://InterfacePreferences.gd").load_once()
	var source := ThemeDB.get_default_theme()
	var rounded := Theme.new()
	rounded.default_font_size = preload("res://InterfaceReadability.gd").BODY
	for kind in ["Button", "OptionButton", "MenuButton", "LineEdit", "TextEdit",
			"Panel", "PanelContainer", "PopupMenu", "PopupPanel", "ProgressBar",
			"HScrollBar", "VScrollBar", "HSlider", "VSlider", "TabBar", "TabContainer",
			"ScrollContainer", "ItemList", "Tree", "TooltipPanel"]:
		var radius := ACTION
		if kind in ["Panel", "PanelContainer", "PopupPanel", "PopupMenu", "TabContainer"]:
			radius = CARD
		elif kind in ["ProgressBar", "HScrollBar", "VScrollBar", "HSlider", "VSlider"]:
			radius = DETAIL
		for state in source.get_stylebox_list(kind):
			var original := source.get_stylebox(state, kind) as StyleBoxFlat
			if original:
				var box := original.duplicate() as StyleBoxFlat
				box.set_corner_radius_all(maxi(radius, original.corner_radius_top_left))
				rounded.set_stylebox(state, kind, box)
	root.theme = rounded
	if not Engine.is_editor_hint():
		root.ready.connect(func(): root.add_child(preload("res://InterfaceReadability.gd").new()), CONNECT_ONE_SHOT)
	for node in root.find_children("*", "ColorRect", true, false):
		if node.name not in ["Background", "WallBackdrop", "FloorBackdrop", "ModalBackdrop"]:
			mask(node, DETAIL)

# Clip a composite drawing once so adjacent flag stripes never develop seams.
static func mask(control: Control, radius: float) -> void:
	var clip := ShaderMaterial.new()
	clip.shader = preload("res://RepublicCorners.gdshader")
	clip.set_shader_parameter("radius", radius)
	control.material = clip
	var update := func() -> void:
		clip.set_shader_parameter("extent", control.size)
	control.resized.connect(update)
	update.call()

# Limit each curve to its adjacent edges so small details remain legible.
static func soften(points: PackedVector2Array, radius: float) -> PackedVector2Array:
	var result := PackedVector2Array()
	for i in points.size():
		var corner := points[i]
		var previous := points[i - 1]
		var following := points[(i + 1) % points.size()]
		var cut := minf(radius, 0.35 * minf(corner.distance_to(previous), corner.distance_to(following)))
		if cut < 0.25:
			result.append(corner)
			continue
		var start := corner.move_toward(previous, cut)
		var end := corner.move_toward(following, cut)
		for step in 5:
			var t := step / 4.0
			result.append(start.lerp(corner, t).lerp(corner.lerp(end, t), t))
	return result
