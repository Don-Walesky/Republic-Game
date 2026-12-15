extends Node

const THEMES := {
	"study":preload("res://assets/music/study.wav"),
	"election":preload("res://assets/music/election.wav"),
	"crisis":preload("res://assets/music/crisis.wav")
}
var players := {}
var current := ""
var fade: Tween

func _ready() -> void:
	for key in THEMES:
		var player := AudioStreamPlayer.new()
		var wave := THEMES[key].duplicate() as AudioStreamWAV
		wave.loop_mode = AudioStreamWAV.LOOP_FORWARD
		wave.loop_begin = 0
		wave.loop_end = roundi(wave.get_length() * wave.mix_rate)
		player.stream = wave
		player.volume_db = -80
		add_child(player)
		players[key] = player

func adapt(enabled: bool, broadcast: bool, crisis: bool) -> void:
	var theme := "election" if broadcast else ("crisis" if crisis else "study")
	if not enabled:
		theme = ""
	if theme == current:
		return
	current = theme
	if fade:
		fade.kill()
	if not enabled:
		for player in players.values():
			player.stop()
			player.volume_db = -80
		return
	fade = create_tween().set_parallel()
	for key in players:
		var player: AudioStreamPlayer = players[key]
		if not player.playing:
			player.play()
		fade.tween_property(player,"volume_linear",0.28 if key == current else 0.0,1.8)


func _exit_tree() -> void:
	if fade:
		fade.kill()
	for player in players.values():
		player.stop()
		player.stream = null
	players.clear()
