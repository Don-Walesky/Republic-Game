extends RefCounted

const GOLD := Color("f4cd7f")
const MUTED := Color("bfd2e5")
const GREEN := Color("91e3bd")
const RED := Color("ffaaa1")

static func money(value: float) -> String:
	var digits := str(roundi(absf(value)))
	var amount := ""
	for i in digits.length():
		if i and (digits.length() - i) % 3 == 0: amount += ","
		amount += digits[i]
	return ("−R " if value < 0 else "R ") + amount

static func change(value: float) -> String:
	return ("+" if value > 0 else "") + money(value)

static func links(book) -> void:
	var data: Dictionary = book.state.get("national_accounts", {})
	if data.is_empty():
		book.button(book.body, "Load economic report", book.submit.bind({"action":"refresh_governance"}))
		return
	var row: HBoxContainer = book.row()
	book.button(row, "GDP  %s    •    HDI  %.4f" % [money(data.gdp), data.hdi], book.open.bind("National accounts"), 20)
	if not book.in_opposition():
		book.button(row, "Development", book.open.bind("Public works"), 20)
		book.button(row, "Legislation", book.open.bind("Fiscal notes"), 20)

static func financing(book, section: String) -> void:
	var report: Dictionary = book.state.national_accounts.get("economy", {}).get(section, {})
	if section == "procurement":
		book.button(book.body, "Return to Public Works", book.open.bind("Public works"), 20)
	if section == "budget":
		book.button(book.body, "Review capital projects", book.open.bind("Public works"), 20)
	if section == "taxation":
		book.button(book.body, "Business audits and incentives", book.open.bind("Business"), 20)
		book.button(book.body, "Property taxes", book.open.bind("Housing"), 20)
	if section == "people":
		book.button(book.body, "Workforce and wages", book.open.bind("Labour"), 20)
	if section == "eco":
		book.button(book.body, "Build environmental facilities", book.open.bind("Public works"), 20)
	if section == "farm":
		book.button(book.body, "Build rural facilities", book.open.bind("Public works"), 20)
		book.button(book.body, "Food reserves and trade", book.open.bind("Commodities"), 20)
	if section == "grid":
		book.button(book.body, "Build power stations", book.open.bind("Public works"), 20)
	if section == "transport":
		book.button(book.body, "Build transport and tourism facilities", book.open.bind("Public works"), 20)
	if section == "safety":
		book.button(book.body, "Build public safety facilities", book.open.bind("Public works"), 20)
	book.button(book.body, "Revenue and monetary policy", book.open.bind("Revenue"), 20)
	for group in report.get("groups", []):
		book.section(group.title)
		for line in group.lines:
			book.line(line, MUTED, 21)
	book.section({"procurement":"Bids, awards and contract oversight", "budget":"Appropriations and legislative review", "taxation":"Tax rates, exemptions and compliance", "people":"Retirement, families and immigration", "eco":"Pollution controls and disaster response", "farm":"Land, farm credit and food tariffs", "grid":"Tariffs and emergency operations", "transport":"Fares, services and tourism", "safety":"Policing, courts and corrections", "education":"Teaching, scholarships and research", "healthcare":"Health programmes and supplies", "housing":"Land allocation and property tax", "banking":"Banking policies and interventions", "exchange":"Fund and market orders"}.get(section, "Financing and repayments"))
	for option in report.get("options", []):
		book.button(book.body, option.text, review_policy.bind(book, option), 20)

static func commodities(book) -> void:
	var report: Dictionary = book.state.national_accounts.get("economy", {}).get("commodities", {})
	book.button(book.body, "Revenue and monetary policy", book.open.bind("Revenue"), 20)
	for group in report.get("groups", []):
		book.section(group.title)
		for line in group.lines:
			book.line(line, MUTED, 21)
	book.section("Production and exchange orders")
	for option in report.get("options", []):
		book.button(book.body, option.text, review_policy.bind(book, option), 20)

static func labour(book) -> void:
	var report: Dictionary = book.state.national_accounts.get("economy", {}).get("labour", {})
	book.button(book.body, "Revenue and monetary policy", book.open.bind("Revenue"), 20)
	for group in report.get("groups", []):
		book.section(group.title)
		for line in group.lines:
			book.line(line, MUTED, 21)
		if group.title == "Collective bargaining":
			for option in report.get("options", []):
				if option.key.split("/")[1] in ["accept", "compromise", "wage"]:
					book.button(book.body, option.text, review_policy.bind(book, option), 20)
	for option in report.get("options", []):
		if option.key.split("/")[1] not in ["accept", "compromise", "wage"]:
			book.button(book.body, option.text, review_policy.bind(book, option), 20)

static func business(book) -> void:
	var market: Dictionary = book.state.national_accounts.get("economy", {}).get("market", {})
	book.button(book.body, "Revenue and monetary policy", book.open.bind("Revenue"), 20)
	for group in market.get("groups", []):
		book.section(group.title)
		for line in group.lines:
			book.line(line, MUTED, 21)
	book.section("Investment invitations, tax administration and industry rates")
	for option in market.get("options", []):
		book.button(book.body, option.text, review_policy.bind(book, option), 20)

static func revenue(book) -> void:
	var data: Dictionary = book.state.national_accounts.get("economy", {})
	if data.is_empty():
		book.button(book.body, "Update revenue report", book.submit.bind({"action":"refresh_governance"}))
		return
	book.button(book.body, "National accounts", book.open.bind("National accounts"), 20)
	book.button(book.body, "Labour and living costs", book.open.bind("Labour"), 20)
	book.button(book.body, "Procurement and contracts", book.open.bind("Procurement"), 20)
	book.button(book.body, "National budget and fiscal planning", book.open.bind("Budget"), 20)
	book.button(book.body, "Taxation and revenue administration", book.open.bind("Taxation"), 20)
	book.button(book.body, "Population and migration policies", book.open.bind("Population"), 20)
	book.button(book.body, "Environment and disasters", book.open.bind("Environment"), 20)
	book.button(book.body, "Agriculture and food security", book.open.bind("Agriculture"), 20)
	book.button(book.body, "Electricity and national grid", book.open.bind("Grid"), 20)
	book.button(book.body, "Transport, logistics and tourism", book.open.bind("Transport"), 20)
	book.button(book.body, "Public safety and justice", book.open.bind("Safety"), 20)
	book.button(book.body, "Education and research", book.open.bind("Education"), 20)
	book.button(book.body, "Healthcare and public health", book.open.bind("Healthcare"), 20)
	book.button(book.body, "Housing and real estate", book.open.bind("Housing"), 20)
	book.button(book.body, "Banking and financial stability", book.open.bind("Banking"), 20)
	book.button(book.body, "Stock exchange and sovereign fund", book.open.bind("Exchange"), 20)
	book.button(book.body, "Debt and sovereign credit", book.open.bind("Debt"), 20)
	book.button(book.body, "Commodities and production", book.open.bind("Commodities"), 20)
	book.button(book.body, "Business and tax administration", book.open.bind("Business"), 20)
	for group in data.groups:
		book.section(group.title)
		for line in group.lines:
			book.line(line, MUTED, 21)
		if group.title == "Monetary policy rate":
			for option in data.options:
				if option.key.begins_with("economy/mpr/"):
					book.button(book.body, option.text, review_policy.bind(book, option), 20)
	book.section("Tax and ministry decisions")
	for option in data.options:
		if not option.key.begins_with("economy/mpr/"):
			book.button(book.body, option.text, review_policy.bind(book, option), 20)

static func review_policy(book, option: Dictionary) -> void:
	book.confirm_order("Economic policy", option.text, {"action":"start_project", "project_type":"manage/" + option.key, "confirmed":true})

static func report(book) -> void:
	book.button(book.body, "Revenue and monetary policy", book.open.bind("Revenue"), 21)
	var data: Dictionary = book.state.national_accounts
	var delta := float(data.change)
	if data.has("quarterly_budget"):
		book.line("Quarterly ministry spending including governance    " + money(data.quarterly_budget), MUTED, 20)
	book.line("GDP    %s" % money(data.gdp), GOLD, 32)
	book.line("%s since the opening report    •    %s per resident" % [change(delta), (money(data.per_person) if data.get("per_person") != null else "Unavailable")], GREEN if delta >= 0 else RED)
	book.line("Annual domestic output is separate from the treasury. Construction costs are paid once. Benefits enter output on completion.", MUTED, 20)
	for pair in [["Completed projects", data.works_output], ["Laws and economic policy", data.policy_output], ["Enterprise and other changes", data.other_output]]:
		book.line("%s     %s" % [pair[0], change(pair[1])], MUTED, 21)
	book.line("Unemployment %.2f%%    /    Life expectancy %.2f years" % [data.get("unemployment", 28), data.get("life_expectancy", 64)], MUTED, 21)
	book.section("Simulated HDI    %.6f" % data.hdi)
	for pair in [["Health access", data.health], ["Education access", data.education], ["Income proxy", data.income]]:
		var row: HBoxContainer = book.row()
		var label := Label.new()
		label.text = "%s   %.3f" % [pair[0], pair[1]]
		label.custom_minimum_size.x = 320
		label.add_theme_font_size_override("font_size", 21)
		row.add_child(label)
		var bar := ProgressBar.new()
		bar.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		bar.show_percentage = false
		bar.value = pair[1] * 100.0
		row.add_child(bar)
	book.line("Game estimate using the geometric mean of health access, education access and log GDP per resident. The income scale runs from R 100 to R 75,000.", MUTED, 19)
	links(book)
	book.section("Recent decisions    /    newest first")
	if data.history.is_empty(): book.line("Your first funded project or law will appear here.", MUTED)
	for item in data.history:
		book.line(item.title, GOLD, 22)
		book.line("Treasury   %s      •      GDP   %s" % [change(item.cash), change(item.output)], MUTED, 20)

static func infrastructure(book) -> void:
	var data: Dictionary = book.state.national_accounts
	book.button(book.body, "Public works", book.open.bind("Public works"), 20)
	for group in data.get("infrastructure", {}).get("groups", []):
		book.section(group.title)
		for line in group.lines:
			book.line(line, MUTED, 21)
	book.section("Infrastructure decisions")
	book.line("New contracts go to the least-served district. You can change the site once before delivery. Upgrades stay with the original asset.", MUTED, 20)
	for option in data.get("management", []):
		book.button(book.body, option.text, review_management.bind(book, option), 20)

static func works(book) -> void:
	var data: Dictionary = book.state.national_accounts
	book.line("Treasury   %s    •    Full cost paid on authorization" % money(book.state.treasury_balance), GOLD)
	var capital := float(data.get("capital_available", INF))
	if capital < 1.0e15:
		book.line("Remaining capital authority   " + money(capital), GOLD)
		book.button(book.body, "Review national budget", book.open.bind("Budget"), 20)
	book.button(book.body, "Procurement and contracts", book.open.bind("Procurement"), 20)
	book.line("GDP and HDI figures are estimates at completion. Each project has its own construction schedule.", MUTED, 20)
	links(book)
	book.button(book.body, "Infrastructure dashboard", book.open.bind("Infrastructure"), 21)
	book.line("Maintenance is optional. Every 12 active hours, missed service reduces condition and annual output by 10% of capacity. Restoration costs twice the missed fees.", MUTED, 20)
	for line in data.get("assets", []):
		book.line(line, MUTED, 20)
	for option in data.get("management", []):
		if not option.key.begins_with("site/") and not option.key.begins_with("clear/"):
			book.button(book.body, option.text, review_management.bind(book, option), 20)
	for item in data.projects:
		book.section(item.title + "    /    " + money(item.cost))
		book.line(item.effect, MUTED, 21)
		if item.active:
			for site in item.get("parallel", ["In progress"]):
				book.line(site, GREEN, 21)
			if not item.get("repeatable", false):
				continue
		if item.commissioned:
			book.line("Operational", GREEN)
			continue
		book.line("%d hours    •    GDP %s    •    HDI %+.6f" % [int(item.hours), change(item.output), item.hdi - data.hdi], MUTED, 21)
		book.line(outlook(data, item), MUTED, 20)
		if item.get("requires", "") != "":
			book.line("Complete first    /    " + item.requires, GOLD)
			continue
		var eligible: bool = item.minister == ""
		for member in book.state.get("cabinet", []):
			if member.is_appointed and member.portfolio in item.minister.split(" or "): eligible = true
		if not eligible:
			book.button(book.body, "Appoint minister    /    " + item.minister, book.open.bind("Cabinet"), 20)
		elif item.cost > capital:
			book.line("Capital shortfall    " + money(item.cost - capital), RED)
		elif item.cost > book.state.treasury_balance:
			book.line("Funding shortfall    " + money(item.cost - book.state.treasury_balance), RED)
		else:
			book.button(book.body, "Review investment    •    " + money(item.cost), review_project.bind(book, item.key), 21)
			if item.get("repeatable", false) and 2 * item.cost <= minf(capital, book.state.treasury_balance):
				book.button(book.body, "Start two together / " + money(2 * item.cost), review_project.bind(book, item.key, 2), 21)

static func review_management(book, option: Dictionary) -> void:
	if option.cost > book.state.treasury_balance:
		book.notice.text = "Insufficient treasury funds."
		return
	book.confirm_order("Manage public works", option.text, {"action":"start_project", "project_type":"manage/" + option.key, "confirmed":true})

static func outlook(data: Dictionary, item: Dictionary) -> String:
	return "Unemployment %.2f%% to %.2f%%    /    Life expectancy %.2f to %.2f years" % [data.get("unemployment", 28), item.get("unemployment", 28), data.get("life_expectancy", 64), item.get("life_expectancy", 64)]

static func review_project(book, key: String, quantity := 1) -> void:
	var data: Dictionary = book.state.get("national_accounts", {})
	for item in data.get("projects", []):
		if item.key != key: continue
		var cash := float(book.state.treasury_balance)
		if ((item.active or quantity > 1) and not item.get("repeatable", false)) or item.commissioned or item.cost * quantity > minf(cash, float(book.state.national_accounts.get("capital_available", INF))) or item.get("requires", "") != "":
			book.notice.text = "Project unavailable. Check active works and available funds."
			return
		if quantity == 2:
			item = item.duplicate(true)
			item.cost *= 2
			item.output *= 2
			item.upkeep *= 2
			item.hdi = item.pair_hdi
			item.unemployment = item.pair_unemployment
			item.life_expectancy = item.pair_life
		var terms := "Pay %s in full now. No further construction balance.\nTreasury    %s → %s\n\nAfter %d hours of play    •    %s\nEstimated annual GDP    %s → %s\nSimulated HDI    %.6f → %.6f" % [money(item.cost), money(cash), money(cash-item.cost), int(item.hours), item.effect, money(data.gdp), money(data.gdp+item.output), data.hdi, item.hdi]
		terms += "\n" + outlook(data, item)
		terms += "\nOptional maintenance %s every 12 active hours." % money(item.get("upkeep", 0))
		if item.get("delay_hours", 0) > 0:
			terms += "\nContractor delay adds %.2f hours. Replace the contractor after funding to restore the schedule." % item.delay_hours
		var payload := {"action":"start_project", "project_type":key, "confirmed":true}
		if item.get("repeatable", false) and (item.active or quantity > 1):
			payload.project_type = "build/%s/%d/%d" % [key, quantity, item.revision]
			terms = ("Start two projects together.\n" if quantity == 2 else "Start another project alongside existing works.\n") + terms
		if key == "InvestigativeBureau": payload.action = "commission_investigative_bureau"
		else: terms += "\nOpen tender    •    Corruption index −3 points, subject to the zero floor."
		book.confirm_order(item.title, terms, payload)
		return
	book.notice.text = "Refresh the national report before authorizing a project."

static func laws(book) -> void:
	var data: Dictionary = book.state.national_accounts
	var cash := float(book.state.treasury_balance)
	var pending := false
	for item in data.policies:
		if item.status == "Pending": pending = true
	book.line("Treasury    " + money(cash), GOLD)
	book.line("Proposals are free. Parliament votes on one bill at a time. Only an enacted law changes the budget.", MUTED, 21)
	links(book)
	for item in data.policies:
		book.section(item.title + "    /    " + item.status)
		book.line(item.effect, MUTED, 21)
		var terms := "On enactment    •    Treasury %s    •    GDP %s    •    HDI %+.6f" % [change(item.cash), change(item.output), item.hdi-data.hdi]
		var action := "propose_bill"
		var title := "Propose bill"
		if item.status == "Passed":
			action = "veto_bill"
			title = "Review veto"
			terms = "If the veto stands, reverse the law. Treasury %s    •    GDP %s. Parliament may override your veto." % [change(-item.cash), change(-item.output)]
		elif item.status == "Pending":
			action = "vote_bill"
			title = "Call a vote"
		elif item.status != "Draft": continue
		book.line(terms, MUTED, 21)
		if pending and action == "propose_bill": continue
		var balance: float = cash + (-item.cash if action == "veto_bill" else item.cash)
		if balance < 0 and action != "propose_bill":
			book.line("Funding shortfall    " + money(-balance), RED)
			continue
		var summary := terms + "\nProjected balance    " + money(balance)
		if action == "propose_bill": summary = "No charge at proposal.\n" + summary
		book.button(book.body, title, book.confirm_order.bind(item.title, summary, {"action":action,"title":item.title,"confirmed":true}), 21)
