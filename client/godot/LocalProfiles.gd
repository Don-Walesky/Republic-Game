extends RefCounted

const TEST_EMAIL := "tester@republic.test"
const STAGES := ["campaign", "beginner", "intermediate", "advanced"]
const TITLES := ["Campaign", "Beginner development", "Intermediate development", "Advanced development"]
const STATE := "presidential_desk_state.json"

static var profile_root := "user://"

static func active() -> String:
	return str(Engine.get_meta("republic_slot", ""))

static func select_slot(folder: String) -> void:
	Engine.set_meta("republic_slot", folder)

static func remember() -> void:
	if active().begins_with(profile_root.path_join("profiles/")):
		var file := FileAccess.open(profile_root.path_join("last_profile"), FileAccess.WRITE)
		if file:
			file.store_string(active().get_file())
			file.close()

static func last_profile() -> String:
	if FileAccess.file_exists(profile_root.path_join("last_profile")):
		var id := FileAccess.get_file_as_string(profile_root.path_join("last_profile"))
		if id.length() == 64 and id.is_valid_hex_number():
			return profile_root.path_join("profiles/") + id
	return ""

static func folder_for(email: String) -> String:
	return profile_root.path_join("profiles/") + email.strip_edges().to_lower().sha256_text()

static func read(path: String) -> Dictionary:
	if not FileAccess.file_exists(path):
		return {}
	var result = JSON.parse_string(FileAccess.get_file_as_string(path))
	return result if result is Dictionary else {}

static func session(folder: String) -> Dictionary:
	var state := read(folder.path_join(STATE))
	if state.is_empty():
		state = read(folder.path_join("pending.json"))
	return state

static func cli() -> String:
	if OS.has_feature("web"):
		return ""
	var root := ProjectSettings.globalize_path("res://").path_join("../../src/Republic.Cli").simplify_path()
	for mode in ["Debug", "Release"]:
		var dll := root.path_join("bin/%s/net8.0/Republic.Cli.dll" % mode)
		if FileAccess.file_exists(dll):
			return dll
	return ""

static func launch_test(index: int, tree: SceneTree) -> String:
	var command := cli()
	if command.is_empty():
		return "Local testing requires the Republic CLI desktop build."
	var folder := "user://playtests/" + Crypto.new().generate_random_bytes(12).hex_encode()
	var pid := OS.create_process("dotnet", [command, "--local-playtest", STAGES[index], ProjectSettings.globalize_path(folder)])
	if pid <= 0:
		return "Could not start .NET 8."
	var gateway := tree.current_scene
	while OS.is_process_running(pid):
		await tree.create_timer(0.15).timeout
		if not is_instance_valid(gateway) or gateway != tree.current_scene:
			return ""
	var code := OS.get_process_exit_code(pid)
	var data := session(folder)
	if code != 0 or data.is_empty():
		return "Test start failed. Rebuild Republic.Cli and check the .NET runtime."
	select_slot(folder)
	if index == 0:
		Engine.set_meta("launch_to_campaign_hq", true)
		tree.change_scene_to_file("res://Onboarding.tscn")
	else:
		tree.change_scene_to_file("res://ExecutiveOffice.tscn")
	return ""

static func add_picker(parent: VBoxContainer, feedback: Label) -> void:
	if not OS.has_feature("editor"):
		return
	var toggle := Button.new()
	toggle.name = "TestPlayer"
	toggle.text = "Test player   /   " + TEST_EMAIL
	toggle.toggle_mode = true
	parent.add_child(toggle)
	var options := GridContainer.new()
	options.name = "StartingScenarios"
	options.columns = 2
	options.hide()
	parent.add_child(options)
	toggle.toggled.connect(func(open: bool): options.visible = open)
	for i in STAGES.size():
		var button := Button.new()
		button.text = TITLES[i]
		button.custom_minimum_size.y = 38
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.add_theme_font_size_override("font_size", 14)
		button.tooltip_text = ["Campaign headquarters, advisers and election budget", "New government and starter resources", "Roads, power and hospital construction", "FX market, major infrastructure and rail construction"][i]
		options.add_child(button)
		button.pressed.connect(func():
			feedback.text = "Preparing " + TITLES[i] + "..."
			for child in options.get_children():
				child.disabled = true
			await parent.get_tree().process_frame
			await parent.get_tree().process_frame
			var error := await launch_test(i, parent.get_tree())
			if not error.is_empty() and is_instance_valid(feedback):
				feedback.text = error
				for child in options.get_children():
					child.disabled = false)
