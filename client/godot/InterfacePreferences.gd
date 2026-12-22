extends RefCounted

const SCALES := [100, 115, 130]
const PATH := "user://interface.cfg"
static var percent := 100
static var contrast := false
static var reduced := false
static var fullscreen := false
static var loaded := false

static func load_once() -> void:
	if loaded:
		return
	loaded = true
	var config := ConfigFile.new()
	if config.load(PATH) != OK:
		return
	var value = config.get_value("display", "percent", 100)
	percent = value if value in SCALES else 100
	contrast = config.get_value("display", "contrast", false) == true
	reduced = config.get_value("display", "reduced", false) == true
	fullscreen = config.get_value("display", "fullscreen", false) == true

static func save() -> Error:
	var config := ConfigFile.new()
	config.set_value("display", "percent", percent)
	config.set_value("display", "contrast", contrast)
	config.set_value("display", "reduced", reduced)
	config.set_value("display", "fullscreen", fullscreen)
	return config.save(PATH)
