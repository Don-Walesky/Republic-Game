extends RefCounted

const GREEN := Color("83e3b1")
const GOLD := Color("f1ca83")
const MUTED := Color("b4c9da")
var journal
var portfolio := ""
var clock: Label
var last_second := -1

func show_page(host) -> void:
	journal = host
	var info: Dictionary = host.state.get("cabinet_formation", {})
	if info.is_empty() or host.in_opposition(): return
	var remaining := int(info.free)
	if info.portfolio == "" and remaining == 0 and int(info.speed_ups) > 0:
		host.notice.text = "One speed-up is available. Use it during a hearing to move straight to your signature."
	if remaining == 5 and int(host.career().get("cycle", 1)) == 1:
		host.section("Welcome, " + str(host.state.get("player_title", "President")))
		host.line("Your first five appointments take effect immediately. Start with Finance to delegate meetings, Interior to tackle corruption or Infrastructure to deliver projects.", MUTED, 21)
	elif remaining > 0:
		host.section("Build your first cabinet")
	else:
		host.section("Legislative appointments")
	host.line("%d / 5 free appointments left    •    %d gems    •    %d hearing speed-ups" % [remaining, int(info.gems), int(info.speed_ups)], GOLD, 23)
	if remaining > 0:
		host.line("Your fifth free appointment earns one speed-up. Replacements use a slot. Dismissals do not restore slots.", MUTED, 19)
	else:
		host.line("Vetting  4 min    /    Interview  3 min    /    Ratification  3 min    /    Your signature", MUTED, 20)
	if info.portfolio != "":
		hearing(info)
		return
	if portfolio != "" and info.nominees.has(portfolio):
		choices(info)
		return
	var row: HBoxContainer
	var count := 0
	for seat in host.state.get("cabinet", []):
		if count % 2 == 0: row = host.row()
		var title := str(seat.portfolio).capitalize() + "    /    " + (str(seat.minister_name) if seat.is_appointed else "Vacant")
		host.button(row, title, select.bind(seat.portfolio), 20)
		count += 1
	host.button(host.body, "Review cabinet performance", host.open.bind("Cabinet"), 20)

func select(seat: String) -> void:
	portfolio = seat
	journal.open("Appointments")

func request(info: Dictionary, kind: String, mode: String) -> Dictionary:
	return {"action":"appoint_minister", "portfolio":portfolio, "candidate_type":kind,
		"appointment_mode":mode, "confirmed":true, "cabinet_revision":int(info.revision)}

func effects(kind: String) -> String:
	if kind == "technocrat":
		return "90% competence and integrity. Approval +1.5, corruption −6, party support −3."
	return "95% loyalty, 45% competence and integrity. Party support +3, approval −1.5, corruption +8."

func choices(info: Dictionary) -> void:
	journal.button(journal.body, "‹  All ministries", select.bind(""), 20)
	var incumbent := ""
	for seat in journal.state.get("cabinet", []):
		if seat.portfolio == portfolio and seat.is_appointed: incumbent = seat.minister_name
	journal.section(portfolio.capitalize() + ("    /    Vacant" if incumbent == "" else "    /    Replacing " + incumbent))
	for kind in ["technocrat", "loyalist"]:
		var nominee := str(info.nominees[portfolio][kind])
		if nominee == incumbent: continue
		journal.line(nominee + "    •    " + kind.capitalize(), GOLD, 23)
		journal.line(effects(kind), MUTED, 19)
		var row: HBoxContainer = journal.row()
		var free := int(info.free) > 0
		var title := "Appoint free" if free else "Nominate  •  10 min"
		var terms := "Uses one free appointment." if free else "The sitting minister stays until you confirm after the hearing."
		journal.button(row, title, journal.confirm_order.bind(nominee + "    /    " + portfolio, terms + " " + effects(kind), request(info, kind, "standard")), 20)
		premium(row, info, kind)
	if incumbent != "":
		journal.button(journal.body, "Dismiss " + incumbent, journal.confirm_order.bind("Vacate " + portfolio, "You will lose this minister’s services. No appointment is refunded.", request(info, "dismiss", "standard")), 19)

func premium(parent: Control, info: Dictionary, kind: String) -> void:
	var price := int(info.gem_price)
	var balance := int(info.gems)
	var nominee := str(info.nominees[portfolio][kind])
	var summary := "Spend %d gems now    •    %d → %d gems\n%s\nAll five minister ratings at least 95%%. No rating decreases, no political penalties and no free slot used." % [price, balance, balance - price, info.benefits]
	var title := "Appoint " + nominee + " to " + portfolio.capitalize()
	var btn: Button = journal.button(parent, "Instant  •  %d gems  •  95%%+ ratings" % price, journal.confirm_order.bind(title, summary, request(info, kind, "gems")), 20)
	btn.disabled = balance < price
	btn.tooltip_text = summary if not btn.disabled else "You need %d more gems." % (price - balance)
	btn.add_theme_color_override("font_color", GREEN)

func hearing(info: Dictionary) -> void:
	portfolio = info.portfolio
	var kind := str(info.candidate)
	var nominee := str(info.nominees[portfolio][kind])
	journal.section(nominee + "    /    " + portfolio.capitalize())
	clock = Label.new()
	clock.add_theme_font_size_override("font_size", 26)
	clock.modulate = GOLD
	journal.body.add_child(clock)
	last_second = -1
	var left := seconds_left(info)
	update_clock(left)
	journal.line(effects(kind), MUTED, 20)
	if left > 0:
		journal.line("Your nominee takes office only after you sign. The countdown continues while you are away.", MUTED, 20)
		if int(info.speed_ups) > 0:
			journal.button(journal.body, "Finish hearing  •  1 speed-up", journal.confirm_order.bind("Expedite legislative review", "Spend one speed-up to finish the hearing. You still decide when to sign.", request(info, kind, "speed_up")))
	else:
		journal.button(journal.body, "Confirm appointment", journal.confirm_order.bind("Sign the commission for " + nominee, effects(kind), request(info, kind, "confirm")))
	premium(journal.body, info, kind)

func seconds_left(info: Dictionary) -> int:
	return maxi(0, ceili(float(info.ready_at) - Time.get_unix_time_from_system()))

func update_clock(left: int) -> void:
	last_second = left
	var phase := "Vetting" if left > 360 else ("Interview" if left > 180 else "Ratification")
	clock.text = "%s    •    %02d:%02d remaining" % [phase, left / 60, left % 60] if left else "Ratified    •    Awaiting your signature"

func tick() -> void:
	if not is_instance_valid(clock) or journal.page != "Appointments" or not journal.shade.visible: return
	var info: Dictionary = journal.state.get("cabinet_formation", {})
	if info.get("portfolio", "") == "": return
	var left := seconds_left(info)
	if left == last_second: return
	if left == 0: journal.open("Appointments")
	else: update_clock(left)
