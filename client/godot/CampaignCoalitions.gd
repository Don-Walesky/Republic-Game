extends RefCounted

const Style := preload("res://DecisionStyle.gd")
const Profiles := preload("res://LocalProfiles.gd")
const INTERVAL := 60.0
var until_poll := INTERVAL
var pending := false
var form

func setup(controller) -> void:
	form = controller

func closed() -> bool:
	return form.campaign_time_remaining <= 0 or form.active_campaign_data.get("election_resolved", false)

func populate(groups: Array) -> void:
	var offers := 0
	var endorsements := 0
	var turnout := 0.0
	var organised := false
	var names := {}
	for group in groups:
		names[group.id] = group.name
		if group.get("organised", false): organised = true
		if group.get("rounds_left", 0) > 0: offers += 1
		if group.get("endorsement_status") == "EndorsingPlayer":
			endorsements += 1
			turnout += float(group.get("turnout_bonus", 0)) * 0.5
	var badge := "1 offer" if offers == 1 else "%d offers" % offers
	form.btn_tab_groups.text = "Stakeholder Pacts  •  " + badge if offers and not closed() else "Stakeholder Pacts"
	form.btn_tab_groups.tooltip_text = "%d endorsements   •   +%.2f election points" % [endorsements, turnout]
	var summary := Label.new()
	summary.text = "COALITION    %d endorsements    /    +%.2f election points    •    Earn support at 65 trust. Lose it below 35." % [endorsements, turnout]
	summary.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	summary.modulate = Color("edc780")
	form.groups_box.add_child(summary)
	for group in groups:
		form._create_interest_group_card(group, names, organised)

func option(row: Container, caption: String, action: int, callback: Callable, cost := 0) -> void:
	var button := Button.new()
	button.text = caption
	button.disabled = closed() or float(form.active_campaign_data.get("campaign_purse", 0)) < cost
	button.pressed.connect(callback)
	Style.apply(button, action)
	row.add_child(button)

func terms(box: VBoxContainer, group: Dictionary, names: Dictionary, organised: bool) -> void:
	var id := str(group.id)
	var offer := str(group.get("offer", ""))
	var signed := str(group.get("agreement", ""))
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.modulate = Color("b9d6ef")
	box.add_child(label)
	if closed():
		label.text = "SIGNED    " + signed if not signed.is_empty() else "Negotiations closed"
		return
	var row := HFlowContainer.new()
	box.add_child(row)
	if not signed.is_empty():
		label.text = "SIGNED    " + signed
	elif group.get("rounds_left", 0) > 0:
		var pilot := offer in ["Compromise", "Hard bargain"]
		var cost := 250000
		var heading := "INCOMING PARTNERSHIP" if offer == "Invitation" else "PROPOSED TERMS"
		if pilot:
			cost = 100000 if offer == "Compromise" else 350000
			heading = "COUNTEROFFER    /    Pilot programme"
		var impact := "+1 poll point. Other blocs keep their trust." if pilot else "+3 poll points. −20 trust with " + str(names.get(group.get("conflict"), "a competing bloc")) + "."
		label.text = "%s    •    %d polls left\n%s. We’ll endorse you. %s" % [heading, int(group.rounds_left), group.get("terms", ""), impact]
		option(row, "Sign  •  R " + form._format_number(cost), Style.Action.APPROVE, negotiate.bind(id, "sign"), cost)
		if not pilot:
			option(row, "Counter with a pilot", Style.Action.REVIEW, negotiate.bind(id, "counter"))
		option(row, "Walk away  •  −5 trust", Style.Action.REJECT, negotiate.bind(id, "decline"))
	elif offer == "Declined":
		label.text = "Talks paused until the next poll."
	else:
		label.text = "Ask for their endorsement in exchange for a policy commitment."
		option(row, "Open negotiations", Style.Action.REVIEW, negotiate.bind(id, "open"))
	if not group.get("outreach_used", false) and signed.is_empty():
		option(row, "Outreach  •  +18 trust  •  R 200,000", Style.Action.APPROVE, form._on_court_group_pressed.bind(id, group.name), 200000)
	if id == "ig_unions" and not group.get("roads_pledged", false):
		option(row, "Pledge rural roads in 3 days  •  R 200,000", Style.Action.DEFER, form._on_court_group_pressed.bind(id, group.name, true), 200000)
	if group.get("endorsement_status") == "EndorsingPlayer" and not organised:
		option(row, "Canvass  •  protect next poll  •  R 75,000", Style.Action.REVIEW, negotiate.bind(id, "organise"), 75000)

func negotiate(id: String, move: String) -> void:
	if form.is_processing or closed(): return
	form.is_processing = true
	var data: Dictionary = form._submit_request_and_wait({"action":"campaign_move", "move":move, "group_id":id, "request_id":"talks_" + str(Time.get_ticks_usec())})
	form.is_processing = false
	if data.get("success", false):
		form._populate_campaign_hq_view(data)
		if move in ["sign", "organise"]:
			form.staff.result()
			form.road.action_taken()
	feedback(data)

func feedback(data: Dictionary) -> void:
	form.lbl_campaign_feedback.text = str(data.get("message", "Poll unavailable. Check the simulation and try again."))
	form.lbl_campaign_feedback.modulate = Color("c7e4ff") if data.get("success", false) else Color("ff9988")

# A poll uses the same authoritative save as player moves. Hold the request
# lock while the CLI runs, leaving the main thread free to render and scroll.
func advance(delta: float) -> void:
	if pending or form.is_processing or closed() or not form.campaign_timer_active: return
	until_poll -= delta
	if until_poll > 0: return
	var request_id := "poll_" + str(Time.get_ticks_usec())
	var request := FileAccess.open(form.active_request_path, FileAccess.WRITE)
	if not request:
		until_poll = 10
		feedback({})
		return
	request.store_string(JSON.stringify({"action":"campaign_move", "move":"advance", "request_id":request_id}))
	request.close()
	pending = true
	form.is_processing = true
	form.lbl_campaign_feedback.text = "Election desk    •    Updating the poll. Campaign actions will resume shortly."
	var pid := OS.create_process("dotnet", [Profiles.cli(), "--process-request",
		"--state-file=" + ProjectSettings.globalize_path(form.active_state_path),
		"--save-file=" + ProjectSettings.globalize_path(form.active_save_path),
		"--request-file=" + ProjectSettings.globalize_path(form.active_request_path)])
	while pid > 0 and OS.is_process_running(pid):
		await form.get_tree().create_timer(0.15).timeout
		if not is_instance_valid(form) or not form.is_inside_tree(): return
	var data := Profiles.read(form.active_result_path)
	if data.get("request_id") != request_id: data = {}
	pending = false
	form.is_processing = false
	until_poll = INTERVAL if data.get("success", false) else 10.0
	if data.get("success", false):
		form._populate_campaign_hq_view(data)
		form.staff.remember()
	form.road.save_clock()
	feedback(data)
