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
var selected_section := "Agenda"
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
		if signed_in and pending.is_empty() and not confirm.visible and get_window().has_focus():
			_request("active"))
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
	if parent is HFlowContainer:
		button.custom_minimum_size.x = 184
	else:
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
	selected_section = "Agenda"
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
		notice.text = ("%s" % state.headline if state.get("headline") != null else "Decision recorded") + "    •    R %+.0f    •    Approval %+.1f points" % [state.cash, state.approvalChange]
		_request("office")
		return
	signed_in = true
	clock.text = state.timeString
	if state.has("career"):
		var career: Dictionary = state.career
		clock.text += "    /    Ballot in " + preload("res://PlayingTime.gd").duration(int(career.seconds_remaining))
		career.erase("seconds_remaining")
		career.erase("played_seconds")
		career.outreach_wait = ceili(career.outreach_wait / 60.0)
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
	if state.has("career"):
		_governance(state)
		if selected_section != "Agenda":
			return
	_text(content, "Opposition briefing" if state.get("career", {}).get("opposition", false) else "Presidential agenda", 32)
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
			_text(content, "%s    /    R %+.0f    /    Approval %+.1f points" % [receipt.headline, receipt.get("cash", 0), receipt.approvalChange], 22, GOLD)
			continue
		_text(content, "%s    •    R %+.0f    •    Approval %+.1f points" % [receipt.choiceId.capitalize(), receipt.cash, receipt.approvalChange], 22)

func _governance(state: Dictionary) -> void:
	var career: Dictionary = state.career
	_text(content, "Term %d    /    %s    /    %s governs    /    %d ruling seats" % [career.cycle, "Opposition" if career.opposition else "President", state.ruling, state.seats], 24, GOLD)
	if career.last_accountability:
		_text(content, career.last_accountability, 22)
	if career.opposition:
		_text(content, "Your party has %.1f%% support. Organize for the next election. Next outreach in %d min." % [career.player_support, career.outreach_wait], 22)
	else:
		_text(content, "Approval and permanent works affect the ballot every 12 active hours. A majority of 51 seats unlocks legislation.", 22)
	_text(content, "Readiness %.1f%%    /    Supplies %d%s" % [state.readiness, state.supplies, "    /    100 listed for sale" if state.listed else ""], 22)
	for alert in state.get("frontier", []):
		_text(content, alert, 22, GOLD)
	for order in state.get("orders", []):
		_text(content, order, 22, GOLD)
	var labour_alert: String = state.get("economy", {}).get("labour", {}).get("alert", "")
	if not labour_alert.is_empty():
		_text(content, labour_alert, 22, GOLD)
	var sections := ["Agenda", "Standings", "Districts", "Works", "Infrastructure", "Revenue", "Business", "Labour", "Commodities", "Debt", "Exchange", "Banking", "Housing", "Healthcare", "Education", "Safety", "Transport", "Grid", "Agriculture", "Environment", "Population", "Taxation", "Budget", "Procurement"]
	for action in state.actions:
		if not sections.has(action.section):
			sections.append(action.section)
	if not sections.has(selected_section):
		selected_section = "Agenda"
	var tabs := HFlowContainer.new()
	content.add_child(tabs)
	for section in sections:
		_button(tabs, str(section), _select_section.bind(section, state))
	if selected_section != "Agenda":
		_text(content, selected_section, 28, GOLD)
	if selected_section in ["Revenue", "Business", "Labour", "Commodities", "Debt", "Exchange", "Banking", "Housing", "Healthcare", "Education", "Safety", "Transport", "Grid", "Agriculture", "Environment", "Population", "Taxation", "Budget", "Procurement"]:
		var report: Dictionary = state.get("economy", {})
		if selected_section == "Procurement":
			report = report.get("procurement", {})
		if selected_section == "Budget":
			report = report.get("budget", {})
		if selected_section == "Taxation":
			report = report.get("taxation", {})
		if selected_section == "Population":
			report = report.get("people", {})
		if selected_section == "Environment":
			report = report.get("eco", {})
		if selected_section == "Agriculture":
			report = report.get("farm", {})
		if selected_section == "Grid":
			report = report.get("grid", {})
		if selected_section == "Transport":
			report = report.get("transport", {})
		if selected_section == "Safety":
			report = report.get("safety", {})
		if selected_section == "Education":
			report = report.get("education", {})
		if selected_section == "Healthcare":
			report = report.get("healthcare", {})
		if selected_section == "Housing":
			report = report.get("housing", {})
		if selected_section == "Banking":
			report = report.get("banking", {})
		if selected_section == "Exchange":
			report = report.get("exchange", {})
		if selected_section == "Debt":
			report = report.get("debt", {})
		if selected_section == "Commodities":
			report = report.get("commodities", {})
		if selected_section == "Labour":
			report = report.get("labour", {})
		if selected_section == "Business":
			report = report.get("market", {})
		for group in report.get("groups", []):
			_text(content, group.title, 24, GOLD)
			for line in group.lines:
				_text(content, line, 22)
	if selected_section == "Infrastructure":
		for group in state.get("infrastructureReport", {}).get("groups", []):
			_text(content, group.title, 24, GOLD)
			for line in group.lines:
				_text(content, line, 22)
		_text(content, "New contracts go to the least-served district. Change the site once before delivery. Upgrades stay with their parent asset.", 21)
	if selected_section in ["Districts", "Works"]:
		for item in state.get("domestic", []):
			if item.section == selected_section:
				_text(content, item.text, 22)
	if selected_section == "Standings":
		for nation in state.standings:
			var relation := "Your country" if nation.home else "Your position %s    /    Their position %s" % [nation.relation, nation.incoming]
			if not nation.home and nation.relation == "AllianceOffered" and nation.incoming == "AllianceOffered":
				relation = "Mutual defense alliance"
			_text(content, "%s    /    Strength %.1f%%    /    %s" % [nation.name, nation.strength * 100, relation], 22)
	for action in state.actions:
		if action.section == selected_section or (selected_section == "Infrastructure" and action.get("verb", "") == "home-manage" and action.section == "Works"):
			_button(content, action.text, _review.bind("office", action.id, action.text))

func _select_section(section: String, state: Dictionary) -> void:
	selected_section = section
	_render(state)
	scroll.scroll_vertical = 0

func _review(story: String, choice: String, summary: String) -> void:
	selection = {"storyId": story, "choiceId": choice, "requestId": Crypto.new().generate_random_bytes(16).hex_encode()}
	confirm.dialog_text = summary
	confirm.dialog_autowrap = true
	confirm.popup_centered(Vector2i(880, 320))
