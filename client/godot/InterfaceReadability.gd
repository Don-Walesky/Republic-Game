extends Node

const BODY := 21
const Style := preload("res://DecisionStyle.gd")

func _ready() -> void:
	for item in get_parent().find_children("*", "Control", true, false):
		present(item)
	get_tree().node_added.connect(added)

func added(item: Node) -> void:
	if item is Control and get_parent().is_ancestor_of(item):
		present.call_deferred(weakref(item))

func present(value) -> void:
	var item: Control = value.get_ref() if value is WeakRef else value
	if not is_instance_valid(item) or not item.is_inside_tree(): return
	if item is PanelContainer and (item.name == "MainPanel" or item.name.ends_with("Modal")):
		if item.anchor_left == 0.5 and item.anchor_right == 0.5 and item.anchor_top == 0.5 and item.anchor_bottom == 0.5:
			var half := Vector2(clampf(item.size.x * 0.72, 400, 880), clampf(item.size.y * 0.68, 220, 490))
			item.offset_left = -half.x
			item.offset_top = -half.y
			item.offset_right = half.x
			item.offset_bottom = half.y
	if item is ScrollContainer:
		item.follow_focus = true
	if item is RichTextLabel:
		for key in ["normal_font_size", "bold_font_size", "italics_font_size", "bold_italics_font_size", "mono_font_size"]:
			item.add_theme_font_size_override(key, maxi(BODY, item.get_theme_font_size(key)))
	if item is Label or item is Button or item is LineEdit or item is TextEdit or item is ItemList or item is TabBar or item is Tree:
		if item.get_theme_font_size("font_size") < BODY:
			item.add_theme_font_size_override("font_size", BODY)
	if item is Label:
		if item.get_parent() is VBoxContainer and item.text.length() > 42:
			item.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		if item.get_parent() is HBoxContainer and item.size_flags_horizontal & Control.SIZE_EXPAND:
			item.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	if item is Button:
		item.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
		item.focus_mode = Control.FOCUS_ALL
		if not item.flat:
			item.custom_minimum_size.y = maxf(42, item.custom_minimum_size.y)
		var text: String = item.text.strip_edges().to_lower()
		if text.length() > 26 and item.size_flags_horizontal & Control.SIZE_EXPAND:
			item.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		if text.begins_with("cancel") or text.begins_with("return to "):
			Style.apply(item, Style.Action.REVIEW)
		elif text.begins_with("dismiss ") or text.begins_with("reject ") or text.begins_with("decline"):
			Style.apply(item, Style.Action.REJECT)
		elif text.begins_with("confirm") or text.begins_with("authorize") or text.begins_with("approve") or text.begins_with("sign ") or text in ["begin your journey", "join the race", "take office", "launch my presidential campaign", "review my promises", "meet my team", "discover your leadership style", "verify email"]:
			Style.apply(item, Style.Action.APPROVE)
