extends SceneTree

var failed := false

func check(value: String, expected: String) -> void:
	if not value.contains(expected):
		push_error("Expected %s in %s" % [expected, value])
		failed = true

func _init() -> void:
	_run.call_deferred()

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if args.is_empty():
		push_error("Supply the REPUBLIC_REPORT_FIXTURE JSON path after --")
		quit(1)
		return
	var state: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(args[0]))
	var office = load("res://ExecutiveOffice.tscn").instantiate()
	root.add_child(office)
	office._init_controls()
	office._update_modern_office_visuals(state)
	check(office.operating_biz_container.get_child(0).text, "Operating |")
	check(office.tax_label.text, "R11M")
	check(office.yield_label.text, state.gdp_formatted)
	check(office.inflation_rate_label.text, "4.7%")
	check(office.budget_revenue_label.text, "R170M")
	check(office.stock_sectors_container.get_child(0).text, "1275.5")
	check(office.stock_sectors_container.get_child(0).text, "-2.3")
	check(office.stock_drivers_label.text, "Import costs")
	var cards := ""
	for label in office.revenue_activities_container.find_children("*", "Label", true, false):
		cards += label.text
	for item in ["35.0M", "120.0M", "E-Invoicing"]:
		check(cards, item)
	office._update_economy_central_bank_modal({})
	check(office.budget_revenue_label.text, "[Unavailable]")
	check(office.budget_defense_label.text, "[Unavailable]")
	check(str(office.revenue_activities_container.get_child_count()), "0")
	print("Country reporting ", "FAILED" if failed else "PASSED")
	quit(1 if failed else 0)
