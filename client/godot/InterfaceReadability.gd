extends Node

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
	if item is RichTextLabel:
		item.add_theme_font_size_override("normal_font_size", maxi(18, item.get_theme_font_size("normal_font_size")))
	if item is Label or item is Button or item is LineEdit:
		var minimum := 18
		if item is Label and item.get_parent() is HBoxContainer:
			minimum = 16
		if item.get_theme_font_size("font_size") < minimum:
			item.add_theme_font_size_override("font_size", minimum)
	if item is Label:
		if item.get_parent() is VBoxContainer and item.text.length() > 42:
			item.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		if item.get_parent() is HBoxContainer and item.size_flags_horizontal & Control.SIZE_EXPAND:
			item.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	if item is Button:
		item.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
		item.focus_mode = Control.FOCUS_ALL
		if not item.flat:
			item.custom_minimum_size.y = maxf(38, item.custom_minimum_size.y)
		var text: String = item.text.strip_edges().to_lower()
		if text.length() > 26 and item.size_flags_horizontal & Control.SIZE_EXPAND:
			item.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		if text.begins_with("cancel") or text.begins_with("return to "):
			Style.apply(item, Style.Action.REVIEW)
		elif text.begins_with("dismiss ") or text.begins_with("reject ") or text.begins_with("decline"):
			Style.apply(item, Style.Action.REJECT)
		elif text.begins_with("confirm") or text.begins_with("authorize") or text.begins_with("approve") or text.begins_with("sign ") or text in ["begin your journey", "join the race", "take office", "launch my presidential campaign", "review my promises", "meet my team", "discover your leadership style", "verify email"]:
			Style.apply(item, Style.Action.APPROVE)
