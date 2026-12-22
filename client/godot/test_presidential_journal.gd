extends SceneTree

func _initialize() -> void:
	run.call_deferred()

func run() -> void:
	var scene = load("res://ExecutiveOffice.tscn").instantiate()
	scene.cli_processor_override = "none"
	root.add_child(scene)
	scene.playing.enabled = false
	await process_frame
	await process_frame
	var clock = preload("res://PlayingTime.gd").new()
	var checkpoints := []
	clock.send = func(value):
		checkpoints.append(value)
		return true
	clock.elapsed = 17999998.0
	clock.saved = 17999998
	clock.advance(1.0)
	clock.advance(1.0)
	clock.advance(1.0)
	if checkpoints != [18000000]:
		quit(1)
		return
	clock.free()
	var journal = scene.journal
	journal.set_layout(true)
	journal.motion = false
	journal.sound = false
	scene.poll_timer.stop()
	for frame in 5:
		await process_frame
	await capture("Office")
	var report = JSON.parse_string(FileAccess.get_file_as_string("res://presidential_desk_state.json"))
	report.meetings_today = []
	report.audit_due_day = report.simulation_day
	report.active_crisis = "Civil Unrest Alert"
	report.active_crisis_details = "Public demonstrations have spread to the capital."
	report.national_history = [{"Headline":"Public hearing","Summary":"Citizen groups presented their concerns about rising costs.","Approval":65,"Treasury":100}]
	var regions := []
	for district in ["North Ridge","Lake Ward","East Fields","Old Capital","Mill District","South Harbour"]:
		regions.append({"id":regions.size(),"name":district,"trust":50,"development":0,"decision":"","ending":"","report":"","citizen":"Ada, a teacher","request":"My pupils cross the river in a canoe. When it rains, I teach half a class.","project":"Build a footbridge","alternative":"Move lessons to the riverbank"})
	report.presidential_life = {"regions":regions,"mandate":true, "result":{"winner":"River Party","runner":"Mountain Party","support":56.0,"runner_support":44.0,"day":30,"incoming":"Nia","outgoing":"Ada"},"ministers":[{"id":report.cabinet[0].minister_id,"disposition":"Reformer","priority":"Expects open hearings and publication of the audit.","ambition":70,"memories":["Day 1 · backed the public hearing"]}]}
	report.presidential_life.career = {"opposition":false,"cycle":1,"player_party":"River Party","player_name":"Ada","player_support":45.0,"opponent_support":55.0,"played_seconds":0,"seconds_remaining":18000000,"outreach_wait":0,"last_action":"","last_result":""}
	report.enterprise = {"independence":"2026-12-15","receipt":"15 Dec 2026 · Independence Day gift · R 10,000 and 2 gems. Overseas tax received R 1,200.","reinvested":0,"available":1200,"output":14000,"ventures":[{"name":"Vanguard Heavy Industries & Steel","market":"Republic of Valerius","profit":6000,"tax":0.2,"paid":1200}],"firms":[{"name":"Meridian Technologies & Logistics","sector":"Technology","id":"meridian","capital":350000}],"offers":[{"id":"union","sponsor":"National Workers’ Union","aim":"Higher wages and bargaining rights","terms":"Fund safety inspections and paid training. Factories lose shifts during training.","approval":3,"stability":2,"cost":55000,"influence":-2,"output":-2500,"inbound":true,"decision":""}]}
	journal.selected_firm = "meridian"
	journal.sync(report)
	for title in ["Legacy","Cabinet"]:
		journal.visit_room(title)
		if not journal.room_view.visible or journal.page != title:
			quit(1)
			return
	for title in journal.PAGES + ["Agenda","Regions","Assembly","Diplomatic hall","Offers","Negotiations","Enterprise","Foreign ventures"]:
		journal.open(title)
		await process_frame
		await process_frame
		await capture(title)
		if title in journal.ROOMS:
			var art = journal.body.get_child(0)
			art.get_child(0).pressed.emit()
			await process_frame
			if not journal.room_view.visible:
				quit(1)
				return
			await capture(title + "-room")
			journal.room_view.hide()
		print(title, " ", journal.paper.size, " ", journal.body.size)
		if journal.body.get_child_count() == 0 or not root.get_visible_rect().encloses(journal.paper.get_global_rect()) or journal.body.size.x > journal.scroll.size.x + 1:
			quit(1)
			return
	journal.open("Regions")
	journal.body.get_child(0).selected.emit(2)
	if journal.selected_region != 2:
		quit(1)
		return
	journal.motion = true
	journal.open("Election")
	await process_frame
	if journal.score.current != "election" or not journal.broadcast.is_running():
		quit(1)
		return
	journal.broadcast.custom_step(20.0)
	if "Nia" not in journal.election_banner.text or journal.results_bar.value != 56:
		quit(1)
		return
	journal.open("Today")
	if journal.score.current != "crisis":
		quit(1)
		return
	journal.open("Agenda")
	if not journal.body.find_children("*", "Button", true, false).any(func(b): return b.text == "Publish findings"):
		quit(1)
		return
	journal.confirm_order("Audit", "Review spending", {"topic":"audit"})
	journal.close()
	journal.set_layout(false)
	if not scene.bottom_dock.visible or journal.bar.visible:
		quit(1)
		return
	journal.large = true
	for title in journal.PAGES + ["Agenda","Regions","Assembly","Diplomatic hall","Offers","Negotiations","Enterprise","Foreign ventures"]:
		journal.open(title)
		await process_frame
		await process_frame
		if journal.body.size.x > journal.scroll.size.x + 1 or journal.paper.size.y > 960:
			printerr("Large text overflow in ",title)
			quit(1)
			return
		journal.scroll.scroll_vertical = 100000
		await process_frame
		var track: VScrollBar = journal.scroll.get_v_scroll_bar()
		if track.value + track.page + 1 < track.max_value:
			printerr("Unable to reach end of ",title)
			quit(1)
			return
	journal.large = false
	var loss: Dictionary = report.duplicate(true)
	loss.presidential_life.career.opposition = true
	loss.presidential_life.career.cycle = 2
	loss.presidential_life.career.last_result = "River Party is in opposition. Organize to regain office in the next election."
	journal.sync(loss)
	journal.close()
	await process_frame
	await process_frame
	await capture("Opposition")
	if journal.page != "Opposition" or not journal.shade.visible or journal.close_button.visible or not journal.foot.get_child(0).disabled:
		quit(1)
		return
	journal.open("Cabinet")
	if journal.page != "Opposition":
		quit(1)
		return
	journal.large = true
	for title in journal.PAGES + ["Opposition","Regions"]:
		journal.open(title)
		await process_frame
		await process_frame
		if journal.body.size.x > journal.scroll.size.x + 1 or journal.paper.size.y > 960:
			printerr("Overflow in ",title)
			quit(1)
			return
	journal.confirm_order("District listening tour","Gain 0.60 support points. Your next activity will be available after 5 minutes of play.",{"action":"opposition_action","activity":"listen"})
	await process_frame
	if journal.foot.visible or journal.refresh_button.visible:
		quit(1)
		return
	await capture("Opposition-review")
	report.presidential_life.career.cycle = 3
	journal.sync(report)
	journal.close()
	if journal.shade.visible:
		quit(1)
		return
	journal.score.adapt(false,false,false)
	await create_timer(0.2).timeout
	scene.queue_free()
	await process_frame
	quit(0)


func capture(title: String) -> void:
	if "--capture" in OS.get_cmdline_user_args() and DisplayServer.get_name() != "headless":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("res://../../artifacts/journal-" + title + ".png")
