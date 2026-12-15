extends VBoxContainer

const Style := preload("res://DecisionStyle.gd")
const ROLES := ["Campaign Manager", "Political Adviser", "Press Secretary", "Accountant General", "Chief of Staff"]
var form
var rejected := {}
var archive := Button.new()
var elapsed := 0.0
var next_role := 1
var sequence := 0
var last_poll := 0.0
var last_purse := 0.0
var last_change := ""
var storage := ""

func setup(controller) -> void:
	form = controller
	name = "CampaignStaff"
	anchor_left = 1
	anchor_right = 1
	offset_left = -420
	offset_right = -22
	offset_top = 570
	add_theme_constant_override("separation", 10)
	var header := Label.new()
	header.text = "CAMPAIGN TEAM   /   ASK FOR ADVICE"
	header.add_theme_color_override("font_color", Color("f5cd82"))
	header.add_theme_font_size_override("font_size", 17)
	var banner := PanelContainer.new()
	var background := StyleBoxFlat.new()
	background.bg_color = Color("0c2034f8")
	background.set_corner_radius_all(9)
	background.set_content_margin_all(12)
	banner.add_theme_stylebox_override("panel", background)
	banner.add_child(header)
	add_child(banner)
	for i in ROLES.size():
		var button := Button.new()
		button.text = ROLES[i]
		button.custom_minimum_size.y = 50
		button.pressed.connect(brief.bind(i, true))
		Style.apply(button, Style.Action.REVIEW)
		add_child(button)
	archive.pressed.connect(restore)
	archive.tooltip_text = "Bring all rejected proposals back for review without spending funds."
	Style.apply(archive, Style.Action.DEFER)
	add_child(archive)
	archive.hide()
	hide()

func begin() -> void:
	var folder := str(form.active_save_path).get_base_dir()
	storage = folder.path_join("campaign_rejected.json") if folder.begins_with("user://") else ""
	if not storage.is_empty() and FileAccess.file_exists(storage):
		rejected = preload("res://LocalProfiles.gd").read(storage)
	update_archive()
	remember()
	elapsed = 0
	show()

func remember() -> void:
	last_poll = float(form.active_campaign_data.get("campaign_polling", 0))
	last_purse = float(form.active_campaign_data.get("campaign_purse", 0))

func update_archive() -> void:
	archive.visible = not rejected.is_empty()
	archive.text = "Restore rejected proposals (%d)" % rejected.size()

func save_choices() -> void:
	if not storage.is_empty():
		var file := FileAccess.open(storage, FileAccess.WRITE)
		if file:
			file.store_string(JSON.stringify(rejected))
	update_archive()
	form._populate_decisions_list()

func reject(id: String) -> void:
	rejected[id] = true
	save_choices()
	say(0, "Proposal rejected", "No money spent. Use Restore rejected proposals if you want to reconsider.", archive)

func restore() -> void:
	rejected.clear()
	form._select_campaign_tab("decisions")
	form._on_filter_adviser_pressed("all")
	save_choices()
	say(0, "Proposals restored", "All unapproved proposals are available again. Check the cost and risks before deciding.", form.btn_filter_all)

func _process(delta: float) -> void:
	if not visible or not form.campaign_timer_active or form.guide.muted or form.active_campaign_data.get("election_won", false):
		return
	elapsed += delta
	if elapsed >= 35 and not form.guide.card.visible:
		brief(next_role)
		next_role = (next_role + 1) % ROLES.size()

func say(role: int, heading: String, body: String, target: Control, manual := false) -> void:
	elapsed = 0
	sequence += 1
	form.guide.tip("staff-%d" % sequence, heading, body, target, ROLES[role].to_upper())
	if manual and form.guide.muted:
		form.guide.replay()

func result() -> void:
	var poll := float(form.active_campaign_data.get("campaign_polling", 0))
	var purse := float(form.active_campaign_data.get("campaign_purse", 0))
	var shift := poll - last_poll
	last_change = "Support %+.1f points. Funds %sR %s." % [shift, "+" if purse >= last_purse else "−", form._format_number(absf(purse - last_purse))]
	remember()
	if purse < 1000000:
		brief(3)
	elif poll >= 50 and poll - shift < 50:
		say(0, "Majority in the polls", last_change + " Check the election tab. Polls are estimates until the votes are counted.", form.btn_tab_election)
	else:
		say(4, "Support gained" if shift > 0 else ("Support lost" if shift < 0 else "Support unchanged"), last_change + " Review the press response and your rivals’ latest moves before committing more funds.", form.btn_tab_opponents)

func brief(role: int, manual := false) -> void:
	var data: Dictionary = form.active_campaign_data
	var poll := float(data.get("campaign_polling", 0))
	var purse := float(data.get("campaign_purse", 0))
	var won := bool(data.get("election_won", false))
	if won:
		say(4, "Mandate secured", "You won the election. Choose your official title and assume office to begin governing.", form.btn_tab_election, manual)
		return
	match role:
		0:
			var minutes := ceili(form.campaign_time_remaining / 60.0)
			var advice := "You are %.1f points short of 50%%. Compare outreach options." % (50 - poll) if poll < 50 else "You have majority support in the polls. Review election readiness."
			say(role, "%d min remaining" % minutes if minutes > 0 else "Voting is open", advice, form.btn_tab_decisions if poll < 50 else form.btn_tab_election, manual)
		1:
			var group := ""
			for bloc in data.get("campaign_interest_groups", []):
				if bloc.get("endorsement_status", "") != "EndorsingPlayer":
					group = str(bloc.get("name", ""))
					break
			var advice := "Review %s in Stakeholder Pacts. Weigh the demands against the endorsement before pledging R 200,000." % group if group != "" else "Review existing pledges before making another commitment."
			say(role, str(data.get("general_adviser", {}).get("name", "Coalition strategy")), advice, form.btn_tab_groups, manual)
		2:
			var news: Array = data.get("campaign_news", [])
			var body := "Check your rivals’ latest moves before choosing a media event."
			if not news.is_empty():
				body = str(news[0].get("headline", "")).left(110) + " — Review coverage on the Press Desk."
			say(role, str(data.get("press_secretary", {}).get("name", "Press desk")), body, form.btn_tab_opponents, manual)
		3:
			var advice := "Reserve funds for outreach. Compare costs before approving another expense." if purse >= 1000000 else "Funds are low. Look for affordable proposals with a funding benefit."
			var audit := str(data.get("campaign_accountant_general", {}).get("audit_status", "")).get_slice("—", 0)
			say(role, "R %s remaining" % form._format_number(purse), audit + ". " + advice, form.btn_tab_decisions, manual)
		4:
			var advice := "Build a coalition before calling the election." if poll < 50 else "Protect your lead. Review outstanding commitments before voting."
			say(role, "Campaign assessment", (last_change + " " if last_change != "" else "Polling at %.1f%%. " % poll) + advice, form.btn_tab_groups if poll < 50 else form.btn_tab_election, manual)
