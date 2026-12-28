extends CanvasLayer

const GOLD := Color("edc57b")
const PAPER := Color("f4efdf")
const MUTED := Color("bacbd8")
const Accounts := preload("res://NationalAccounts.gd")
const PAGES := ["Today", "Cabinet", "Nation", "Press", "Election", "Legacy", "Departments"]
const REPORTS := {
	"National output": {"card":"card_yield", "value":"yield_label",
		"advice":"Compare output with tax receipts to see how much production contributes to public finances.",
		"comparison":"Tax receipts", "related":["tax_label"]},
	"Tax receipts": {"card":"card_tax", "value":"tax_label",
		"advice":"Check the available treasury balance before changing rates. A reduction can leave less money for public projects.",
		"comparison":"Treasury", "related":["treasury_label"]},
	"State capacity": {"card":"card_capacity_top", "value":"capacity_label",
		"advice":"Compare infrastructure needs with available reserves before starting construction.",
		"comparison":"Available reserves", "related":["treasury_label"]},
	"National treasury": {"card":"card_treasury", "value":"treasury_label",
		"advice":"Allow for recurring costs before committing reserves to a new project or agreement.",
		"comparison":"Revenue", "related":["tax_label"]},
	"Public approval": {"card":"card_approval", "value":"approval_label",
		"advice":"Approval measures public sentiment. Check the election forecast separately before deciding when to campaign.",
		"comparison":"National stability", "related":["stability_label"]},
	"National stability": {"card":"card_stability", "value":"stability_label",
		"advice":"Compare stability with public support when weighing an emergency response.",
		"comparison":"Public support", "related":["approval_label"]},
	"Public integrity": {"card":"card_corruption", "value":"corruption_label",
		"advice":"Review oversight costs before signing agreements. Independent review can prevent an increase in corruption.",
		"comparison":"Institutional capacity", "related":["capacity_label"]},
	"Defence readiness": {"card":"card_economy", "value":"defcon_label",
		"advice":"Review the national situation before changing priorities in Command.",
		"comparison":"Stability", "related":["stability_label"]},
	"Business confidence": {"card":"card_business_confidence", "value":"business_confidence_label",
		"advice":"Compare investor sentiment with current output when considering industry agreements.",
		"comparison":"National output", "related":["yield_label"]},
	"Presidential profile": {"card":"president_card", "value":"top_president_name",
		"advice":"Check Election for the party standings and the next ballot.",
		"comparison":"Current approval", "related":["approval_label"]},
	"National objectives": {"card":"card_objectives", "value":"obj_val1",
		"advice":"Review the remaining milestones before setting the next development priority.",
		"comparison":"Other priorities", "related":["obj_val2","obj_val3","obj_val4"]}
}
const AGENDA := {
	"hearing": ["Cost of living", "Give citizen groups a hearing. Expect stronger approval and a more heated public debate."],
	"coordination": ["Cabinet coordination", "Settle departmental disputes in private. Expect greater stability and criticism over secrecy."],
	"audit": ["Independent audit", "Spend R 25,000 on a review. Findings arrive tomorrow. Expect gains in trust and stability. Finance may resent outside scrutiny."]
}

var office
var state := {}
var bar := HBoxContainer.new()
var shade := ColorRect.new()
var paper := PanelContainer.new()
var body := VBoxContainer.new()
var scroll := ScrollContainer.new()
var heading := Label.new()
var status := Label.new()
var notice := Label.new()
var formation := preload("res://CabinetFormation.gd").new()
var page := ""

func _process(_delta: float) -> void:
	formation.tick()

var compact := true
var motion := true

func animate() -> bool:
	return motion and not preload("res://InterfacePreferences.gd").reduced

var sound := true
var large := false
var chime := AudioStreamPlayer.new()
var prefs := ConfigFile.new()
var settings_path := ""
var slide: Tween
var foot := HBoxContainer.new()
var read_more := Button.new()
var refresh_button: Button
var close_button: Button
var today_button: Button

func setup(host, path: String) -> void:
	office = host
	layer = 92
	settings_path = path
	prefs.load(path)
	music = prefs.get_value("journal", "music", true)
	add_child(score)
	room_view.color = Color("071322")
	motion = prefs.get_value("journal", "motion", true)
	sound = prefs.get_value("journal", "sound", true)
	large = prefs.get_value("journal", "large", false)
	var ui: Control = office.get_node("InterfaceLayer")
	bar.draw.connect(func():
		bar.draw_rect(Rect2(-16, -6, bar.size.x + 32, bar.size.y + 14), Color("0b1624"))
		bar.draw_line(Vector2(-16,-5), Vector2(bar.size.x + 16,-5), Color("95764b"), 2.0))
	ui.add_child(bar)
	ui.move_child(bar, office.bottom_dock.get_index())
	bar.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	bar.offset_top = -114
	bar.offset_bottom = -8
	bar.offset_left = 16
	bar.offset_right = -16
	for title in PAGES:
		var b := button(bar, title, open.bind(title))
		if title == "Today":
			today_button = b
	const Nav = preload("res://RepublicNavigation.gd")
	Nav.install(bar, PAGES, [Nav.ICONS[5], Nav.ICONS[1], Nav.ICONS[4], Nav.SYMBOLS[7], Nav.ICONS[3], Nav.ICONS[0], Nav.SYMBOLS[0]], 45)
	for tab in bar.get_children():
		tab.add_theme_font_size_override("font_size", 20)
	var switcher := button(ui.get_node("TopBar/TopBarHBox"), "Layout", toggle_layout)
	switcher.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	switcher.tooltip_text = "Switch between the quiet office and the full dashboard"
	add_child(shade)
	shade.color = Color("050d19bc")
	shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	shade.hide()
	shade.add_child(paper)
	paper.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	paper.offset_left = 210
	paper.offset_right = -210
	paper.offset_top = 64
	paper.offset_bottom = -64
	paper.add_theme_stylebox_override("panel", style("102235", "c09658", 32))
	var stack := VBoxContainer.new()
	paper.add_child(stack)
	stack.add_theme_constant_override("separation", 16)
	var top := HBoxContainer.new()
	stack.add_child(top)
	heading.add_theme_font_size_override("font_size", 40)
	heading.modulate = GOLD
	heading.custom_minimum_size.x = 660
	top.add_child(heading)
	refresh_button = button(top, "Refresh", func():
		refresh()
		office._on_refresh_button_pressed())
	close_button = button(top, "Close   Esc", close)
	stack.add_child(status)
	status.add_theme_font_size_override("font_size", 22)
	status.modulate = MUTED
	status.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(HSeparator.new())
	stack.add_child(scroll)
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.follow_focus = true
	scroll.add_child(body)
	body.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	body.add_theme_constant_override("separation", 16)
	var feedback := HBoxContainer.new()
	stack.add_child(feedback)
	notice.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	feedback.add_child(notice)
	feedback.add_child(read_more)
	read_more.add_theme_font_size_override("font_size",19)
	read_more.text = "Continue reading  ↓"
	read_more.pressed.connect(func():
		scroll.scroll_vertical += int(scroll.size.y * 0.8))
	scroll.get_v_scroll_bar().changed.connect(update_read_more)
	scroll.get_v_scroll_bar().value_changed.connect(func(_value): update_read_more())
	notice.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	notice.add_theme_font_size_override("font_size", 22)
	notice.modulate = GOLD
	foot.add_theme_constant_override("separation",6)
	stack.add_child(foot)
	for title in PAGES:
		button(foot, title, open.bind(title), 19)
	add_child(room_view)
	room_view.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	room_view.hide()
	add_child(chime)
	var wave := AudioStreamWAV.new()
	wave.mix_rate = 22050
	wave.format = AudioStreamWAV.FORMAT_16_BITS
	var data := PackedByteArray()
	data.resize(8820)
	for i in 4410:
		var t := float(i) / 22050.0
		data.encode_s16(i * 2, int(2000 * sin(TAU * 523 * t) * exp(-28 * t)))
	wave.data = data
	chime.stream = wave
	set_layout(prefs.get_value("journal", "compact", true))

func update_read_more() -> void:
	var track := scroll.get_v_scroll_bar()
	read_more.visible = track.max_value - track.page > 1
	read_more.disabled = track.value + track.page >= track.max_value - 1
	read_more.text = "End of report" if read_more.disabled else "Continue reading  ↓"

func style(fill: String, border: String, padding: int) -> StyleBoxFlat:
	var box := StyleBoxFlat.new()
	box.bg_color = Color(fill)
	box.border_color = Color(border)
	box.set_border_width_all(1)
	box.set_corner_radius_all(12)
	box.set_content_margin_all(padding)
	return box

func button(parent: Control, title: String, action: Callable, font := 23) -> Button:
	var b := Button.new()
	b.text = title
	if parent == body or parent.get_parent() == body:
		b.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	b.custom_minimum_size.y = 54
	b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	b.add_theme_font_size_override("font_size", font)
	b.add_theme_color_override("font_color", PAPER)
	b.add_theme_stylebox_override("normal", style("182f45", "436078", 10))
	b.add_theme_stylebox_override("hover", style("284763", "edc57b", 10))
	b.pressed.connect(action)
	parent.add_child(b)
	return b

func save_settings() -> void:
	for key in ["compact", "motion", "sound", "large", "music"]:
		prefs.set_value("journal", key, get(key))
	prefs.save(settings_path)

func toggle_layout() -> void:
	set_layout(not compact)
	save_settings()

func set_layout(value: bool) -> void:
	compact = value
	bar.visible = compact
	for node in [office.nav_bar_panel, office.bottom_dock, office.left_dock, office.right_dock, office.news_rail]:
		node.visible = not compact
	for key in ["CardYield","CardTax","CardCapacity","CardCorruption","CardBusinessConfidence","CardEconomy","VSeparatorYield","VSeparatorTax","VSeparatorCap","VSeparatorCorr","VSeparatorBci","VSeparatorDefcon"]:
		office.get_node("InterfaceLayer/TopBar/TopBarHBox/" + key).visible = not compact
	if compact:
		office.collapse_all_docks()
		office.dismiss_session_briefing()
		office.guide.dismiss()
	office._layout_header.call_deferred()

func sync(snapshot: Dictionary) -> void:
	var previous_payment = state.get("enterprise", {}).get("paid_date")
	var before := career()
	if shade.visible and (snapshot.get("country_id") != state.get("country_id") or snapshot.is_empty()):
		close()
	state = snapshot
	if Engine.has_meta("founding_cabinet") and state.has("cabinet_formation"):
		Engine.remove_meta("founding_cabinet")
		if not in_opposition() and int(career().get("cycle", 1)) == 1:
			appointments.call_deferred()
	soundtrack()
	var crisis := str(state.get("active_crisis", "None"))
	today_button.text = "Today" if crisis in ["None", ""] else "Today   •   Crisis"
	var rival := in_opposition()
	close_button.text = "Opposition HQ" if rival else "Close   Esc"
	for tab in foot.get_children():
		tab.visible = not rival or tab.get_index() in [0,2,3,4,5]
	foot.get_child(0).text = "Opposition" if rival else "Today"
	close_button.visible = not rival
	if not before.is_empty() and int(career().get("cycle",0)) > int(before.get("cycle",0)):
		office.close_all_modals()
		open("Election")
		return
	if rival and (not shade.visible or not before.get("opposition",false)):
		open("Opposition")
		return
	today_button.modulate = Color.WHITE if crisis in ["None",""] else Color("ffbc91")
	if rival and page == "Opposition" and int(before.get("outreach_wait",0)) > 0 and int(career().get("outreach_wait",0)) == 0:
		open("Opposition")
	elif shade.visible and previous_payment != null and previous_payment != state.get("enterprise", {}).get("paid_date"):
		notice.text = "Independence Day gift deposited. Open Enterprise to review your receipt."
	elif shade.visible and office.office_directive_action != "play_clock" and page != "Appointments":
		notice.text = "New report available. Refresh to see the latest figures."

func _input(event: InputEvent) -> void:
	if room_view.visible and event.is_action_pressed("ui_cancel"):
		room_view.hide()
		get_viewport().set_input_as_handled()
		return
	if shade.visible and event.is_action_pressed("ui_cancel"):
		close()
		get_viewport().set_input_as_handled()

func close() -> void:
	if in_opposition():
		open("Opposition")
		return
	room_view.hide()
	if broadcast:
		broadcast.kill()
	score.adapt(music and not state.is_empty(),false,str(state.get("active_crisis","None")) not in ["None",""])
	shade.hide()
	if slide:
		slide.kill()
	paper.modulate = Color.WHITE

func refresh() -> void:
	open("Today" if page == "Review decision" else page)

func open(title: String) -> void:
	if in_opposition() and title not in ["Opposition","Review decision","Nation","Press","Legacy","Election","Regions"]:
		title = "Opposition"
	room_view.hide()
	if not shade.visible:
		if sound:
			chime.play()
		if animate():
			paper.modulate.a = 0
			slide = create_tween()
			slide.tween_property(paper, "modulate:a", 1.0, 0.18)
	office.guide.dismiss()
	office.dismiss_session_briefing()
	shade.show()
	if broadcast:
		broadcast.kill()
	page = title
	# The footer owns the primary destinations, including the opposition home page.
	close_button.visible = not in_opposition()
	foot.visible = title != "Review decision"
	refresh_button.visible = foot.visible
	for tab in foot.get_children():
		tab.disabled = tab.text == title
		tab.modulate = GOLD if tab.disabled else Color.WHITE
	soundtrack()
	heading.text = title
	status.text = "     •     ".join([str(state.get("country_name","")), str(state.get("simulation_time","")), str(state.get("treasury","")), str(state.get("approval","—")) + " approval", str(state.get("stability","—")) + " stability"])
	notice.text = ""
	for child in body.get_children():
		body.remove_child(child)
		child.queue_free()
	scroll.scroll_vertical = 0
	if state.is_empty() and title != "Departments":
		line("Waiting for a national report. Connect the simulation and refresh.")
		return
	if title in ROOMS:
		var backdrop := room_art(ROOMS[title])
		if title == "Election":
			broadcast_results(backdrop)
	if REPORTS.has(title):
		var report: Dictionary = REPORTS[title]
		line(office.get(report.value).text, GOLD, 32)
		line(report.advice)
		section(report.comparison)
		for related in report.related:
			line(office.get(related).text)
		return
	match title:
		"Security briefing":
			line(office.defcon_label.text, GOLD)
			line(state.get("active_crisis_details", "No current crisis report."))
			line(office.stability_label.text)
			route(body, "Review security orders", office.open_security_modal)
		"Assembly": assembly()
		"Diplomatic hall": diplomatic_hall()
		"Regions": regional_map()
		"Today": today()
		"Agenda": agenda()
		"Opposition": opposition()
		"Enterprise": enterprise()
		"Offers": offers(true)
		"Negotiations": offers(false)
		"Foreign ventures": foreign_ventures()
		"Cabinet": cabinet()
		"Appointments": formation.show_page(self)
		"Nation": nation()
		"Procurement": Accounts.financing(self, "procurement")
		"Budget": Accounts.financing(self, "budget")
		"Taxation": Accounts.financing(self, "taxation")
		"Population": Accounts.financing(self, "people")
		"Environment": Accounts.financing(self, "eco")
		"Agriculture": Accounts.financing(self, "farm")
		"Grid": Accounts.financing(self, "grid")
		"Transport": Accounts.financing(self, "transport")
		"Safety": Accounts.financing(self, "safety")
		"Education": Accounts.financing(self, "education")
		"Healthcare": Accounts.financing(self, "healthcare")
		"Housing": Accounts.financing(self, "housing")
		"Banking": Accounts.financing(self, "banking")
		"Exchange": Accounts.financing(self, "exchange")
		"Debt": Accounts.financing(self, "debt")
		"Commodities": Accounts.commodities(self)
		"Labour": Accounts.labour(self)
		"Business": Accounts.business(self)
		"Revenue": Accounts.revenue(self)
		"National accounts": Accounts.report(self)
		"Infrastructure": Accounts.infrastructure(self)
		"Public works": Accounts.works(self)
		"Fiscal notes": Accounts.laws(self)
		"Press": press()
		"Election": election()
		"Legacy": legacy()
		"Departments": departments()

func line(content, tint := PAPER, font := 24) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = str(content)
	label.modulate = tint
	label.add_theme_font_size_override("font_size", font + (4 if large else 0))
	body.add_child(label)

func section(title: String) -> void:
	body.add_child(HSeparator.new())
	line(title, GOLD, 28)

func row() -> HBoxContainer:
	var actions := HBoxContainer.new()
	actions.add_theme_constant_override("separation", 12)
	body.add_child(actions)
	return actions

func route(parent: Control, label: String, action: Callable) -> void:
	if in_opposition():
		return
	button(parent, label, func():
		close()
		action.call())

func submit(payload: Dictionary) -> void:
	if state.is_empty():
		notice.text = "No national report available."
		return
	if not office.office_directive_id.is_empty():
		notice.text = "Waiting for the previous order."
		return
	office._submit_office_directive(payload)

func confirm_order(title: String, summary: String, payload: Dictionary) -> void:
	var day = state.get("simulation_day")
	var crisis = state.get("active_crisis")
	var role := in_opposition()
	var cycle = career().get("cycle")
	var origin := page
	open("Review decision")
	notice.text = "Check the terms before authorizing this decision."
	section(title)
	line(summary, Color("83e3b1") if payload.get("appointment_mode") == "gems" else PAPER)
	if payload.has("delegate") and payload.delegate:
		line("Finance will chair this meeting. Its effect depends on the minister’s competence.", MUTED)
	var actions := row()
	button(actions, "Return to " + origin, open.bind(origin))
	var signature := "Spend %d gems and appoint" % int(state.cabinet_formation.gem_price) if payload.get("appointment_mode") == "gems" else "Authorize"
	var authorize := button(actions, signature, func():
		open(origin)
		if cycle != career().get("cycle") or role != in_opposition() or day != state.get("simulation_day") or crisis != state.get("active_crisis"):
			notice.text = "Conditions changed. Review the current agenda before signing."
			return
		submit(payload))
	preload("res://DecisionStyle.gd").apply(authorize, preload("res://DecisionStyle.gd").Action.APPROVE)
	authorize.text = "✓  " + signature


func today() -> void:
	Accounts.links(self)
	var accounts = state.get("national_accounts")
	if accounts is Dictionary and accounts.get("economy", {}).has("labour"):
		var alert: String = accounts.economy.labour.alert
		button(body, alert if not alert.is_empty() else "Labour and living costs", open.bind("Labour"))
	var incoming := 0
	for entry in economy().get("offers",[]):
		if entry.inbound and entry.decision == "":
			incoming += 1
	var business := row()
	button(business,"Enterprise and daily gift",open.bind("Enterprise"))
	button(business,"Incoming offers    /    %d" % incoming,open.bind("Offers"))
	cycle_summary()
	var awaiting := 0
	for district in life().get("regions",[]):
		if district.report != "" and district.ending == "":
			awaiting += 1
			selected_region = int(district.id)
	if awaiting > 0:
		button(body,"Citizen follow-ups awaiting a decision    /    %d" % awaiting,open.bind("Regions"))
	var actions := row()
	route(actions, "Open briefings", office.open_briefing_modal)
	button(actions, "Pause simulation" if office.simulation_speed != 0 else "Resume simulation", func():
		office.set_simulation_speed(0 if office.simulation_speed != 0 else 1)
		open("Today"))
	var crisis := str(state.get("active_crisis", "None"))
	if crisis not in ["None", ""]:
		section(crisis)
		line(state.get("active_crisis_details", "Review the emergency dossier."))
		var orders := row()
		for decree in ["civic_relief","austerity"]:
			var relief: bool = decree == "civic_relief"
			var title := "Civic relief" if relief else "Ministerial cuts"
			var detail := "Release R 100,000 for emergency services. Approval and stability should improve." if relief else "Return R 500,000 to reserves. Expect a loss of trust and stability."
			button(orders, title, confirm_order.bind(title, detail, {"action":"crisis_response","decree_type":decree,"confirmed":true}))
	var history: Array = state.get("national_history", [])
	if not history.is_empty():
		var last := event_record(history.back())
		line(last.headline, GOLD)
		line(last.summary, MUTED)
	button(body, "Presidential agenda and meetings", open.bind("Agenda"))
	for item in state.get("chief_of_staff_recommendations", []):
		if item.get("status") == "Pending":
			section(str(item.get("priority", "")) + "    /    " + item.title)
			line(item.summary)
	section("Evening report")
	line(state.get("offline_briefing_summary", "No report available."))
	line(state.get("latest_decision_result", ""), MUTED)

func agenda() -> void:
	if state.has("meetings_today"):
		var held: Array = state.meetings_today
		var delegated := held.has("delegated")
		var left := 2 - held.size() + (2 if delegated else 0)
		section("Presidential agenda    /    %d personal slots left" % left)
		var due = state.get("audit_due_day")
		if due != null:
			if state.simulation_day < due:
				line("The auditors will report on day %d." % due, GOLD)
			else:
				line("The auditors found unexplained invoices. Finance wants time to reconcile them. Citizen groups want the accounts published now.", GOLD)
				line("Reserve a personal slot. A decision after day %d costs public trust." % (due + 1), MUTED)
				if left > 0:
					var review := row()
					for key in ["release_findings","internal_review"]:
						var release: bool = key == "release_findings"
						var choice := "Publish findings" if release else "Review in cabinet"
						var effect := "Disclosure could strengthen public trust and strain relations with Finance." if release else "A private review could stabilize the cabinet and frustrate citizens."
						button(review, choice, confirm_order.bind(choice, effect, {"action":"hold_meeting","topic":key}))
		var finance := ""
		for person in state.get("cabinet", []):
			if person.portfolio == "Finance" and person.is_appointed:
				finance = person.minister_name
		if finance.is_empty():
			line("Appoint a finance minister to delegate one extra meeting each day.", MUTED)
		for key in AGENDA:
			if key == "audit" and due != null:
				continue
			var topic: Array = AGENDA[key]
			if held.has(key):
				line("Completed    /    " + topic[0], MUTED)
				continue
			line(topic[0], GOLD)
			line(topic[1])
			var options := row()
			for assign in [false, true]:
				if assign and (delegated or finance.is_empty()):
					continue
				if not assign and left <= 0:
					continue
				var label := "Delegate to " + finance if assign else "Chair meeting"
				button(options, label, confirm_order.bind(topic[0], topic[1], {"action":"hold_meeting","topic":key,"delegate":assign}))
	else:
		line("Refresh with the updated simulation to schedule meetings.", MUTED)

func appointments(seat: String = "") -> void:
	formation.portfolio = seat
	open("Appointments")

func cabinet() -> void:
	if state.has("cabinet_formation"):
		button(body, "Appointments and legislative review", appointments.bind(""))
	else:
		route(body, "Appointments and cabinet orders", office._on_btn_nav_government_pressed)
	for member in state.get("cabinet", []):
		if not member.is_appointed:
			route(body, "Appoint minister    /    " + member.portfolio, office.open_appointment_modal.bind(member.portfolio))
			continue
		section(member.portfolio + "    /    " + member.minister_name)
		line("Competence  %.0f%%       Loyalty  %.0f%%       Integrity  %.0f%%" % [100 * member.competence, 100 * member.loyalty, 100 * member.integrity], MUTED)
		personality(member)
		for advice in state.get("ministerial_advice", []):
			if advice.portfolio == member.portfolio:
				line(advice.headline)
				line(advice.detailed_advice, MUTED)
				line("Confidence  %s%%     •     Risk  %s" % [advice.confidence_rating, advice.risk_level], GOLD, 20)
		for item in reversed_history():
			var record := event_record(item)
			if record.minister == member.minister_name and record.change != 0:
				line("Last reaction    /    " + record.summary, MUTED)
				break

func nation() -> void:
	Accounts.links(self)
	button(body,"Regional map and citizen petitions",open.bind("Regions"))
	var actions := row()
	route(actions, "Development", office._on_btn_nav_development_pressed)
	route(actions, "Economic council", office._on_nav_economy_pressed)
	if not in_opposition():
		button(actions, "Assembly", open.bind("Assembly"))
	if state.has_all(["approval_rating","stability_rating","treasury_balance"]):
		var city := preload("res://CapitalWindowScenery.gd").new()
		city.custom_minimum_size.y = 300
		body.add_child(city)
		city.set_state_metrics(state.approval_rating, state.stability_rating, str(state.get("active_project","None")), str(state.get("active_crisis","None")), str(state.get("completed_projects_summary","None")), state.treasury_balance)
		city.set_process(animate())
		city.project_marker_clicked.connect(func(_title, _active, _id):
			if in_opposition():
				return
			close()
			office._on_btn_nav_development_pressed())
	var capital := str(state.get("capital_city","")).strip_edges()
	section(("Capital" if capital.is_empty() else capital) + "    /    " + str(state.get("geography", "")))
	line("In progress    /    " + str(state.get("active_project", "—")))
	line(state.get("completed_projects_summary", "—"), MUTED)
	line(state.get("fiscal_report_summary", "—"))
	line(state.get("business_confidence_summary", "—"), MUTED)
	section("Constituencies")
	for group in state.get("campaign_interest_groups", []):
		line("%s    /    Reputation  %s" % [group.name, group.player_reputation], GOLD)
		line(group.demands)
		line("Endorsement    /    " + str(group.get("endorsed_candidate", "—")), MUTED)

func press() -> void:
	route(body, "Review press responses", office.open_media_desk_modal)
	for report in state.get("media_reports", []):
		if report.get("is_suppressed", false):
			continue
		section("%s    /    Day %s" % [report.get("outlet_name","Press"),report.get("published_day","—")])
		line(report.headline, PAPER, 28)
		line(report.get("article_summary",""), MUTED)
		line("Credibility  %s    •    Reach  %s    •    %s" % [report.get("outlet_credibility","—"), report.get("outlet_reach","—"), report.get("sentiment","—")], GOLD, 20)

func vote(label: String, value: float, color: String) -> void:
	line("%s     %.1f%%" % [label, value])
	var meter := ProgressBar.new()
	meter.custom_minimum_size.y = 22
	meter.show_percentage = false
	meter.add_theme_stylebox_override("fill", style(color, color, 0))
	body.add_child(meter)
	if animate() and page == "Election":
		meter.create_tween().tween_property(meter, "value", value, 0.45)
	else:
		meter.value = value

func election() -> void:
	cycle_summary()
	if state.get("election_resolved",false):
		section("Founding election")
		line(state.get("election_summary",""))
	if not career().is_empty():
		line("Every 12 hours of play, voters decide who governs. Losing moves you into opposition in this country. Winning restores executive authority.", MUTED)
	route(body, "Open campaign headquarters", office._on_nav_campaign_pressed)
	if not career().is_empty():
		section("Voter assessment")
		line(career().get("accountability", "District trust and delivered commitments affect the ballot."))
		if not str(career().get("last_accountability", "")).is_empty():
			line("Previous ballot    /    " + str(career().last_accountability), MUTED)
		section("Current support")
		for key in ["player_support","opponent_support"]:
			if career().get(key) != null:
				vote("Your party" if key == "player_support" else "Rival party",career()[key],"dcaf62" if key == "player_support" else "689eca")
		line("Approval above 50% helps the governing party at the ballot. Below 50% it helps the opposition. Ties favor the government.", MUTED)
	else:
		line("Refresh with the updated simulation to see the play clock.", MUTED)

func event_record(item: Dictionary) -> Dictionary:
	return {"headline":item.get("headline",item.get("Headline","")), "summary":item.get("summary",item.get("Summary","")), "minister":item.get("minister",item.get("Minister","")), "change":item.get("loyalty_change",item.get("LoyaltyChange",item.get("loyaltyChange",0)))}

func reversed_history() -> Array:
	var entries: Array = state.get("national_history", []).duplicate()
	entries.reverse()
	return entries

func legacy() -> void:
	if not str(state.get("current_president","")).is_empty():
		line("Serving president    /    " + str(state.current_president),GOLD)
	section("Presidential terms")
	for term in state.get("presidential_terms", []):
		line("%s    /    %s" % [term.get("President",term.get("president","")),term.get("Party",term.get("party",""))])
	var records := reversed_history()
	if records.is_empty():
		line("No events have been recorded yet.", MUTED)
	elif state.has("approval_rating"):
		var first: Dictionary = records.back()
		var initial = first.get("Approval", first.get("approval"))
		if initial != null:
			line("Approval since the earliest visible record    /    %+.1f points" % (state.approval_rating - initial), GOLD)
	for item in records:
		var event := event_record(item)
		section(event.headline)
		line(event.summary)
		line("Treasury  R %s     •     Approval  %s%%" % [item.get("Treasury",item.get("treasury","—")),item.get("Approval",item.get("approval","—"))], MUTED)

func departments() -> void:
	button(body,"Enterprise, agreements and overseas investment",open.bind("Enterprise"))
	var rooms := row()
	for title in ["Regions","Assembly","Diplomatic hall"]:
		button(rooms,title,open.bind(title))
	section("Government")
	var links := {"Briefings":office._on_nav_briefings_pressed, "Cabinet appointments":office._on_btn_nav_government_pressed, "Economy":office._on_btn_nav_economy_pressed, "Policy":office._on_btn_nav_policy_pressed, "Development":office._on_btn_nav_development_pressed, "Diplomacy":office._on_btn_nav_diplomacy_pressed, "Security":office._on_btn_nav_security_pressed, "Messages":office._on_btn_nav_messages_pressed, "Buffs":office._on_btn_nav_buffs_pressed, "Command":office._on_btn_nav_command_pressed, "Office decor":office._on_nav_customise_pressed, "Data desk":office._on_switch_to_desk_button_pressed}
	var actions: HBoxContainer
	var count := 0
	for title in links:
		if count % 3 == 0:
			actions = row()
		route(actions, title, links[title])
		count += 1
	button(body, "Interface settings    F10", office.find_child("DisplayModeButton", true, false).open_settings)
	section("Journal preferences")
	for key in ["motion","sound","music","large"]:
		var title: String = {"music":"Adaptive music","motion":"Animation","sound":"Opening chime","large":"Large text"}[key]
		button(body, title + ("    On" if get(key) else "    Off"), toggle.bind(key))

func toggle(key: String) -> void:
	set(key, not get(key))
	save_settings()
	refresh()


const ROOMS := {"Cabinet":0,"Assembly":1,"Press":2,"Election":3,"Legacy":4,"Diplomatic hall":5}
const ROOM_ART := preload("res://assets/offices/state_rooms.png")
var score := preload("res://PresidentialScore.gd").new()
var music := true
var selected_region := 0
var broadcast: Tween
var election_banner: Label
var room_view := ColorRect.new()
var results_bar: ProgressBar
var final_support := 0.0

func soundtrack() -> void:
	score.adapt(music and not state.is_empty(), shade.visible and page == "Election", str(state.get("active_crisis","None")) not in ["None",""])

func life() -> Dictionary:
	var report = state.get("presidential_life")
	return report if report is Dictionary else {}

func visit_room(title: String) -> void:
	open(title)
	if page == title and not state.is_empty():
		enter_room(body.get_child(0).texture)

func room_art(id: int) -> TextureRect:
	var art := TextureRect.new()
	var atlas := AtlasTexture.new()
	atlas.atlas = ROOM_ART
	atlas.region = Rect2(2 + (id % 2) * 768, 2 + floori(id / 2.0) * 341, 764, 337)
	art.texture = atlas
	art.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	art.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	art.custom_minimum_size.y = 338
	art.mouse_filter = Control.MOUSE_FILTER_IGNORE
	body.add_child(art)
	var expand := button(art,"Enter room",enter_room.bind(atlas),19)
	expand.set_anchors_and_offsets_preset(Control.PRESET_TOP_RIGHT)
	expand.offset_right = -12
	expand.offset_left = -180
	expand.offset_top = 10
	expand.offset_bottom = 65
	if animate():
		art.modulate.a = 0.35
		art.create_tween().tween_property(art, "modulate:a", 1.0, 0.32)
	return art

func personality(member: Dictionary) -> void:
	for profile in life().get("ministers", []):
		if profile.id != member.get("minister_id"):
			continue
		line("%s     /     Ambition  %d" % [profile.disposition,profile.ambition], GOLD)
		line(profile.priority)
		for memory in profile.memories:
			line(memory, MUTED, 20)
		if member.loyalty < 0.3:
			line("A further disagreement could trigger a resignation.", Color("ffb293"))
		return

func order(parent: Control, title: String, topic: String, detail: String) -> void:
	if in_opposition():
		return
	var held: Array = state.get("meetings_today", [])
	var free := 2 - held.size() + (2 if held.has("delegated") else 0)
	var action := button(parent,title,confirm_order.bind(title,detail + " This uses one personal meeting.",{"action":"hold_meeting","topic":topic}))
	action.disabled = free <= 0
	action.tooltip_text = "No personal meetings left today" if action.disabled else detail

func regional_map() -> void:
	var records: Array = life().get("regions",[])
	if records.is_empty():
		line("Refresh the presidency to load district records.", MUTED)
		return
	selected_region = clampi(selected_region,0,records.size()-1)
	var current: Dictionary = records[selected_region]
	var atlas := preload("res://RegionalAtlas.gd").new()
	body.add_child(atlas)
	atlas.configure(records, selected_region)
	atlas.selected.connect(func(index: int):
		selected_region = index
		open("Regions"))
	section("%s    /    %s    •    Development %d" % [current.name,current.citizen,current.development])
	line("“" + current.request + "”")
	var suffix := ":" + str(int(current.id))
	if current.decision == "":
		var choices := row()
		order(choices,current.project + "    R 75,000","fund" + suffix, current.project + " for R 75,000. Expect a letter tomorrow.")
		order(choices,current.alternative,"redirect" + suffix,current.alternative + " using existing resources. Expect a letter tomorrow.")
	else:
		line(current.project if current.decision == "fund" else current.alternative, GOLD)
		if current.report == "":
			line("Expect a follow-up on day %d." % current.due,MUTED)
		else:
			line("“" + current.report + "”")
			if current.ending == "":
				var choices := row()
				order(choices,"Back partnership    R 15,000","partner" + suffix, "Release R 15,000 to support the community proposal.")
				order(choices,"Decline partnership","decline" + suffix, "Keep the funds in reserve. Local trust will suffer.")
			else:
				line(current.ending, GOLD)
	line("Select a district for its petition. Green marks completed work. Gold marks your selection.",MUTED,20)

func broadcast_results(studio: TextureRect) -> void:
	var frames: Array[String] = []
	var result = life().get("result")
	if result is Dictionary:
		frames.append("NATIONAL RESULTS     /     DAY %d" % result.day)
		frames.append("%s     %.1f%%      •      %s     %.1f%%" % [result.winner,result.support,result.runner,result.runner_support])
		frames.append("WINNER     /     " + result.winner)
		frames.append(("MANDATE RENEWED     /     " if result.incoming == result.outgoing else "NEW PRESIDENT     /     ") + result.incoming)
	elif state.get("election_resolved", false):
		frames.append("FOUNDING ELECTION")
		frames.append("Your vote     %.1f%%" % state.get("election_tally", 0))
		frames.append("PRESIDENCY WON" if state.get("election_won", false) else "YOUR PARTY ENTERS OPPOSITION")
	else:
		frames.append("CAMPAIGN DESK     /     POLLING")
		if career().get("player_support") != null:
			frames.append("Your party     %.1f%%" % career().player_support)
	var strip := PanelContainer.new()
	studio.add_child(strip)
	strip.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	strip.offset_top = -80
	strip.add_theme_stylebox_override("panel",style("08162bf5","b59957",12))
	election_banner = Label.new()
	strip.add_child(election_banner)
	election_banner.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	election_banner.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	election_banner.add_theme_font_size_override("font_size",26)
	election_banner.modulate = GOLD
	results_bar = null
	if result is Dictionary:
		results_bar = ProgressBar.new()
		strip.add_sibling(results_bar)
		results_bar.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
		results_bar.offset_top = -10
		results_bar.show_percentage = false
		results_bar.add_theme_stylebox_override("fill",style("edc57b","edc57b",0))
		results_bar.add_theme_stylebox_override("background",style("6590ac","6590ac",0))
		final_support = result.support
	var buttons := row()
	button(buttons,"Replay broadcast",play_frames.bind(frames)).disabled = not animate()
	button(buttons,"Final frame",finish_frames.bind(frames.back()))
	play_frames(frames)
	if result is Dictionary:
		line("%s   %.1f%%     •     %s   %.1f%%" % [result.winner,result.support,result.runner,result.runner_support], GOLD)
		line("Presidency    /    " + result.outgoing + "   →   " + result.incoming)

func finish_frames(text: String) -> void:
	if broadcast:
		broadcast.kill()
	if is_instance_valid(results_bar):
		results_bar.value = final_support
	election_banner.text = text
	election_banner.modulate.a = 1.0

func play_frames(frames: Array[String]) -> void:
	finish_frames(frames[0] if animate() else frames.back())
	if not animate():
		return
	broadcast = create_tween()
	if is_instance_valid(results_bar):
		results_bar.value = 0
		broadcast.tween_property(results_bar,"value",final_support,2.8).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
		# The reporting bar fills during the opening card.
	for frame in frames:
		broadcast.tween_property(election_banner,"modulate:a",0.0,0.16)
		broadcast.tween_callback(election_banner.set_text.bind(frame))
		broadcast.tween_property(election_banner,"modulate:a",1.0,0.23)
		broadcast.tween_interval(2.3)

func assembly() -> void:
	line(state.get("legislature_chamber_status","Chamber report pending"),GOLD)
	line("Government  %s       Opposition  %s       Independents  %s" % [state.get("legislature_seats_ruling","—"),state.get("legislature_seats_opposition","—"),state.get("legislature_seats_independent","—")])
	route(body,"Review bills and policy",office._on_btn_nav_policy_pressed)
	button(body,"Hear citizen petitions",open.bind("Regions"))

func diplomatic_hall() -> void:
	line(state.get("diplomacy_summary","No diplomatic report available."))
	route(body,"Open diplomacy and trade",office._on_nav_diplomacy_pressed)
	route(body,"Review correspondence",office._on_btn_nav_messages_pressed)


func enter_room(atlas: AtlasTexture) -> void:
	for child in room_view.get_children():
		room_view.remove_child(child)
		child.queue_free()
	var room := TextureRect.new()
	room.texture = atlas
	room.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	room.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	room_view.add_child(room)
	room.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var title := Label.new()
	room_view.add_child(title)
	title.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	title.offset_top = 22
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title.modulate = GOLD
	title.add_theme_font_size_override("font_size",32)
	title.text = str(state.get("country_name","")) + "     /     " + page
	var controls := HBoxContainer.new()
	room_view.add_child(controls)
	controls.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	controls.offset_left = 90
	controls.offset_right = -90
	controls.offset_top = -94
	controls.offset_bottom = -18
	controls.add_theme_constant_override("separation",16)
	button(controls,"Return to " + page,room_view.hide)
	match page:
		"Cabinet":
			route(controls,"Appointments",office._on_btn_nav_government_pressed)
			button(controls,"Chair a meeting",open.bind("Agenda"))
		"Assembly":
			route(controls,"Bills and policy",office._on_btn_nav_policy_pressed)
			button(controls,"Hear petitions",open.bind("Regions"))
		"Press":
			route(controls,"Press responses",office.open_media_desk_modal)
			button(controls,"Visit the studio",open.bind("Election"))
		"Election":
			route(controls,"Campaign headquarters",office._on_nav_campaign_pressed)
		"Legacy":
			button(controls,"Election record",open.bind("Election"))
			button(controls,"Explore the districts",open.bind("Regions"))
		"Diplomatic hall":
			route(controls,"Bilateral talks",office._on_nav_diplomacy_pressed)
			route(controls,"Correspondence",office._on_btn_nav_messages_pressed)
	room_view.show()
	if animate():
		room.modulate.a = 0
		room.create_tween().tween_property(room,"modulate:a",1.0,0.26)


func career() -> Dictionary:
	return life().get("career",{})

func in_opposition() -> bool:
	return career().get("opposition",false)

func cycle_summary() -> void:
	if career().is_empty():
		return
	line("Cycle %d    •    %s    •    %s" % [career().cycle,career().get("player_party",""),"Opposition" if in_opposition() else "In government"],GOLD)
	line("")
	office.playing.clock_label = body.get_child(-1)
	office.playing.update_label()
	if page == "Election" and career().get("last_result","") != "":
		line(career().last_result,MUTED,21)

func opposition() -> void:
	var links := row()
	button(links,"District reports",open.bind("Regions"))
	button(links,"Sign out",office._on_sign_out_button_pressed)
	cycle_summary()
	line("Build support to regain office. Spending and appointments stay with the government.",MUTED,21)
	vote("Your party",career().player_support,"dcaf62")
	vote("Government",career().opponent_support,"689eca")
	line("Choose an activity    /    No treasury cost", GOLD)
	var remaining := int(career().outreach_wait)
	if remaining > 0:
		line("Next activity in " + preload("res://PlayingTime.gd").duration(remaining) + " of play.", GOLD)
		office.playing.wait_label = body.get_child(-1)
	var actions := {"listen":["Listening tour",0.6,5],"coalition":["Build a coalition",1.8 if state.approval_rating >= 60 else 1.0,15],"scrutiny":["Spending inquiry",2.0 if state.approval_rating < 50 else 0.8,10]}
	var choices := row()
	for key in actions:
		var item: Array = actions[key]
		var gain := minf(95.0 - float(career().player_support),float(item[1]) * (0.5 if career().last_action == key else 1.0))
		var detail := "Your party moves from %.2f%% to %.2f%% support. The next activity unlocks after %d minutes of play. No public funds are used." % [career().player_support,career().player_support + gain,item[2]]
		var b := button(choices,"%s\n+%.2f points    /    %d min" % [item[0],gain,item[2]],confirm_order.bind(item[0],detail,{"action":"opposition_action","activity":key}),21)
		b.disabled = remaining > 0 or gain <= 0
	line("Repeating an activity halves its gain. Inquiries work best below 50% government approval. Coalitions work best at 60% or higher.",MUTED,21)
	gift()
	if career().player_support >= 95:
		line("Support has reached its 95% ceiling.", GOLD)

var selected_firm := ""

func economy() -> Dictionary:
	var report = state.get("enterprise")
	return report if report is Dictionary else {}

func gift() -> void:
	if economy().is_empty():
		return
	var data := economy()
	line("Independence Day     /     Founded " + str(data.independence), GOLD)
	line(data.get("receipt","") if data.get("receipt","") != "" else "Your daily Independence Day gift is ready.",PAPER,21)
	line("A new gift arrives each calendar day at midnight WAT. Treasury and gems belong to the country.", MUTED,20)

func commercial_offer(item: Dictionary) -> void:
	section(item.sponsor)
	line("Their priority    /    " + item.aim, GOLD,22)
	line(item.terms)
	var detail := "R %s public cost   •   Output %+d   •   Approval %+d   •   Stability %+d   •   Corruption %+d" % [office._format_number_commas(item.cost),item.output,item.approval,item.stability,item.influence]
	line(detail,MUTED,22)
	if item.decision != "":
		line(item.decision,GOLD)
		return
	var buttons := row()
	var payload := {"action":"enterprise","id":item.id,"choice":"sign"}
	button(buttons,"Sign agreement",confirm_order.bind(item.sponsor,item.terms + " " + detail,payload))
	var revised := payload.duplicate()
	revised.choice = "safeguard"
	button(buttons,"Add oversight",confirm_order.bind(item.sponsor,detail + ". Independent review costs an extra R 15,000, adds one approval point and prevents any corruption increase.",revised))
	var decline := payload.duplicate()
	decline.choice = "decline"
	button(buttons,"Decline",confirm_order.bind(item.sponsor,"No expense. Disappointed supporters cost 0.5 approval points. This closes the proposal.",decline))

func enterprise() -> void:
	var data := economy()
	if data.is_empty():
		line("Refresh to load the national business register.")
		return
	var nav := row()
	button(nav,"Incoming offers",open.bind("Offers"))
	button(nav,"Seek agreements",open.bind("Negotiations"))
	button(nav,"Foreign ventures",open.bind("Foreign ventures"))
	gift()
	section("Local production")
	line("Output change    R %+.0f     •     Taxes reinvested    R %.0f" % [data.output,data.reinvested])
	line("Foreign tax available for domestic suppliers    R %.2f" % data.available,GOLD)
	if data.available >= 1:
		button(body,"Reinvest collected taxes",confirm_order.bind("Local production","Use R %.0f of collected tax from the treasury to increase domestic output by R %.0f." % [floor(data.available),round(floor(data.available)*1.2)],{"action":"enterprise","choice":"reinvest"}))
	for venture in data.ventures:
		section(venture.name)
		line("%s    /    R %.0f taxable profit per day    /    %.1f%% tax" % [venture.market,venture.profit,venture.tax*100])
		line("Total tax paid at home    R %.2f" % venture.paid,GOLD)
	section("Signed and declined agreements")
	for item in data.offers:
		if item.decision != "":
			line(item.sponsor + "    /    " + item.decision)

func offers(incoming: bool) -> void:
	button(body,"Return to enterprise",open.bind("Enterprise"))
	line("These organizations approached the presidency." if incoming else "Approach an organization directly. Each agreement can be settled once.",MUTED)
	var count := 0
	for item in economy().get("offers",[]):
		if item.decision == "" and (not incoming or item.inbound):
			commercial_offer(item)
			count += 1
	if count == 0:
		line("No outstanding offers here. Review your agreements in Enterprise.")

func foreign_ventures() -> void:
	button(body,"Return to enterprise",open.bind("Enterprise"))
	line("Each firm can open one overseas operation. The government pays R 20,000 for trade promotion. The firm commits 10% of its available capital.",MUTED)
	var companies: Array = economy().get("firms",[])
	if companies.is_empty():
		line("No eligible domestic firms remain.")
		return
	for firm in companies:
		button(body,firm.name + "    /    " + firm.sector,choose_company.bind(firm.id))
	for firm in companies:
		if firm.id != selected_firm:
			continue
		section(firm.name)
		line("Private investment    R %.0f    •    Home tax rate    %.1f%%" % [firm.capital,state.corporate_tax_rate * 100])
		for market in state.get("diplomatic_profiles",[]):
			if market.country_id == state.country_id:
				continue
			if not market.has("venture_rate"):
				line("Refresh the country briefing for a current investment quote.", MUTED)
				continue
			var profit := roundi(firm.capital * float(market.venture_rate))
			var tax := profit * float(state.corporate_tax_rate)
			var detail := "%s invests R %.0f in %s. Public promotion costs R 20,000. Expected daily taxable profit is R %d, generating R %.2f in home taxes at the current rate. Taxes settle on the next calendar day." % [firm.name,firm.capital,market.country_name,profit,tax]
			button(body,"%s    /    R %.2f daily home tax" % [market.country_name,tax],confirm_order.bind("Open an overseas operation",detail,{"action":"enterprise","choice":"expand","id":firm.id,"market":market.country_id}))

func choose_company(id: String) -> void:
	selected_firm = id
	open("Foreign ventures")
