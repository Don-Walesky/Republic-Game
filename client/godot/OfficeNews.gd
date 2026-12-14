extends PanelContainer

signal share_project(id: String)

const ICONS := [
	"M2 9L12 3L22 9Z M5 11V18 M10 11V18 M14 11V18 M19 11V18 M2 21H22",
	"M3 7H21V20H3Z M8 7V4H16V7 M3 12L12 14L21 12 M12 12V16",
	"M3 3V21H22 M7 17V13 M12 17V9 M17 17V5",
	"M7 11L3 17V21H21V17L17 11 M3 17H21 M6 3H18V14H6Z M9 8L11 10L15 6",
	"M2 12A10 10 0 1 0 22 12A10 10 0 1 0 2 12 M2 12H22 M12 2Q3 12 12 22Q21 12 12 2",
	"M5 3H15L20 8V21H5Z M14 3V9H20 M9 13H16 M9 17H14",
	"M3 3H18V10H3Z M18 6H21V13H11V16 M9 16H13V22H9Z"
]
var national: VBoxContainer
var international: VBoxContainer
var previous: Array

func setup(menu: VBoxContainer) -> void:
	name = "OfficeNews"
	for i in ICONS.size():
		var button := menu.get_child(i) as Button
		var image := Image.new()
		image.load_svg_from_string('<svg xmlns="http://www.w3.org/2000/svg" width="30" height="30" viewBox="0 0 24 24"><path fill="none" stroke="#eac478" stroke-width="1.7" stroke-linejoin="round" stroke-linecap="round" d="%s"/></svg>' % ICONS[i])
		button.icon = ImageTexture.create_from_image(image)
		button.icon_alignment = HORIZONTAL_ALIGNMENT_CENTER
		button.vertical_icon_alignment = VERTICAL_ALIGNMENT_TOP
		button.add_theme_constant_override("v_separation", 8)
	var panel := StyleBoxFlat.new()
	panel.bg_color = Color("0c1b2c")
	panel.set_content_margin_all(16)
	panel.set_corner_radius_all(10)
	add_theme_stylebox_override("panel", panel)
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 9)
	add_child(column)
	_line(column, "RGNN", 26, "efc579")
	_line(column, "REPUBLIC GLOBAL NEWS NETWORK", 12, "a6bcd2")
	national = _section(column, "National")
	international = _section(column, "International")
	publish({})

func _line(parent: Control, copy: String, font_size: int, tint: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = copy
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", Color(tint))
	parent.add_child(label)

func _section(parent: VBoxContainer, title: String) -> VBoxContainer:
	var column := VBoxContainer.new()
	column.size_flags_vertical = SIZE_EXPAND_FILL
	parent.add_child(column)
	column.add_child(HSeparator.new())
	_line(column, title, 21, "ffffff")
	var scroll := ScrollContainer.new()
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.size_flags_vertical = SIZE_EXPAND_FILL
	column.add_child(scroll)
	var feed := VBoxContainer.new()
	feed.size_flags_horizontal = SIZE_EXPAND_FILL
	feed.add_theme_constant_override("separation", 7)
	scroll.add_child(feed)
	return feed

func _story(feed: VBoxContainer, source: String, title: String, detail: String = "") -> void:
	if feed.get_child_count():
		feed.add_child(HSeparator.new())
	_line(feed, source.to_upper(), 12, "eac478")
	_line(feed, title, 17, "f2f6fa")
	if detail != "":
		_line(feed, detail, 15, "b4c8dc")

func publish(state: Dictionary) -> void:
	if not national:
		return
	var reports: Array = state.get("media_reports", [])
	var history: Array = state.get("national_history", [])
	var wire: Array = state.get("international_news", [])
	var party := str(state.get("opposition_party", "None"))
	var support := float(state.get("opposition_support", 0))
	var projects: Array = state.get("shareable_projects", [])
	var edition := [reports, history, wire, party, support, projects]
	if edition == previous:
		return
	previous = edition.duplicate(true)
	for feed in [national, international]:
		for child in feed.get_children():
			feed.remove_child(child)
			child.queue_free()
	if party != "None" and not party.is_empty():
		_story(national, "Opposition watch", "%s polls at %.1f%%" % [party, support])
	for project in projects:
		var share := Button.new()
		share.text = "Share with RGNN: " + str(project.name)
		share.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		share.pressed.connect(share_project.emit.bind(project.id))
		national.add_child(share)
	for i in range(reports.size()-1, maxi(-1, reports.size()-21), -1):
		var report: Dictionary = reports[i]
		if not report.get("is_suppressed", false) or report.get("is_underground_leak", false):
			_story(national, report.get("outlet_name", "Press"), report.get("headline", ""), report.get("article_summary", ""))
	for i in range(history.size()-1, maxi(-1, history.size()-11), -1):
		var event: Dictionary = history[i]
		_story(national, event.get("category", event.get("Category", "National record")), event.get("headline", event.get("Headline", "")), event.get("summary", event.get("Summary", "")))
	if not national.get_child_count():
		_line(national, "Awaiting the first domestic dispatch.", 16, "b4c8dc")
	for i in range(wire.size()-1, -1, -1):
		var item: Dictionary = wire[i]
		_story(international, item.get("category", "World"), item.get("summary", ""))
	_story(international, "Republic ? Developer update", "Office makeovers are available", "Open Office Decor to try new furniture and finishes in a full-room preview.")
