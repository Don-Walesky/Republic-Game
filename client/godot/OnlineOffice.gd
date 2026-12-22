extends MarginContainer

const GOLD := Color("#e4c17b")
const INK := Color("#101c31")
var http := HTTPRequest.new()
var content := VBoxContainer.new()
var scroll := ScrollContainer.new()
var notice := Label.new()
var clock := Label.new()
var origin := ""
var pending := ""
var signed_in := false
var last_view := ""
var login_name := LineEdit.new()
var secret := LineEdit.new()
var confirm := ConfirmationDialog.new()
var selection := {}
var refresh := Timer.new()

func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side in ["left", "right", "top", "bottom"]:
		add_theme_constant_override("margin_" + side, 110 if side in ["left", "right"] else 62)
	var panel := PanelContainer.new()
	var style := StyleBoxFlat.new()
	style.bg_color = Color(INK, 0.97)
	style.set_corner_radius_all(18)
	style.set_content_margin_all(34)
	panel.add_theme_stylebox_override("panel", style)
	add_child(panel)
	var page := VBoxContainer.new()
	page.add_theme_constant_override("separation", 16)
	panel.add_child(page)
	var header := HBoxContainer.new()
	page.add_child(header)
	var crest := TextureRect.new()
	crest.texture = preload("res://assets/branding/republic_crest_128.png")
	crest.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	crest.custom_minimum_size = Vector2(68,68)
	header.add_child(crest)
	_text(header, "  REPUBLIC     /     PRESIDENTIAL OFFICE", 28, GOLD)
	clock.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	clock.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	clock.add_theme_font_size_override("font_size", 22)
	header.add_child(clock)
	header.add_child(preload("res://DisplayModeButton.gd").new())
	page.add_child(HSeparator.new())
	notice.add_theme_font_size_override("font_size", 22)
	notice.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	page.add_child(notice)
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.follow_focus = true
	page.add_child(scroll)
	content.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	content.add_theme_constant_override("separation", 15)
	scroll.add_child(content)
	add_child(confirm)
	confirm.title = "Confirm presidential decision"
	confirm.confirmed.connect(func(): _request("decision", selection))
	http.timeout = 12
	add_child(http)
	http.request_completed.connect(_received)
	add_child(refresh)
	refresh.wait_time = 5
	refresh.timeout.connect(func():
		if signed_in and pending.is_empty() and not confirm.visible:
			_request("office"))
	refresh.start()
	if OS.has_feature("web"):
		origin = str(JavaScriptBridge.eval("window.location.origin"))
		_request("office")
	else:
		_login()

func _text(parent: Control, value: String, size: int, color := Color.WHITE) -> void:
	var line := Label.new()
	line.text = value
	line.add_theme_font_size_override("font_size", size)
	line.add_theme_color_override("font_color", color)
	line.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	parent.add_child(line)

func _button(parent: Control, value: String, action: Callable) -> void:
	var button := Button.new()
	button.text = value
	button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	button.add_theme_font_size_override("font_size", 22)
	button.custom_minimum_size.y = 55
	button.pressed.connect(action)
	parent.add_child(button)

func _clear() -> void:
	for child in content.get_children():
		content.remove_child(child)
		child.queue_free()

func _login() -> void:
	signed_in = false
	last_view = ""
	clock.text = ""
	confirm.hide()
	_clear()
	_text(content, "Enter your presidential office", 40)
	_text(content, "Use your closed playtest invitation. Your country will resume on the shared WAT clock.", 24)
	login_name = LineEdit.new()
	secret = LineEdit.new()
	login_name.placeholder_text = "Player login"
	secret.placeholder_text = "Private access key"
	secret.secret = true
	for field in [login_name, secret]:
		field.add_theme_font_size_override("font_size", 26)
		field.custom_minimum_size.y = 66
		content.add_child(field)
	var submit := func(): _request("login", {"loginName": login_name.text.strip_edges(), "secret": secret.text.strip_edges()})
	_button(content, "Sign in", submit)
	secret.text_submitted.connect(func(_value): submit.call())
	login_name.grab_focus()

func _request(route: String, data := {}) -> void:
	if not pending.is_empty():
		return
	pending = route
	var method := HTTPClient.METHOD_GET if route == "office" else HTTPClient.METHOD_POST
	var error := http.request(origin + "/api/" + route, ["Content-Type: application/json"], method, "" if route == "office" else JSON.stringify(data))
	if error != OK:
		pending = ""
		notice.text = "Unable to reach the server. Check your connection."
		if not signed_in and content.get_child_count() == 0:
			_login()

func _received(result: int, status: int, _headers: PackedStringArray, body: PackedByteArray) -> void:
	var route := pending
	pending = ""
	if status == 401 or (route == "logout" and status == 200):
		notice.text = "Sign-in failed. Check your invitation." if route == "login" else ""
		_login()
		return
	if result != HTTPRequest.RESULT_SUCCESS or status != 200:
		notice.text = "Office unavailable (%d). Check your connection or access." % status
		if status == 409:
			notice.text = "Decision declined. Check the treasury and current agenda."
			_request("office")
		elif not signed_in and content.get_child_count() == 0:
			_login()
		return
	if route == "login":
		secret.clear()
		notice.text = ""
		_request("office")
		return
	var state = JSON.parse_string(body.get_string_from_utf8())
	if not state is Dictionary:
		notice.text = "The server sent an unreadable response."
		return
	if route == "decision":
		notice.text = "Decision recorded    •    R %+.0f    •    Approval %+.1f points" % [state.cash, state.approvalChange]
		_request("office")
		return
	signed_in = true
	clock.text = state.timeString
	for project in state.get("projects", []):
		project.minutes_left = ceili(maxf(0, project.due - state.tick) / 60.0)
	state.erase("tick")
	state.erase("timeString")
	var key := JSON.stringify(state)
	if key != last_view:
		last_view = key
		_render(state)

func _render(state: Dictionary) -> void:
	_clear()
	var row := HBoxContainer.new()
	content.add_child(row)
	_text(row, state.name, 40)
	_button(row, "  Sign out  ", func(): _request("logout"))
	_text(content, "Treasury   R %.0f       /       Public approval   %.1f%%" % [state.balance, state.approvalRating], 27, GOLD)
	for crisis in state.crises:
		_text(content, "ALERT     %s    •    %s" % [crisis.title, crisis.stage], 25, Color("#ffb69a"))
	for minister in state.get("cabinet", []):
		_text(content, "%s    /    %s    /    Competence %.0f%%    /    Integrity %.0f%%" % [minister.portfolio, minister.name, minister.competence * 100, minister.integrity * 100], 22)
	if not state.get("projects", []).is_empty():
		_text(content, "District works    /    Infrastructure %.0f%%" % (state.infrastructure * 100), 27, GOLD)
		for project in state.projects:
			var progress := "Delivered" if project.get("completed") != null else ("Awaiting public order" if state.approvalRating < 35 else "%d min remaining" % project.minutes_left)
			_text(content, "%s    /    %s    /    %s" % [project.title, "Temporary" if project.temporary else "Permanent", progress], 22)
	_text(content, "Presidential agenda", 32)
	if state.decisions.is_empty():
		_text(content, "No decisions pending. This briefing refreshes automatically.", 23)
	for event in state.decisions:
		content.add_child(HSeparator.new())
		_text(content, event.title, 27, GOLD)
		_text(content, event.narrativeText, 22)
		for option in event.choices:
			var effects := PackedStringArray()
			for effect in option.effects:
				effects.append(("R %+.0f" if effect.targetMetric == "Treasury" else "Approval %+.1f points") % effect.deltaValue)
			var summary: String = option.text + "    /    " + "   •   ".join(effects)
			_button(content, summary, _review.bind(event.id, option.id, summary))
	_text(content, "National strength", 31, GOLD)
	_text(content, "     •     ".join(state.lines), 23)
	_text(content, state.explanation, 21)
	if not state.recent.is_empty():
		_text(content, "Recent decisions", 30, GOLD)
	for receipt in state.recent:
		if receipt.get("initiator") != null:
			_text(content, "%s    /    Approval %+.1f points" % [receipt.headline, receipt.approvalChange], 22, GOLD)
			continue
		_text(content, "%s    •    R %+.0f    •    Approval %+.1f points" % [receipt.choiceId.capitalize(), receipt.cash, receipt.approvalChange], 22)

func _review(story: String, choice: String, summary: String) -> void:
	selection = {"storyId": story, "choiceId": choice, "requestId": Crypto.new().generate_random_bytes(16).hex_encode()}
	confirm.dialog_text = summary
	confirm.dialog_autowrap = true
	confirm.popup_centered(Vector2i(880, 320))
