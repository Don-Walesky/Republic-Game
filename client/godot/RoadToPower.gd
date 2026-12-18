extends Node

const CHAPTERS := [
	"1 / 6    Meet your campaign manager", "1 / 6    Your invitation",
	"2 / 6    Found a republic", "2 / 6    Founding day", "2 / 6    Independence Day",
	"3 / 6    Your leadership style", "4 / 6    Your promises",
	"5 / 6    Your platform", "6 / 6    Your campaign team"
]
const QUESTIONS := [
	["The factory gates are closing", "Twelve thousand jobs are at risk. A reporter asks what you would do first.",
		["Protect wages while workers retrain.", "peoples_champion"],
		["Audit the factory before spending public money.", "technocrat"],
		["Bring unions and owners to the same table.", "diplomat"]],
	["One grant, two towns", "Two towns need power. The grant will cover only one new substation.",
		["Build a shared solar network for both towns.", "visionary"],
		["Secure the hospital district first.", "strategist"],
		["Publish the outage data and fund the worst hit.", "technocrat"]],
	["An offer on live radio", "A rival offers to back you if you change your transport plan. The host turns to you.",
		["Invite both teams to negotiate a joint plan.", "diplomat"],
		["Keep the fares I promised commuters.", "peoples_champion"],
		["Offer a new regional rail link instead.", "visionary"],
		["Keep my options open until the next debate.", "strategist"]]
]

var form
var quiz := VBoxContainer.new()
var answers: Array[String] = []
var pace := OptionButton.new()
var skip := Button.new()
var actions_left := 0
var storage := ""

func setup(controller) -> void:
	form = controller
	var scroll = form.leadership_panel.get_node("ScrollLeadership")
	scroll.add_child(quiz)
	quiz.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	quiz.add_theme_constant_override("separation", 12)
	quiz.hide()
	var row := HBoxContainer.new()
	row.alignment = BoxContainer.ALIGNMENT_CENTER
	var random_button: Button = form.btn_random_leadership
	form.leadership_panel.add_child(row)
	form.leadership_panel.move_child(row, random_button.get_index())
	var start := Button.new()
	start.text = "Discover my style  •  3 questions"
	start.pressed.connect(start_quiz)
	row.add_child(start)
	random_button.reparent(row)
	random_button.text = "Surprise me"
	var surprise := Button.new()
	surprise.text = "Suggest a name and flag"
	surprise.pressed.connect(func():
		form.input_country_name.text = "Republic of " + ["Avelora", "Tavira", "Neravia", "Solenne", "Orinda"].pick_random()
		form._on_random_flag_pressed())
	form.btn_random_flag.get_parent().add_child(surprise)
	add_interview(form.lbl_general_guidance, "Ask Marcus how to build a coalition", true)
	add_interview(form.lbl_press_headline, "Ask Elena about your first interview", false)
	pace.add_item("Guided  •  First 3 actions without a countdown")
	pace.add_item("Standard  •  30 minutes")
	pace.add_item("Veteran  •  15 minutes")
	form.btn_confirm_advisers.get_parent().add_sibling(pace)
	form.advisers_panel.move_child(pace, form.btn_confirm_advisers.get_parent().get_index())
	skip.text = "Start clock now"
	skip.pressed.connect(finish_intro)
	form.get_node("PanelContainer/VBox/Header").add_child(skip)
	skip.hide()

func add_interview(anchor: Label, prompt: String, strategy: bool) -> void:
	var ask := Button.new()
	ask.text = prompt
	ask.toggle_mode = true
	ask.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	var reply := Label.new()
	reply.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	reply.add_theme_color_override("font_color", Color("efca82"))
	reply.hide()
	anchor.get_parent().add_child(ask)
	anchor.get_parent().add_child(reply)
	ask.toggled.connect(func(open: bool):
		reply.visible = open
		var promises = form.active_advisers_data.get("selected_development_plan_names", [])
		var focus := str(promises[0]) if promises is Array and not promises.is_empty() else "your first promise"
		if strategy:
			reply.text = "Marcus   “Start with %s. Find a group that shares that goal in Stakeholder Pacts. Read the pledge before you sign. We’ll have to deliver if we win.”" % focus
		else:
			reply.text = "Elena   “When they ask about %s, tell them whose life will change. Check the Press Desk after your first move. I want to see which part made the headline.”" % focus)

func start_quiz() -> void:
	answers.clear()
	form.guide.dismiss()
	form.leadership_panel.get_node("ScrollLeadership/CardsBox").hide()
	form.btn_random_leadership.get_parent().hide()
	form.btn_confirm_leadership.disabled = true
	quiz.show()
	question()

func question() -> void:
	for child in quiz.get_children():
		quiz.remove_child(child)
		child.queue_free()
	var q: Array = QUESTIONS[answers.size()]
	for line in ["ON THE TRAIL    %d / 3     •     %s" % [answers.size()+1, q[0]], q[1]]:
		var label := Label.new()
		label.text = line
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		label.add_theme_font_size_override("font_size", 20)
		if quiz.get_child_count() == 0:
			label.add_theme_color_override("font_color", Color("efca82"))
		quiz.add_child(label)
	for option in q.slice(2):
		var button := Button.new()
		button.text = option[0]
		button.custom_minimum_size.y = 42
		button.pressed.connect(answer.bind(option[1]))
		quiz.add_child(button)
	var cancel := Button.new()
	cancel.text = "Choose traits myself"
	cancel.pressed.connect(close_quiz)
	quiz.add_child(cancel)
	quiz.get_child(2).grab_focus()

func close_quiz() -> void:
	if not quiz.visible:
		return
	quiz.hide()
	form.leadership_panel.get_node("ScrollLeadership/CardsBox").show()
	form.btn_random_leadership.get_parent().show()
	form.btn_confirm_leadership.disabled = form.selected_archetypes.size() != 2

func answer(key: String) -> void:
	answers.append(key)
	if answers.size() < QUESTIONS.size():
		question()
		return
	# Repeated traits win. In a three-way tie, favour the latest answers.
	var ranked: Array[String] = []
	for item in answers:
		ranked.erase(item)
		ranked.push_front(item)
	for trait_key in answers:
		if answers.count(trait_key) > 1:
			ranked.erase(trait_key)
			ranked.push_front(trait_key)
			break
	close_quiz()
	form._apply_leadership(ranked[0], ranked[1])
	form.lbl_leadership_feedback.text = "Your answers suggest a %s. Keep both traits or swap one." % form._compute_doctrine_title(form.selected_archetypes)
	form.btn_confirm_leadership.grab_focus()

func launch() -> void:
	actions_left = 3 if pace.selected == 0 else 0
	if pace.selected == 2:
		form.campaign_time_remaining = minf(900, form.campaign_time_remaining)
	save_clock()

func _exit_tree() -> void:
	if form.current_stage == form.ScreenStage.CAMPAIGN_HQ:
		save_clock()

func save_clock() -> void:
	if storage.is_empty():
		return
	var file := FileAccess.open(storage, FileAccess.WRITE)
	if file:
		file.store_string(JSON.stringify({"actions": actions_left, "remaining": form.campaign_time_remaining, "poll": form.coalitions.until_poll}))

func stage(index: int) -> void:
	close_quiz()
	skip.hide()
	if index != form.ScreenStage.CAMPAIGN_HQ:
		if not form.reviewing:
			form.get_node("PanelContainer/VBox/Header/TitleBox/Subtitle").text = CHAPTERS[index]
		return
	var saved := preload("res://LocalProfiles.gd").read(storage)
	form.coalitions.until_poll = clampf(float(saved.get("poll", 60)), 0, 60)
	actions_left = clampi(int(saved.get("actions", actions_left)), 0, 3)
	form.campaign_time_remaining = minf(form.campaign_time_remaining, float(saved.get("remaining", 1800)))
	if form.active_campaign_data.get("election_resolved", false):
		form.campaign_timer_active = false
		return
	if actions_left > 0:
		coach()
	form._update_campaign_timer_display()

func coach() -> void:
	skip.show()
	form.campaign_timer_active = false
	var name_text := str(form.registered_first_name)
	var advice: Array = [
		["Check the headlines", "Read the Press Desk, then make one more decision or pact. The clock starts after that.", form.btn_tab_opponents],
		["Who will back you?", "A union delegation wants a deal. Open Stakeholder Pacts to sign, counter or walk away. Signing counts as an action.", form.btn_tab_groups],
		["Your first campaign" if name_text.is_empty() else "You're on the ballot, " + name_text, "Try a proposal in Decisions. Watch what happens to support and funds. Your first three actions are untimed.", form.btn_tab_decisions]
	][actions_left - 1]
	form.guide.tip("trail%d" % actions_left, advice[0], advice[1], advice[2], "AMARA  /  CAMPAIGN MANAGER")

func action_taken() -> void:
	if actions_left <= 0:
		return
	actions_left -= 1
	if actions_left == 0:
		finish_intro()
	else:
		save_clock()
		coach()
		form._update_campaign_timer_display()
	form.guide.message.text = form.staff.last_change + " " + form.guide.message.text

func finish_intro() -> void:
	actions_left = 0
	skip.hide()
	save_clock()
	form.campaign_timer_active = not form.active_campaign_data.get("election_resolved", false)
	form._update_campaign_timer_display()
	form.guide.tip("clock", "The campaign clock is running", "Rivals move every minute. Review offers in Stakeholder Pacts and organise endorsed blocs to protect your lead. Aim for 50% of the vote.", form.btn_tab_election, "AMARA  /  CAMPAIGN MANAGER")
