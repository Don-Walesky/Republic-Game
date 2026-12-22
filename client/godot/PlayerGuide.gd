extends CanvasLayer

# One adviser per scene. Keep the player's preference across scene changes.
static var muted := false
var tag := Label.new()
var card := PanelContainer.new()
var title := Label.new()
var message := Label.new()
var locate := Button.new()
var target: Control
var motion: Tween
var last_key := ""
var shown := {}
var marker := Panel.new()
var pulse: Tween

func _ready() -> void:
	name = "PlayerGuide"
	layer = 90
	var box := StyleBoxFlat.new()
	box.bg_color = Color("0c2034fa")
	box.set_corner_radius_all(18)
	box.set_content_margin_all(20)
	box.border_color = Color("e9bf75")
	box.border_width_left = 4
	box.shadow_size = 9
	box.shadow_color = Color("00000055")
	card.add_theme_stylebox_override("panel", box)
	add_child(card)
	card.anchor_left = 1
	card.anchor_right = 1
	card.size.x = 490
	card.minimum_size_changed.connect(func(): card.size.y = card.get_combined_minimum_size().y)
	card.position.y = 154
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 10)
	card.add_child(column)
	var header := HBoxContainer.new()
	column.add_child(header)
	tag.text = "CHIEF OF STAFF     /     F1"
	tag.add_theme_color_override("font_color", Color("ebc784"))
	tag.add_theme_font_size_override("font_size", 15)
	tag.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(tag)
	var close := Button.new()
	close.text = "×"
	close.flat = true
	close.add_theme_font_size_override("font_size", 25)
	close.tooltip_text = "Dismiss this tip"
	close.pressed.connect(dismiss)
	header.add_child(close)
	for label in [title, message]:
		column.add_child(label)
		label.custom_minimum_size.x = 444
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		label.add_theme_font_size_override("font_size", 23 if label == title else 18)
		label.add_theme_color_override("font_color", Color.WHITE if label == title else Color("c7d9e7"))
	var actions := HBoxContainer.new()
	column.add_child(actions)
	actions.add_child(locate)
	locate.text = "Show me"
	locate.flat = true
	locate.add_theme_color_override("font_color", Color("ffda92"))
	locate.pressed.connect(point)
	var quiet := Button.new()
	quiet.text = "Mute tips"
	quiet.tooltip_text = "Press F1 to turn tips back on"
	quiet.flat = true
	quiet.pressed.connect(func():
		muted = true
		dismiss())
	actions.add_child(quiet)
	card.hide()
	var ring := StyleBoxFlat.new()
	ring.draw_center = false
	ring.set_border_width_all(4)
	ring.border_color = Color("ffcf70")
	ring.set_corner_radius_all(12)
	marker.add_theme_stylebox_override("panel", ring)
	marker.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(marker)
	marker.hide()

func _unhandled_key_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo and event.keycode == KEY_F1:
		muted = false
		if card.visible:
			dismiss()
		elif last_key != "":
			replay()
		get_viewport().set_input_as_handled()

func tip(key: String, heading: String, body: String, control: Control = null, speaker := "CHIEF OF STAFF") -> void:
	if key == last_key:
		return
	last_key = key
	tag.text = speaker + "     /     F1"
	target = control
	title.text = heading
	message.text = body
	marker.hide()
	if not muted:
		replay()

func replay() -> void:
	if motion:
		motion.kill()
	locate.visible = is_instance_valid(target)
	card.show()
	card.size.y = 0
	card.modulate.a = 0
	card.offset_left = -498
	card.offset_right = -8
	motion = create_tween()
	if preload("res://InterfacePreferences.gd").reduced:
		card.modulate.a = 1
		motion.tween_interval(11)
		motion.tween_callback(card.hide)
		return
	motion.tween_property(card, "position:x", card.position.x - 14, 0.38).set_trans(Tween.TRANS_QUART).set_ease(Tween.EASE_OUT)
	motion.parallel().tween_property(card, "modulate:a", 1.0, 0.26)
	motion.tween_interval(11)
	motion.tween_property(card, "modulate:a", 0.0, 0.35)
	motion.tween_callback(card.hide)

func dismiss() -> void:
	if motion:
		motion.kill()
	card.hide()

func point() -> void:
	dismiss()
	if is_instance_valid(target) and last_key == "won" and not target.is_visible_in_tree():
		get_parent()._select_campaign_tab("election")
	if not is_instance_valid(target) or not target.is_visible_in_tree():
		return
	var parent := target.get_parent()
	while parent:
		if parent is ScrollContainer:
			parent.ensure_control_visible(target)
		parent = parent.get_parent()
	if pulse:
		pulse.kill()
	marker.position = target.get_global_transform_with_canvas().origin - Vector2(5, 5)
	marker.size = target.size + Vector2(10, 10)
	marker.show()
	pulse = create_tween()
	if preload("res://InterfacePreferences.gd").reduced:
		marker.modulate.a = 1
		pulse.tween_interval(2)
		pulse.tween_callback(marker.hide)
		return
	for i in 3:
		pulse.tween_property(marker, "modulate:a", 1.0, 0.16).from(0.2)
		pulse.tween_property(marker, "modulate:a", 0.2, 0.55)
	pulse.tween_callback(marker.hide)

const STEPS := {
	"Register": ["Welcome to the race", "I’m Amara, your campaign manager. What should I call you? Your email helps you return to this republic on this device.", "input_first_name"],
	"VerifyEmail": ["Verify your email", "Open the verification message shown here and select Verify Email to continue.", "btn_verify_email_action"],
	"CountryName": ["Found your republic", "Name your country, choose your flag colours and emblem, then review the design before confirming.", "input_country_name"],
	"Confirmed": ["Your republic is ready", "Review your country's starting conditions, then choose how you want to lead.", "btn_proceed_leadership"],
	"Leadership": ["Find your style", "Try three questions from the campaign trail or pick two traits yourself. You get the final say.", "btn_arch_technocrat"],
	"DevelopmentPlans": ["What will you promise?", "Listen to the people behind these issues. Choose four priorities. Select one again to replace it.", "btn_plan_1"],
	"Phase3Summary": ["Review your platform", "Check your objectives and opportunities. Edit your choices or continue to your advisory council.", "btn_proceed_phase4"],
	"Advisers": ["Form your council", "Your starting team is ready. Choose a pace below. Guided gives you three untimed actions before the 30-minute race.", "btn_confirm_advisers"],
	"CampaignHeadquarters": ["Build voter support", "Compare campaign decisions against your budget. Watch the polls and aim for at least 50% of the vote.", "btn_tab_decisions"]
}

func stage(step: String) -> void:
	if step == "Generating":
		dismiss()
		return
	var info: Array = STEPS[step]
	var first := str(get_parent().registered_first_name)
	var heading := str(info[0])
	if step == "CountryName" and not first.is_empty():
		heading = "Let’s build a nation, " + first
	tip(step, heading, info[1], get_parent().get(info[2]), "AMARA  /  CAMPAIGN MANAGER")
	if step == "CampaignHeadquarters":
		campaign(get_parent().active_campaign_data)

func campaign(data: Dictionary) -> void:
	if data.get("election_resolved", false):
		var tally := float(data.get("election_tally", 0))
		var poll := float(data.get("campaign_polling", 0))
		var detail := "Polling stood at %.1f%%. Reserves and endorsements added %.1f points. " % [poll, maxf(0, tally - poll)]
		if data.get("election_won", false):
			tip("won", "Victory • %.1f%%" % tally, detail + "Choose your official title and select Take office.", get_parent().btn_assume_office)
		else:
			tip("lost", "Short by %.1f points" % maxf(0, 50 - tally), detail + "Select Lead the opposition to organize for the next election.", get_parent().btn_assume_office)
	elif data.get("campaign_polling", 0) >= 50:
		tip("poll", "You have majority support", "Polling is an estimate. Check the campaign clock and your remaining funds before starting the election.", get_parent().btn_tab_election, "CAMPAIGN MANAGER")

func office(state: Dictionary, previous: Dictionary) -> void:
	var room := get_parent()
	var crisis := str(state.get("active_crisis", "None"))
	var decision := str(state.get("pending_decision", ""))
	if decision.is_empty() and "Pending" in str(state.get("latest_decision_result", "")):
		decision = str(state.latest_decision_result)
	var project := str(state.get("active_project", "None"))
	var cycle := preload("res://PlayingTime.gd").report(state)
	var remaining := int(cycle.get("seconds_remaining",-1))
	var resolved := (last_key.begins_with("crisis") and crisis in ["", "None"]) \
		or (last_key.begins_with("decision") and decision in ["", "None"]) \
		or (last_key == "approval" and float(state.get("approval_rating", 60)) >= 40) \
		or (last_key.begins_with("project") and project in ["", "None"])
	if resolved:
		dismiss()
		marker.hide()
		last_key = "office"
		title.text = "Review your briefings"
		message.text = "Check Presidential Briefings for updates and decisions."
		target = room.nav_briefings_button
	if crisis not in ["", "None"] and crisis != previous.get("active_crisis"):
		tip("crisis" + crisis, "Crisis briefing", "%s is active. Open Presidential Briefings to review your options and their consequences." % crisis, room.nav_briefings_button)
	elif decision not in ["", "None"] and (resolved or decision != str(previous.get("pending_decision", previous.get("latest_decision_result", "")))):
		tip("decision" + decision, "A decision is waiting", "Open Presidential Briefings and compare the available responses before issuing a directive.", room.nav_briefings_button)
	elif remaining >= 0 and remaining <= 10800 and not shown.has(cycle.cycle):
		shown[cycle.cycle] = true
		tip("election" + str(cycle.cycle), "Election approaching", "Voting begins automatically within three hours of play. Review your support in Election.", room.nav_campaign_button)
	elif float(state.get("approval_rating", 60)) < 40 and float(previous.get("approval_rating", 60)) >= 40:
		tip("approval", "Approval below 40%", "Read the national headlines and check the impact of your tax policy before changing rates.", room.nav_economy_button)
	elif project not in ["", "None"] and project != previous.get("active_project"):
		tip("project" + project, "Work is underway", "Track %s in Development. Check the treasury before committing to another project." % project, room.btn_nav_development)
	elif last_key == "":
		if cycle.get("opposition", false):
			tip("opposition", "Your voters still need you", "Open Election to review support and prepare for the next contest.", room.nav_campaign_button)
		elif cycle.get("cycle", 1) == 1 and int(cycle.get("played_seconds", 0)) < 300:
			var address := str(state.get("player_title", "President"))
			tip("office", "Welcome, " + address, "Your first morning begins with Cabinet. Meet the team responsible for delivering your promises.", room.nav_cabinet_button)
			room.nav_cabinet_button.pressed.connect(first_budget.bind(room, state), CONNECT_ONE_SHOT)
		else:
			tip("office", "Welcome back", "Review Cabinet appointments and open Briefings for decisions that need your attention.", room.nav_cabinet_button)

func first_budget(room, state: Dictionary) -> void:
	if last_key != "office": return
	tip("first_budget", "What can we afford?", "Open Economy to check how much is in the treasury before you commit to a project.", room.nav_economy_button)
	room.nav_economy_button.pressed.connect(first_promise.bind(room, state), CONNECT_ONE_SHOT)

func first_promise(room, state: Dictionary) -> void:
	if last_key != "first_budget": return
	var plans = state.get("selected_development_plan_names", [])
	var promise := "your campaign platform"
	if plans is Array and not plans.is_empty():
		promise = str(plans[0])
	tip("first_promise", "From promise to project", "Voters remember %s. Open Development and look for a project you can fund." % promise, room.btn_nav_development)
