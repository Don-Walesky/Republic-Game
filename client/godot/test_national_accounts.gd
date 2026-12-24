extends SceneTree

const Profiles := preload("res://LocalProfiles.gd")
var failures := 0
var book
var visits := 0

func check(ok: bool, title: String) -> void:
	if not ok: failures += 1
	print("PASS " if ok else "FAIL ", title)

func _init() -> void:
	Profiles.profile_root = "user://tests/" + Crypto.new().generate_random_bytes(12).hex_encode()
	run.call_deferred()

func inspect(page: String) -> void:
	for frame in 3: await process_frame
	visits += 1
	var small := 0
	var outside := 0
	for node in current_scene.find_children("*", "Control", true, false):
		if not node.is_visible_in_tree() or not (node is Label or node is Button): continue
		if node.get_theme_font_size("font_size") < 16: small += 1
		var parent = node.get_parent()
		while parent and not parent is ScrollContainer: parent = parent.get_parent()
		if parent or node.text.is_empty(): continue
		var rect = node.get_global_rect()
		if rect.end.y > 1082 or rect.end.x > 1922 or rect.position.x < -2 or rect.position.y < -2:
			outside += 1
			if outside <= 3: print("OFFSCREEN ",page," ",node.name," ",rect)
	if small or outside: check(false, page + " readability")
	print("VIEW ", page," tiny ",small," outside ",outside)

func click(prefix: String) -> bool:
	for item in book.body.find_children("*", "Button", true, false):
		if item.text.trim_prefix("✓  ").begins_with(prefix) and not item.disabled:
			item.pressed.emit()
			return true
	check(false, "Missing " + prefix + " in " + book.page)
	return false

func settle() -> void:
	var until := Time.get_ticks_msec() + 45000
	while (not current_scene.office_directive_id.is_empty() or (current_scene.last_cli_pid > 0 and OS.is_process_running(current_scene.last_cli_pid))) and Time.get_ticks_msec() < until:
		await create_timer(0.15).timeout
	print("Receipt ", book.notice.text)

func play_until(office, target: int) -> void:
	var until := Time.get_ticks_msec() + 45000
	while office.playing.saved < target and Time.get_ticks_msec() < until:
		office.playing.advance(maxf(1, target - office.playing.elapsed))
		await settle()
		await create_timer(0.25).timeout
	check(office.playing.saved >= target, "Playtime saved at %d" % target)

func run() -> void:
	for scene in ["Auth", "Onboarding", "PresidentialDesk", "Auth"]:
		change_scene_to_file("res://" + scene + ".tscn")
		await scene_changed
		await inspect(scene)
		if scene == "Onboarding":
			for stage in range(1,10):
				current_scene._show_stage(stage)
				await inspect("Founding " + str(stage))
		if scene == "PresidentialDesk":
			for section in 6:
				current_scene.switch_to_section(section)
				await inspect("Desk " + str(section))
	var error := await Profiles.launch_test(1, self)
	if not error.is_empty():
		check(false, error)
		quit(1)
		return
	await scene_changed
	var office = current_scene
	book = office.journal
	await settle()
	await inspect("Office")
	for title in ["Today", "Cabinet", "Nation", "Press", "Election", "Legacy", "Departments", "Agenda", "Assembly", "Enterprise", "Offers", "Negotiations", "Foreign ventures", "Security briefing", "Diplomatic hall", "Regions", "National accounts", "Fiscal notes", "Public works", "Infrastructure", "Revenue", "Business", "Labour", "Commodities", "Debt", "Exchange", "Banking", "Housing", "Healthcare", "Education", "Safety", "Transport", "Grid", "Agriculture", "Environment"]:
		book.open(title)
		await inspect(title)
	book.close()
	for modal in ["briefing","media_desk","hotline","dossier","customisation","command_centre","development","policy","economy","security","messages","buffs"]:
		office.close_all_modals()
		book.close()
		office.call("open_" + modal + "_modal")
		await inspect(modal)
	office.close_all_modals()
	book.close()
	await settle()
	book.open("Public works")
	var initial: Dictionary = book.state.duplicate(true)
	check(initial.national_accounts.projects.size() == 44, "44 quoted works")
	office._initiate_project("Roads")
	await inspect("Authorization")
	check(book.page == "Review decision" and "500,000" in book.body.get_child(2).text, "Road price before authorization")
	click("Return to")
	check(book.state.treasury_balance == initial.treasury_balance, "No spend on return")
	office._initiate_project("Roads")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == initial.treasury_balance - 500000, "Full road cost charged once")
	check(book.state.national_accounts.gdp == initial.national_accounts.gdp, "Construction spending distinct from GDP")
	book.open("Public works")
	click("Infrastructure dashboard")
	check(book.page == "Infrastructure", "Infrastructure navigation")
	click("Move National Road Program")
	click("Authorize")
	await settle()
	book.open("Infrastructure")
	check(book.state.national_accounts.infrastructure.groups.any(func(group): return group.title == "District investment" and group.lines[1].contains("1 building")), "Road reassigned to Lake Ward")
	book.open("Fiscal notes")
	click("Propose bill")
	click("Authorize")
	await settle()
	click("Call a vote")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == initial.treasury_balance - 850000, "Enactment costs R 350,000")
	check(book.state.national_accounts.hdi > initial.national_accounts.hdi, "HDI responds to law")
	book.open("Public works")
	var prior: Dictionary = book.state.national_accounts.duplicate(true)
	office._initiate_project("RoadRepair")
	check("Unemployment" in book.body.get_child(2).text and "Life expectancy" in book.body.get_child(2).text, "Repair impact preview")
	click("Authorize")
	await settle()
	await play_until(office, 7201)
	book.open("National accounts")
	var after: Dictionary = book.state.national_accounts
	check(after.works_output == prior.works_output + 1500, "Repair delivers after two hours")
	check(after.unemployment < prior.unemployment and after.life_expectancy > prior.life_expectancy, "Repair outcomes persisted")
	book.open("Public works")
	click("Maintain Local road repairs")
	click("Authorize")
	await settle()
	book.open("Public works")
	check(book.state.national_accounts.assets.any(func(line): return "Maintenance on" in line), "Recurring maintenance enabled")
	await play_until(office, 21600)
	book.open("Labour")
	await inspect("Collective bargaining")
	check(not book.state.national_accounts.economy.labour.alert.is_empty(), "Union submits a wage demand")
	click("Negotiate a settlement")
	click("Authorize")
	await settle()
	book.open("Labour")
	check(book.state.national_accounts.economy.labour.alert.is_empty(), "Wage compromise prevents strike")
	click("Fund 15% food subsidy")
	click("Authorize")
	await settle()
	book.open("Labour")
	check(book.state.national_accounts.economy.labour.options.any(func(o): return o.key == "labour/food/off"), "Food subsidy active")
	await play_until(office, 43200)
	await play_until(office, 86400)
	book.open("Public works")
	check(book.state.national_accounts.works_output == 91500, "Service protects repair output")
	check(book.state.national_accounts.works_output >= 90000 and not book.state.national_accounts.projects[0].active, "Road delivers after 24 hours")
	for operation in ["rate_hike", "rate_cut", "regime_managed", "regime_pegged", "regime_floating", "rebalance_budget"]:
		office.call("_on_" + operation + "_pressed")
		await inspect(operation)
		check(book.page == "Review decision", operation + " requires authorization")
		click("Return to")
	book.open("National accounts")
	click("Revenue and monetary policy")
	check(book.page == "Revenue" and book.state.national_accounts.economy.closedHour == 24, "24 operating statements")
	click("Hold MPR")
	click("Authorize")
	await settle()
	book.open("Revenue")
	check(not book.state.national_accounts.economy.options.any(func(o): return o.key.begins_with("economy/mpr/")), "Rate meeting closes after vote")
	click("Business and tax administration")
	check(book.page == "Business", "Business register opens")
	click("Appoint Amina Bello")
	click("Authorize")
	await settle()
	book.open("Business")
	check(book.state.national_accounts.economy.market.groups[0].lines[0].contains("Amina"), "Commissioner appointed")
	book.open("Public works")
	var before_pair: float = book.state.treasury_balance
	click("Start two together")
	click("Authorize")
	await settle()
	book.open("Public works")
	check(book.state.treasury_balance == before_pair - 1000000, "Two road contracts paid in full")
	check(book.state.national_accounts.projects[0].parallel.size() == 2, "Both sites under construction")
	office._initiate_project("Roads")
	click("Authorize")
	await settle()
	check(book.state.national_accounts.projects[0].parallel.size() == 3, "Another road can start before delivery")
	book.open("Revenue")
	click("Commodities and production")
	check(book.page == "Commodities" and book.state.national_accounts.economy.commodities.cycle == 4, "Four production cycles")
	var before_import: float = book.state.treasury_balance
	click("Import 25 Grain")
	click("Authorize")
	await settle()
	book.open("Commodities")
	check(book.state.treasury_balance < before_import, "Commodity purchase settled")
	check(not book.state.national_accounts.economy.commodities.options.any(func(o): return "/buy/Grain/" in o.key or "/sell/Grain/" in o.key), "Grain order closed for cycle")
	click("Reserve 25 Grain")
	click("Authorize")
	var pending: String = office.office_directive_id
	office._on_media_auto_publish_timeout()
	check(not pending.is_empty() and pending == office.office_directive_id and not office.execute_media_response("busy_test", "ignore").success, "Media waits for grain reservation")
	await settle()
	book.open("Commodities")
	check(book.state.national_accounts.economy.commodities.options.any(func(o): return "/release/Grain/" in o.key), "Strategic grain available")
	book.open("Revenue")
	click("Debt and sovereign credit")
	var cash: float = book.state.treasury_balance
	click("Issue government bonds")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == cash + 50000000, "Bond proceeds settled once")
	book.open("Business")
	click("Invite Verdant Mills")
	click("Authorize")
	await settle()
	book.open("Business")
	check(book.state.national_accounts.economy.market.options.any(func(o): return "/promote/Verdant Mills/" in o.key), "Factory invitation accepted")
	book.open("Revenue")
	click("Stock exchange and sovereign fund")
	var initial_cash: float = book.state.treasury_balance
	click("Establish sovereign wealth fund")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == initial_cash - 5000000, "Fund capital transferred")
	book.open("Exchange")
	click("Buy ONET")
	click("Authorize")
	await settle()
	check(book.state.national_accounts.economy.exchange.options.any(func(o): return "/sell/home-ONET/" in o.key), "Domestic equity held")
	book.open("Revenue")
	click("Banking and financial stability")
	click("Insure deposits")
	click("Authorize")
	await settle()
	book.open("Banking")
	check(book.state.national_accounts.economy.banking.options.any(func(o): return o.text.begins_with("End deposit insurance")), "Deposit insurance enabled")
	book.open("Revenue")
	click("Housing and real estate")
	var before_land: float = book.state.treasury_balance
	click("Service land for 1,000 homes")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == before_land - 250000, "Mixed land serviced once")
	book.open("Housing")
	click("Set annual property tax to 0.50%")
	click("Authorize")
	await settle()
	check(book.state.national_accounts.economy.next.PropertyTax > 0, "Property tax included in hourly forecast")
	book.open("Revenue")
	click("Healthcare and public health")
	var before_care: float = book.state.treasury_balance
	click("Fund public health insurance")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == before_care, "Insurance starts at next settlement")
	book.open("Healthcare")
	check(book.state.national_accounts.economy.healthcare.options.any(func(o): return o.text.begins_with("Stop public health insurance")), "Public health insurance active")
	click("Buy 24 hours of medicine")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance < before_care, "Medicine purchase charged")
	book.open("Revenue")
	click("Education and research")
	var before_education: float = book.state.treasury_balance
	click("Fund student scholarships")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == before_education, "Scholarships billed hourly")
	book.open("Education")
	check(book.state.national_accounts.economy.education.options.any(func(o): return o.text.begins_with("Stop student scholarships")), "Scholarships authorized")
	book.open("Revenue")
	click("Public safety and justice")
	var before_police: float = book.state.treasury_balance
	click("Recruit 500 officers")
	click("Authorize")
	await settle()
	check(book.state.treasury_balance == before_police - 1000000, "Academy fee charged once")
	book.open("Safety")
	check(not book.state.national_accounts.economy.safety.options.any(func(o): return o.key.ends_with("/academy")), "Recruitment in progress")
	click("Build public safety facilities")
	check(book.page == "Public works", "Justice construction navigation")
	book.open("Revenue")
	click("Transport, logistics and tourism")
	click("Start bus service")
	click("Authorize")
	await settle()
	book.open("Transport")
	check(book.state.national_accounts.economy.transport.options.any(func(o): return o.text.begins_with("Stop bus")), "Bus contract active")
	click("Build transport and tourism facilities")
	check(book.page == "Public works", "Transport construction navigation")
	book.open("Revenue")
	click("Electricity and national grid")
	click("Subsidize electricity")
	click("Authorize")
	await settle()
	book.open("Grid")
	check(book.state.national_accounts.economy.grid.options.any(func(o): return o.text.begins_with("End electricity")), "Grid subsidy active")
	click("Build power stations")
	check(book.page == "Public works", "Grid construction navigation")
	book.open("Revenue")
	click("Agriculture and food security")
	click("Supply seedlings")
	click("Authorize")
	await settle()
	book.open("Agriculture")
	check(book.state.national_accounts.economy.farm.options.any(func(o): return o.text.begins_with("Stop seedling")), "Farm inputs active")
	click("Food reserves and trade")
	check(book.page == "Commodities", "Food reserves navigation")
	book.open("Agriculture")
	click("Build rural facilities")
	check(book.page == "Public works", "Agriculture construction navigation")
	book.open("Revenue")
	click("Environment and disasters")
	click("Fund waste collection")
	click("Authorize")
	await settle()
	book.open("Environment")
	check(book.state.national_accounts.economy.eco.options.any(func(o): return o.text.begins_with("Stop waste")), "Waste collection active")
	click("Build environmental facilities")
	check(book.page == "Public works", "Environment construction navigation")
	print("VISITS ", visits, " FAILURES ", failures)
	quit(failures)
