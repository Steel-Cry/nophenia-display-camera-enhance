extends Node
@export var lane: Array[String]
@export var location_nonsense: Array[String]
@export var thunder_sfx: Array[AudioStream]
@export var anomaly_snd_bank_0: Array[AudioStream]
@export var anomaly_snd_bank_1: Array[AudioStream]
@export var anomaly_snd_bank_2: Array[AudioStream]
@export_file("*.tres") var all_wallpaper: Array[String]
var author: String = "lane (emiwa)"
var startup_seed: int = 0
var is_debug: bool = OS.is_debug_build()
var active_stage: stage
var active_stage_light: Color = Color.WHITE
var to_entrance: int = 0
var _temp_config = ConfigFile.new()
var battery_status: int = 100
var new_mail: int = 0
var visited_dreams: Array[int]
var no_tex: Texture2D = PlaceholderTexture2D.new()
var nia: player
var _photo_grid: bool = false
var _photo_grid_node: Control = null
var _photo_level: bool = false
var _photo_level_node: Control = null
var _photo_roll_hints: Node = null
const _PHOTO_ASPECT_CODES: Array = ["16:9", "4:3", "16:10", "3:2", "21:9", "65:24", "32:9"]
var _photo_aspects: Array = []
var _photo_aspect_active: Array = []
var _photo_aspect_idx: int = 0
var _photo_aspect_restore: String = ""
var _photo_aspect_hints: Node = null
var _photo_aspect_hint_label: Label = null
var _photo_aspect_key_nodes: Array = []
var _photo_focal_label: Label = null
var _photo_was_freecam: bool = false
var _photo_shot_busy: bool = false
var _custom_aspects: Array = []
var _game_aspects: bool = false
var _screen_override: Vector2i = Vector2i.ZERO
var _screen_aspect: String = ""
var _camera_enhance: bool = false
var _focal_display: String = "diag"
var _focal_convert: bool = false
var _focal_factor: float = 1.0
var _exposure_ev: float = 0.0
var _exposure_outside: bool = false
var _exp_env: Environment = null
var _exp_base: float = 1.0
var _exp_applied: float = 0.0
var _photo_exp_hints: Node = null
var _photo_exp_key_nodes: Array = []
var _photo_zoom_key_node: Control = null
var _photo_hud_manual_hidden: bool = false
var _photo_hud_force_visible: bool = false
var _start_stage: String = ""
var _start_stage_wait: float = 0.0
var _overlay_scan_t: float = 0.0
var _overlay_rect_ids: Array = []
@export_file("*.tscn") var _traverse_random: Array[String]
func _init() -> void:
 RenderingServer.set_debug_generate_wireframes(true)
func _ready() -> void:
 _init_steam()
 self.process_mode = Node.PROCESS_MODE_ALWAYS
 get_tree().node_added.connect(_on_tree_node_added)
 var _error = _temp_config.load("user://config.ini")
 if ! _error:
  for _key in _temp_config.get_section_keys("setting"):
   config.set(_key, _temp_config.get_value("setting", _key, config.get(_key)))
 var _mod_cfg = ConfigFile.new()
 if _mod_cfg.load("user://nophenia_mod.ini") == OK:
  config.render_aspect = str(_mod_cfg.get_value("display", "aspect", config.render_aspect))
  config.render_scale = float(_mod_cfg.get_value("display", "scale", config.render_scale))
  config.render_height = int(_mod_cfg.get_value("display", "height", config.render_height))
  _photo_grid = int(_mod_cfg.get_value("display", "grid", 0)) == 1
  _photo_level = int(_mod_cfg.get_value("display", "level", 0)) == 1
  _camera_enhance = int(_mod_cfg.get_value("display", "camera_enhance", 0)) == 1
  _focal_display = str(_mod_cfg.get_value("display", "focal_display", "diag"))
  if _focal_display not in ["diag", "horiz", "vert"]: _focal_display = "diag"
  _focal_convert = int(_mod_cfg.get_value("display", "focal_convert", 0)) == 1
  _focal_factor = float(_mod_cfg.get_value("display", "focal_factor", 1.0))
  if _focal_factor < 0.05: _focal_factor = 0.05
  if _focal_factor > 30.0: _focal_factor = 30.0
  _exposure_ev = clampf(float(_mod_cfg.get_value("display", "exposure_ev", 0.0)), -4.0, 4.0)
  _exposure_outside = int(_mod_cfg.get_value("display", "exposure_outside", 0)) == 1
  _start_stage = str(_mod_cfg.get_value("display", "start_stage", "")).strip_edges()
  if _start_stage != "" and ! ResourceLoader.exists("res://stage/%s.tscn" % _start_stage):
   _start_stage = ""
  var _ca: String = str(_mod_cfg.get_value("display", "custom_aspects", "")).replace("\"", "")
  if _ca != "":
   for _t in _ca.split(","):
    var _c: String = _t.strip_edges()
    if _c != "" and _custom_aspect_ok(_c) and _c not in _custom_aspects:
     _custom_aspects.append(_c)
  _game_aspects = int(_mod_cfg.get_value("display", "game_aspects", 0)) == 1
  var _sw: int = int(_mod_cfg.get_value("display", "screen_w", 0))
  var _sh: int = int(_mod_cfg.get_value("display", "screen_h", 0))
  if _sw > 0 and _sh > 0:
   _screen_override = Vector2i(_sw, _sh)
  var _pa: String = str(_mod_cfg.get_value("display", "photo_aspects", "")).replace("\"", "")
  if _pa != "":
   for _t in _pa.split(","):
    var _a: String = _t.strip_edges()
    if _a != "" and _is_valid_aspect(_a) and _a not in _photo_aspects:
     _photo_aspects.append(_a)
  _ensure_aspect_actions()
  _screen_aspect = _screen_aspect_code()
  config.render_aspect = _screen_aspect
 if DisplayServer.window_get_current_screen() != config.current_screen: DisplayServer.window_set_current_screen(config.current_screen)
 apply_config()
 get_window().set_min_size(Vector2i(320, 240))
 var _battery_timer = Timer.new()
 _battery_timer.autostart = true
 _battery_timer.wait_time = randf_range(20.0, 120.0)
 _battery_timer.timeout.connect(func ():
  battery_status = clamp(battery_status - randi_range(0, 3), 10, 100)
  if find("pause_menu"): find("pause_menu").upd_battery()
  )
 call_deferred("add_child", _battery_timer)
 validate_folder("gallery")
 show_location()
 _adjust_window_size()
 await _no_render_fix()
 for _n in $trans.get_children(): _n.hide()
 _ensure_photo_hud()
var steam_api: Object = null
func _init_steam() -> void:
 if Engine.has_singleton("Steam"): steam_api = Engine.get_singleton("Steam")
 else: steam_api = null
func is_steam() -> bool:
 if Engine.has_singleton("Steam"): return true
 return false
func add_stat(_stat: String):
 if game.is_steam():
  steam_api.setStatInt(_stat, steam_api.getStatInt(_stat) + 1)
  steam_api.storeStats()
  print_debug(_stat, " ", steam_api.getStatInt(_stat))
var _cd_fullscreen: bool = false
func _input(_event: InputEvent) -> void:
 if _event is not InputEventMouseMotion and _event is not InputEventJoypadMotion:
  if _event is InputEventJoypadButton:
   if ! is_using_gamepad:
    is_using_gamepad = true
    input_changed.emit()
    print_debug("Input has been changed to gamepad.")
  else:
   if is_using_gamepad:
    is_using_gamepad = false
    input_changed.emit()
    print_debug("Input has been changed to keyboard.")
 if Input.is_action_just_pressed("screenshot"): screenshot()
 if Input.is_action_just_pressed("screenshot_bad"): screenshot(true)
 if Input.is_action_just_pressed("fullscreen") and ! _cd_fullscreen:
  _cd_fullscreen = true
  config.fullscreen = ! config.fullscreen
  apply_config()
  await get_tree().create_timer(1.0).timeout
  _cd_fullscreen = false
func close_game():
 if is_instance_valid(active_stage): if active_stage.anomaly_occurring: return
 apply_config()
 if ! _game_closing:
  capture_mice(false)
  _game_closing = true
  if nia: nia.empty_face()
  if is_instance_valid(active_stage):
   if active_stage.environment and randi_range(0, 5) == 3:
    active_stage.environment.fog_sky_affect = 0.0
    active_stage.environment.sky = null
    active_stage.environment.background_mode = Environment.BG_COLOR
    active_stage.environment.background_color = Color.BLACK
    active_stage.environment.background_energy_multiplier = 1.0
   corrupt_textures()
   match randi_range(0, 8):
    4: corrupt_meshes()
  for _tween_clean in get_tree().get_processed_tweens(): _tween_clean.kill()
  get_viewport().scaling_3d_scale = randf_range(0.7, 0.9)
  get_tree().paused = true
  await RenderingServer.frame_post_draw
  RenderingServer.viewport_set_update_mode(get_viewport().get_viewport_rid(), RenderingServer.VIEWPORT_UPDATE_DISABLED)
  audio.play_snd(loadres("out_of_memory"), -1.0, randf_range(0.2, 0.4))
  await audio.buffer_audio(randi_range(0, 1))
 else: get_tree().quit()
 await get_tree().process_frame
 if OS.has_feature("web"): JavaScriptBridge.eval("window.close()")
 else: get_tree().quit()
func corrupt_meshes():
 var _mesh = game.findall_type("MeshInstance3D")
 var _temp_mesh = []
 if _mesh:
  for _n in _mesh:
   if _n.mesh:
    _temp_mesh.append(_n.mesh)
  for _a in _mesh:
   if _a.mesh and randi_range(0, 77) > 39:
    _a.mesh = ran_array(_temp_mesh)
func corrupt_textures():
 var _mesh = game.findall_type("MeshInstance3D")
 if _mesh:
  for _n in _mesh:
   for _a in _n.get_surface_override_material_count():
    if _n.get_active_material(_a) is StandardMaterial3D:
     _n.get_active_material(_a).uv1_offset = Vector3(randf_range(-10.0, 10.0), randf_range(-10.0, 10.0), randf_range(-10.0, 10.0))
     _n.get_active_material(_a).uv1_scale = Vector3(randf_range(-2.0, 2.0), randf_range(-2.0, 2.0), randf_range(-2.0, 2.0))
     match randi_range(0, 6):
      2: _n.get_active_material(_a).albedo_texture = no_tex
func reset_game():
 damage_her()
 battery_status = 100
 config.has_ended = false
 config.unlocked_wallpaper = [0, 1]
 config.active_wallpaper = 0
 config.last_visited = ""
 config.visited.clear()
 audio.buffer_audio()
 apply_config()
 if config.outlived >= 320: game.change_stage("stage_fog")
 else: change_stage("title")
 get_window().request_attention()
func rumble(_device: int, _weak_magnitude: float, _strong_magnitude: float, _duration: float = 0):
 if ! config.gamepad_use_rumble or ! is_using_gamepad: return
 Input.start_joy_vibration(_device, _weak_magnitude, _strong_magnitude, _duration)
func capture_mice(_capture: bool):
 match _capture:
  true: Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
  _: Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
var trans_id: int = 0
var transing: bool = false
func trans(_in: bool = false, _buffer_audio: bool = true):
 if transing: return
 transing = true
 if _in and _buffer_audio: audio.buffer_audio(randi_range(0, 1))
 var _time_mult = 1.0
 if _is_end: _time_mult = 4.0
 %loading_indicator.show()
 match trans_id:
  1:
   %trans_mosaic.show()
   await create_tween().tween_property(%trans_mosaic.material, "shader_parameter/state", 1 + (78 * int(_in)), 0.6 * _time_mult).from(1 + (78 * int(! _in))).set_trans(Tween.TRANS_SINE).finished
  2:
   %trans_color.modulate.a = 1 * int(! _in)
   %trans_color.show()
   var _a: float = 1.0
   if ! _in: _a = -1.0
   for _buffer in range(4):
    %trans_color.modulate.a = %trans_color.modulate.a + (_a * (1.0 / 4.0))
    await get_tree().create_timer(0.08 * _time_mult).timeout
   await get_tree().create_timer(0.4 * _time_mult).timeout
  3:
   %trans_zoom.show()
   await create_tween().tween_property(%trans_zoom.material, "shader_parameter/state", 1.0 + (8.0 * int(_in)), 0.4 * _time_mult).finished
  4:
   %trans_sorting.show()
   await create_tween().tween_property(%trans_sorting.material, "shader_parameter/sort", 3.0 * int(_in), 0.9 * _time_mult).finished
  5:
   %trans_pixel.show()
   await create_tween().tween_property(%trans_pixel.material, "shader_parameter/state", -1.0 + 2.0 * int(! _in), 0.6 * _time_mult).finished
  6:
   %trans_circular.show()
   await create_tween().tween_property(%trans_circular.material, "shader_parameter/state", _trans_circular_max() * int(! _in), 0.7 * _time_mult).from(_trans_circular_max() * int(_in)).set_trans(Tween.TRANS_SINE).finished
  7:
   %trans_invert.show()
   await create_tween().tween_property(%trans_invert, "color:a", 1.0 * int(_in), 0.7 * _time_mult).from(1.0 * int(! _in)).set_trans(Tween.TRANS_SINE).finished
  8:
   %trans_bloom.show()
   create_tween().tween_property(%trans_bloom, "modulate:a", 1.0 * int(_in), 0.5 * _time_mult).from(1.0 * int(! _in))
   await create_tween().tween_property(%trans_bloom.material, "shader_parameter/state", 20.0 * int(_in), 1.0 * _time_mult).from(20.0 * int(! _in)).set_trans(Tween.TRANS_SINE).finished
  _:
   var _capture = get_viewport().get_texture().get_image()
   await RenderingServer.frame_post_draw
   %trans_fade.texture = ImageTexture.create_from_image(_capture)
   %trans_fade.show()
 if ! _in:
  match trans_id:
   _: await create_tween().tween_property(%trans_fade, "modulate:a", 0.0, 0.7 * _time_mult).from(1.0).set_trans(Tween.TRANS_SINE).finished
  for _n in $trans.get_children(): _n.hide()
  %trans_fade.modulate.a = 1.0
 transing = false
func _no_render_fix():
 get_viewport().scaling_3d_scale = 0.5
 await RenderingServer.frame_post_draw
 get_viewport().transparent_bg = true
 await RenderingServer.frame_post_draw
 get_viewport().transparent_bg = false
 await RenderingServer.frame_post_draw
 get_viewport().scaling_3d_scale = clampf(config.render_scale, 0.25, 2.0)
 await RenderingServer.frame_post_draw
func _aspect_of(_code: String) -> float:
 match _code:
  "4:3":
   return 4.0 / 3.0
  "16:10":
   return 16.0 / 10.0
  "3:2":
   return 3.0 / 2.0
  "16:9":
   return 16.0 / 9.0
  "21:9":
   return 21.0 / 9.0
  "65:24":
   return 65.0 / 24.0
  "32:9":
   return 32.0 / 9.0
 var _p: PackedStringArray = _code.split(":")
 if _p.size() == 2:
  var _a: float = _p[0].strip_edges().to_float()
  var _b: float = _p[1].strip_edges().to_float()
  if _a > 0.0 and _b > 0.0:
   return _a / _b
 return 0.0
func _custom_aspect_ok(_code: String) -> bool:
 var _r: float = _aspect_of(_code)
 return _r >= (4.0 / 3.0) - 0.002 and _r <= (32.0 / 9.0) + 0.002
func _is_valid_aspect(_code: String) -> bool:
 if _code in _PHOTO_ASPECT_CODES: return true
 if _code in _custom_aspects: return true
 return _custom_aspect_ok(_code)
func _ensure_aspect_actions() -> void:
 for _def in [["photo_aspect_prev", KEY_BRACKETLEFT], ["photo_aspect_next", KEY_BRACKETRIGHT]]:
  if ! InputMap.has_action(_def[0]):
   InputMap.add_action(_def[0])
   var _ev := InputEventKey.new()
   _ev.keycode = _def[1]
   _ev.physical_keycode = _def[1]
   InputMap.action_add_event(_def[0], _ev)
func _cycle_aspect(_d: int) -> void:
 _photo_idle_reset()
 var _l: Array = _photo_aspect_list()
 if _l.size() <= 1: return
 var _i: int = _l.find(config.render_aspect)
 if _i < 0: _i = 0
 _i = (_i + _d + _l.size()) % _l.size()
 var _new: String = _l[_i]
 if _new != config.render_aspect:
  config.render_aspect = _new
  _apply_render_mode()
 _update_photo_aspect_hint()
func _screen_aspect_code() -> String:
 var _sz: Vector2i = _get_screen_size()
 var _w: int = maxi(1, _sz.x)
 var _h: int = maxi(1, _sz.y)
 var _r: float = float(_w) / float(_h)
 for _c in _PHOTO_ASPECT_CODES:
  if absf(_aspect_of(_c) - _r) <= 0.01 * _r:
   return _c
 return str(_w) + ":" + str(_h)
func _get_render_aspect() -> float:
 var _r: float = _aspect_of(config.render_aspect)
 if _r > 0.0: return _r
 return 16.0 / 9.0
func _get_render_base() -> Array:
 match config.render_aspect:
  "4:3":
   return [Vector2i(640, 480), 1.0]
  "16:10":
   return [Vector2i(768, 480), 1.0]
  "3:2":
   return [Vector2i(720, 480), 1.0]
  "16:9":
   return [Vector2i(640, 360), 0.75]
  "21:9":
   return [Vector2i(1120, 480), 1.0]
  "65:24":
   return [Vector2i(1300, 480), 1.0]
  "32:9":
   return [Vector2i(1600, 450), 0.9375]
 var _r: float = _aspect_of(config.render_aspect)
 if _r > 0.0:
  return [Vector2i(maxi(1, int(round(480.0 * _r))), 480), 1.0]
 return [Vector2i(640, 360), 0.75]
var _lowres_layer: CanvasLayer = null
var _lowres_mat: ShaderMaterial = null
func _apply_render_mode():
 var _win: Window = get_window()
 if _win.content_scale_mode != Window.CONTENT_SCALE_MODE_CANVAS_ITEMS:
  _win.content_scale_mode = Window.CONTENT_SCALE_MODE_CANVAS_ITEMS
 if _win.content_scale_aspect != Window.CONTENT_SCALE_ASPECT_KEEP:
  _win.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
 var _base: Array = _get_render_base()
 if _win.content_scale_size != _base[0]:
  _win.content_scale_size = _base[0]
 if ! is_equal_approx(_win.content_scale_factor, _base[1]):
  _win.content_scale_factor = _base[1]
 _apply_lowres()
 _fit_screen_filters()
func _get_screen_size() -> Vector2i:
 if _screen_override.x > 0 and _screen_override.y > 0:
  return _screen_override
 var _sz: Vector2i = DisplayServer.screen_get_size(DisplayServer.window_get_current_screen())
 if _sz.x <= 0 or _sz.y <= 0:
  _sz = get_window().size
 return _sz
func _get_render_max_height() -> int:
 var _sz: Vector2i = _get_screen_size()
 var _h: int = mini(int(round(_sz.x / _get_render_aspect())), _sz.y)
 return maxi(1, _h)
func _apply_lowres():
 # render_height: 0 or >= max = native. Otherwise lower "render resolution":
 # 2D stays laid out on the 480-high design canvas and is point-resampled to WxH at the end;
 # 3D is rendered at WxH too (scaling_3d_scale multiplied by rh/maxh).
 var _maxh: int = _get_render_max_height()
 var _rh: int = config.render_height
 var _minh: int = mini(480, _maxh)
 if _rh > 0:
  _rh = clampi(_rh, _minh, _maxh)
 var _lowres: bool = _rh > 0 and _rh < _maxh
 if _lowres:
  _ensure_lowres_layer()
  _lowres_layer.visible = true
  var _rw: int = maxi(1, int(round(_rh * _get_render_aspect())))
  _lowres_mat.set_shader_parameter("cells", Vector2(_rw, _rh))
  get_viewport().scaling_3d_scale = clampf(clampf(config.render_scale, 0.25, 2.0) * float(_rh) / float(_maxh), 0.25, 2.0)
 else:
  if _lowres_layer != null:
   _lowres_layer.visible = false
  get_viewport().scaling_3d_scale = clampf(config.render_scale, 0.25, 2.0)
func _ensure_lowres_layer() -> void:
 if _lowres_layer != null: return
 _lowres_layer = CanvasLayer.new()
 _lowres_layer.layer = 20
 var _bb := BackBufferCopy.new()
 _bb.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
 _lowres_layer.add_child(_bb)
 _lowres_mat = ShaderMaterial.new()
 var _sh := Shader.new()
 _sh.code = "shader_type canvas_item;\nuniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_nearest;\nuniform vec2 cells = vec2(1300.0, 480.0);\nvoid fragment() {\n vec2 c = floor(SCREEN_UV * cells);\n vec2 uv = (c + 0.5) / cells;\n COLOR = vec4(texture(screen_texture, uv).rgb, 1.0);\n}"
 _lowres_mat.shader = _sh
 var _cr := ColorRect.new()
 _cr.material = _lowres_mat
 _cr.anchor_right = 1.0
 _cr.anchor_bottom = 1.0
 _cr.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _lowres_layer.add_child(_cr)
 add_child(_lowres_layer)
func _grid_line(_vertical: bool, _t: float, _col: Color, _shift: float) -> ColorRect:
 var _r := ColorRect.new()
 _r.color = _col
 _r.mouse_filter = Control.MOUSE_FILTER_IGNORE
 if _vertical:
  _r.anchor_left = _t
  _r.anchor_right = _t
  _r.anchor_top = 0.0
  _r.anchor_bottom = 1.0
  _r.offset_left = -0.5 + _shift
  _r.offset_right = 0.5 + _shift
 else:
  _r.anchor_left = 0.0
  _r.anchor_right = 1.0
  _r.anchor_top = _t
  _r.anchor_bottom = _t
  _r.offset_top = -0.5 + _shift
  _r.offset_bottom = 0.5 + _shift
 return _r
func _ensure_photo_grid() -> void:
 if ! _photo_grid: return
 if is_instance_valid(_photo_grid_node): return
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null and nia != null:
  _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 _photo_grid_node = Control.new()
 _photo_grid_node.name = "photo_grid"
 _photo_grid_node.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _photo_grid_node.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 _layer.add_child(_photo_grid_node)
 for _i in [1, 2]:
  var _t: float = float(_i) / 3.0
  for _vertical in [true, false]:
   _photo_grid_node.add_child(_grid_line(_vertical, _t, Color(0.0, 0.0, 0.0, 0.35), 1.0))
   _photo_grid_node.add_child(_grid_line(_vertical, _t, Color(1.0, 1.0, 1.0, 0.32), 0.0))
func _ensure_photo_hud() -> void:
 _center_photo_viewfinder()
 if ! _camera_enhance: return
 _ensure_photo_grid()
 _ensure_photo_level()
 _ensure_photo_roll_hints()
 _ensure_photo_aspect_hint()
 _ensure_photo_focal_label()
 _ensure_topright_hints()
func _ensure_photo_level() -> void:
 if ! _photo_level: return
 if is_instance_valid(_photo_level_node): return
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null and nia != null:
  _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 _photo_level_node = Control.new()
 _photo_level_node.name = "photo_level"
 _photo_level_node.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _photo_level_node.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 _layer.add_child(_photo_level_node)
 _photo_level_node.draw.connect(_draw_photo_level.bind(_photo_level_node))
 _photo_level_node.queue_redraw()
func _photo_roll_deg() -> float:
 if nia == null or ! is_instance_valid(nia): return 0.0
 var _fc: Node3D = nia.get_node_or_null("%freecam")
 if _fc == null: return 0.0
 var _b: Basis = _fc.global_transform.basis.orthonormalized()
 return rad_to_deg(atan2(_b.x.y, _b.y.y))
func _photo_zero_roll(_fc: Node3D) -> void:
 var _fwd: Vector3 = -_fc.global_transform.basis.z
 if absf(_fwd.y) > 0.995: return
 _fc.look_at(_fc.global_position + _fwd, Vector3.UP)
func _draw_photo_level(_c: Control) -> void:
 if ! is_instance_valid(_c): return
 var _w: float = _c.size.x
 var _h: float = _c.size.y
 if _w <= 0.0 or _h <= 0.0: return
 var _piv: Vector2 = Vector2(_w * 0.5, _h / 3.0)
 var _roll: float = _photo_roll_deg()
 var _level: bool = absf(_roll) <= 1.0
 var _col: Color = Color(0.55, 1.0, 0.62, 0.95) if _level else Color(1.0, 1.0, 1.0, 0.88)
 var _sh: Color = Color(0.0, 0.0, 0.0, 0.5)
 var _ang: float = deg_to_rad(_roll)
 var _dir: Vector2 = Vector2(cos(_ang), sin(_ang))
 var _half: float = _w / 6.0
 _c.draw_line(_piv - _dir * _half + Vector2(1, 1), _piv + _dir * _half + Vector2(1, 1), _sh, 2.0, true)
 _c.draw_line(_piv - _dir * _half, _piv + _dir * _half, _col, 1.0, true)
 var _font: Font = _c.get_theme_default_font()
 var _ri: int = int(round(_roll))
 var _txt: String = "0°" if _level else (("+%d°" % _ri) if _ri > 0 else ("%d°" % _ri))
 _c.draw_string(_font, Vector2(_piv.x - 50.0, _piv.y - 9.0), _txt, HORIZONTAL_ALIGNMENT_CENTER, 100.0, 12, _col)
func _ensure_photo_roll_hints() -> void:
 if is_instance_valid(_photo_roll_hints): return
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null and nia != null:
  _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _box: Node = _layer.get_node_or_null("v_box_container")
 if _box == null: return
 var _scene: PackedScene = load("res://resource/control_hint.tscn")
 if _scene == null: return
 for _def in [["photo_roll_left", KEY_Z, "Roll Left"], ["photo_roll_right", KEY_C, "Roll Right"], ["photo_roll_reset", KEY_X, "Reset Roll"]]:
  if ! InputMap.has_action(_def[0]):
   InputMap.add_action(_def[0])
   var _ev := InputEventKey.new()
   _ev.keycode = _def[1]
   _ev.physical_keycode = _def[1]
   InputMap.action_add_event(_def[0], _ev)
 var _row := HBoxContainer.new()
 _row.name = "photo_roll_hints"
 _row.mouse_filter = Control.MOUSE_FILTER_IGNORE
 var _hz: Control = _scene.instantiate()
 _hz.name = "hint_roll_z"
 _hz.set("_input_action", "photo_roll_left")
 _row.add_child(_hz)
 var _hc: Control = _scene.instantiate()
 _hc.name = "hint_roll_c"
 _hc.set("_action", "Roll Left / Roll Right")
 _hc.set("_input_action", "photo_roll_right")
 _row.add_child(_hc)
 _box.add_child(_row)
 var _hx: Control = _scene.instantiate()
 _hx.name = "hint_roll_x"
 _hx.set("_action", "Reset Roll")
 _hx.set("_input_action", "photo_roll_reset")
 _box.add_child(_hx)
 _photo_roll_hints = _row

func _ensure_photo_aspect_hint() -> void:
 if is_instance_valid(_photo_aspect_hints): return
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null and nia != null:
  _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _box: Node = _layer.get_node_or_null("v_box_container")
 if _box == null: return
 var _scene: PackedScene = load("res://resource/control_hint.tscn")
 if _scene == null: return
 for _def in [["photo_aspect_prev", KEY_BRACKETLEFT], ["photo_aspect_next", KEY_BRACKETRIGHT]]:
  if ! InputMap.has_action(_def[0]):
   InputMap.add_action(_def[0])
   var _ev := InputEventKey.new()
   _ev.keycode = _def[1]
   _ev.physical_keycode = _def[1]
   InputMap.action_add_event(_def[0], _ev)
 var _row := HBoxContainer.new()
 _row.name = "photo_aspect_hints"
 _row.mouse_filter = Control.MOUSE_FILTER_IGNORE
 var _hp: Control = _scene.instantiate()
 _hp.name = "hint_aspect_prev"
 _hp.set("_input_action", "photo_aspect_prev")
 _row.add_child(_hp)
 var _hn: Control = _scene.instantiate()
 _hn.name = "hint_aspect_next"
 _hn.set("_action", "Aspect  " + config.render_aspect)
 _hn.set("_input_action", "photo_aspect_next")
 _row.add_child(_hn)
 _box.add_child(_row)
 _photo_aspect_hints = _row
 _photo_aspect_hint_label = _hn.get_node_or_null("%hint_key_info") as Label
 _photo_aspect_key_nodes = [_hp, _hn]
 call_deferred("_apply_aspect_key_text")
 if ! translation_changed.is_connected(_apply_aspect_key_text): translation_changed.connect(_apply_aspect_key_text)
 if ! input_changed.is_connected(_apply_aspect_key_text): input_changed.connect(_apply_aspect_key_text)
func _apply_aspect_key_text() -> void:
 if _photo_aspect_key_nodes.size() < 2: return
 var _txt: Array = ["[", "]"]
 for _i in range(2):
  var _h: Node = _photo_aspect_key_nodes[_i]
  if _h == null or ! is_instance_valid(_h): continue
  var _k: RichTextLabel = _h.get_node_or_null("%hint_key") as RichTextLabel
  var _ko: RichTextLabel = _h.get_node_or_null("%hint_key_outline") as RichTextLabel
  if _k != null:
   _k.text = "[pulse freq=0.5 color=#ffffff50 ease=-1.0]" + str(_txt[_i])
  if _ko != null and _k != null:
   _ko.text = _k.text
  _h.call("_size_fix")
func _ensure_photo_focal_label() -> void:
 if is_instance_valid(_photo_focal_label): return
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null and nia != null:
  _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _lbl := Label.new()
 _lbl.name = "photo_focal_label"
 _lbl.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _lbl.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
 _lbl.vertical_alignment = VERTICAL_ALIGNMENT_BOTTOM
 _lbl.anchor_left = 1.0
 _lbl.anchor_top = 1.0
 _lbl.anchor_right = 1.0
 _lbl.anchor_bottom = 1.0
 _lbl.offset_left = -460.0
 _lbl.offset_top = -60.0
 _lbl.offset_right = -16.0
 _lbl.offset_bottom = -14.0
 _lbl.add_theme_font_size_override("font_size", 16)
 _lbl.add_theme_color_override("font_color", Color(1, 1, 1, 0.78))
 _lbl.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.85))
 _lbl.add_theme_constant_override("shadow_offset_x", 2)
 _lbl.add_theme_constant_override("shadow_offset_y", 1)
 _lbl.add_theme_constant_override("shadow_outline_size", 2)
 _lbl.text = ""
 _layer.add_child(_lbl)
 _photo_focal_label = _lbl

func _update_focal_display(_fc: Node) -> void:
 if _photo_focal_label == null or ! is_instance_valid(_photo_focal_label): return
 var _cam: Camera3D = _fc as Camera3D
 if _cam == null: return
 var _v: float = clampf(_cam.fov, 1.0, 179.0)
 var _t: float = tan(deg_to_rad(_v * 0.5))
 var _a: float = _get_render_aspect()
 var _f: float = 0.0
 if _focal_display == "diag":
  _f = 21.633 / (_t * sqrt(1.0 + _a * _a))
 elif _focal_display == "horiz":
  _f = 18.0 / (_t * _a)
 elif _focal_display == "vert":
  _f = 12.0 / _t
 else:
  return
 if _focal_convert: _f = _f / _focal_factor
 var _txt: String = "%dmm" % [int(round(_f))]
 _txt = _txt + "  " + _exposure_label()
 if _photo_focal_label.text != _txt: _photo_focal_label.text = _txt

func _exposure_label() -> String:
 var _k: int = int(round(_exposure_ev * 3.0))
 if _k == 0: return "EV 0"
 var _a: int = absi(_k)
 var _w: int = _a / 3
 var _f: int = _a % 3
 var _n: String = str(_w) + (".0" if _f == 0 else (".3" if _f == 1 else ".7"))
 return "EV " + ("+" if _k > 0 else "-") + _n

func _save_exposure_ev() -> void:
 var _c := ConfigFile.new()
 if _c.load("user://nophenia_mod.ini") == OK:
  _c.set_value("display", "exposure_ev", snappedf(_exposure_ev, 0.001))
  _c.save("user://nophenia_mod.ini")

func _bump_exposure(_step: int) -> void:
 var _k: int = clampi(int(round(_exposure_ev * 3.0)) + _step, -12, 12)
 _exposure_ev = float(_k) / 3.0
 _save_exposure_ev()
 _photo_idle_reset()

func _update_exposure() -> void:
 var _env: Environment = null
 if active_stage != null and is_instance_valid(active_stage) and active_stage.environment != null:
  _env = active_stage.environment
 if _env == null:
  _exp_env = null
  return
 if _env != _exp_env:
  _exp_env = _env
  _exp_applied = 0.0
 var _want: float = 0.0
 if _camera_enhance and _exposure_ev != 0.0 and (_exposure_outside or (nia != null and is_instance_valid(nia) and nia.is_freecam)):
  _want = _exposure_ev
 if _exp_applied == 0.0:
  _exp_base = _env.tonemap_exposure
  if _want != 0.0:
   _env.tonemap_exposure = _exp_base * pow(2.0, _want)
   _exp_applied = _want
  return
 if _want == 0.0:
  _env.tonemap_exposure = _exp_base
  _exp_applied = 0.0
 else:
  _env.tonemap_exposure = _exp_base * pow(2.0, _want)
  _exp_applied = _want

func _start_stage_clear() -> void:
 var _c := ConfigFile.new()
 if _c.load("user://nophenia_mod.ini") == OK:
  if _c.has_section_key("display", "start_stage"):
   _c.erase_section_key("display", "start_stage")
   _c.save("user://nophenia_mod.ini")

func _hint_text(_t: String) -> Label:
 var _l := Label.new()
 _l.text = _t
 _l.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
 _l.add_theme_font_size_override("font_size", 16)
 _l.add_theme_color_override("font_color", Color(1, 1, 1, 0.78))
 _l.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.85))
 _l.add_theme_constant_override("shadow_offset_x", 2)
 _l.add_theme_constant_override("shadow_offset_y", 1)
 _l.add_theme_constant_override("shadow_outline_size", 2)
 return _l

func _make_tr_row(_name: String, _y: float, _text: String) -> HBoxContainer:
 var _row := HBoxContainer.new()
 _row.name = _name
 _row.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _row.anchor_left = 1.0
 _row.anchor_top = 0.0
 _row.anchor_right = 1.0
 _row.anchor_bottom = 0.0
 _row.offset_left = -420.0
 _row.offset_right = -16.0
 _row.offset_top = _y
 _row.offset_bottom = _y + 48.0
 _row.alignment = BoxContainer.ALIGNMENT_END
 _row.add_child(_hint_text(_text))
 var _gap := Control.new()
 _gap.custom_minimum_size = Vector2(10.0, 0.0)
 _gap.mouse_filter = Control.MOUSE_FILTER_IGNORE
 _row.add_child(_gap)
 return _row

func _set_hint_glyph(_h: Node, _glyph: String) -> void:
 if _h == null or ! is_instance_valid(_h): return
 var _k: RichTextLabel = _h.get_node_or_null("%hint_key") as RichTextLabel
 var _ko: RichTextLabel = _h.get_node_or_null("%hint_key_outline") as RichTextLabel
 if _k != null:
  _k.text = "[pulse freq=0.5 color=#ffffff50 ease=-1.0]" + _glyph
 if _ko != null and _k != null:
  _ko.text = _k.text
 _h.call("_size_fix")

func _ensure_topright_hints() -> void:
 if is_instance_valid(_photo_exp_hints): return
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null and nia != null:
  _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _scene: PackedScene = load("res://resource/control_hint.tscn")
 if _scene == null: return
 for _def in [["photo_exposure_down", KEY_SEMICOLON], ["photo_exposure_up", KEY_APOSTROPHE], ["photo_wheel_zoom", KEY_F13], ["photo_slow_move", KEY_SHIFT], ["photo_fast_move", KEY_CTRL], ["photo_toggle_hud", KEY_B]]:
  if ! InputMap.has_action(_def[0]):
   InputMap.add_action(_def[0])
   var _ev := InputEventKey.new()
   _ev.keycode = _def[1]
   _ev.physical_keycode = _def[1]
   InputMap.action_add_event(_def[0], _ev)
 # R : Reset Zoom
 var _rrow: HBoxContainer = _make_tr_row("photo_reset_camera_hint", 208.0, "Reset Zoom")
 var _hr: Control = _scene.instantiate()
 _hr.name = "hint_reset_camera"
 _hr.set("_input_action", "reset_freecam")
 _rrow.add_child(_hr)
 _layer.add_child(_rrow)
 # Exposure : ; / '
 var _erow: HBoxContainer = _make_tr_row("photo_exposure_hints", 16.0, "Exposure")
 var _hd: Control = _scene.instantiate()
 _hd.name = "hint_exposure_down"
 _hd.set("_input_action", "photo_exposure_down")
 _erow.add_child(_hd)
 var _hu: Control = _scene.instantiate()
 _hu.name = "hint_exposure_up"
 _hu.set("_input_action", "photo_exposure_up")
 _erow.add_child(_hu)
 _layer.add_child(_erow)
 # Slow Move : Shift
 var _srow: HBoxContainer = _make_tr_row("photo_slowmove_hints", 64.0, "Slow Move")
 var _hs: Control = _scene.instantiate()
 _hs.name = "hint_slow_move"
 _hs.set("_input_action", "photo_slow_move")
 _srow.add_child(_hs)
 _layer.add_child(_srow)
 # Fast Move : Ctrl
 var _frow: HBoxContainer = _make_tr_row("photo_fastmove_hints", 112.0, "Fast Move")
 var _hf: Control = _scene.instantiate()
 _hf.name = "hint_fast_move"
 _hf.set("_input_action", "photo_fast_move")
 _frow.add_child(_hf)
 _layer.add_child(_frow)
 # Zoom : wheel
 var _zrow: HBoxContainer = _make_tr_row("photo_zoom_hints", 160.0, "Zoom")
 var _hz: Control = _scene.instantiate()
 _hz.name = "hint_wheel_zoom"
 _hz.set("_input_action", "photo_wheel_zoom")
 _zrow.add_child(_hz)
 _layer.add_child(_zrow)
 # Hide UI : B (temporary HUD toggle; enhancement switch must be on)
 var _brow: HBoxContainer = _make_tr_row("photo_hideui_hint", 256.0, "Hide UI")
 var _hb: Control = _scene.instantiate()
 _hb.name = "hint_hide_ui"
 _hb.set("_input_action", "photo_toggle_hud")
 _brow.add_child(_hb)
 _layer.add_child(_brow)
 _photo_exp_hints = _erow
 _photo_exp_key_nodes = [_hd, _hu]
 _photo_zoom_key_node = _hz
 call_deferred("_apply_topright_key_text")
 if ! translation_changed.is_connected(_apply_topright_key_text): translation_changed.connect(_apply_topright_key_text)
 if ! input_changed.is_connected(_apply_topright_key_text): input_changed.connect(_apply_topright_key_text)

func _apply_topright_key_text() -> void:
 if _photo_exp_key_nodes.size() >= 2:
  _set_hint_glyph(_photo_exp_key_nodes[0], ";")
  _set_hint_glyph(_photo_exp_key_nodes[1], "'")
 if _photo_zoom_key_node != null and is_instance_valid(_photo_zoom_key_node):
  _set_hint_glyph(_photo_zoom_key_node, "↕")

func _photo_aspect_list() -> Array:
 var _l: Array = []
 for _a in _photo_aspects:
  if _is_valid_aspect(_a) and _a not in _l:
   _l.append(_a)
 if config.render_aspect not in _l:
  _l.append(config.render_aspect)
 _l.sort_custom(_aspect_less)
 return _l
func _aspect_less(_a, _b) -> bool:
 return _aspect_of(_a) < _aspect_of(_b)
func _update_photo_aspect_hint() -> void:
 if _photo_aspect_hint_label != null and is_instance_valid(_photo_aspect_hint_label):
  _photo_aspect_hint_label.text = "Aspect  " + config.render_aspect
func _photo_enter() -> void:
 _photo_hud_manual_hidden = false
 _photo_hud_force_visible = false
 if _game_aspects:
  _photo_aspect_restore = ""
 else:
  _photo_aspect_restore = config.render_aspect
 _photo_aspect_active = _photo_aspect_list()
 _photo_aspect_idx = _photo_aspect_active.find(config.render_aspect)
 if _photo_aspect_idx < 0:
  _photo_aspect_idx = 0
 _update_photo_aspect_hint()
func _photo_leave() -> void:
 _photo_hud_manual_hidden = false
 _photo_hud_force_visible = false
 var _pl: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _pl == null and nia != null and is_instance_valid(nia): _pl = nia.get_node_or_null("%photo_mode_layer")
 if _pl != null: (_pl as CanvasLayer).hide()
 if ! _game_aspects and _photo_aspect_restore != "" and config.render_aspect != _photo_aspect_restore:
  config.render_aspect = _photo_aspect_restore
  _apply_render_mode()
 _photo_aspect_restore = ""
 _update_photo_aspect_hint()
func _photo_idle_reset() -> void:
 if nia == null or ! is_instance_valid(nia): return
 if ! nia.is_freecam: return
 var _fcn: Node = nia.get_node_or_null("%freecam")
 if _fcn != null and _fcn.has_method("_handle_hint_idle"):
  _fcn.call("_handle_hint_idle")

func _toggle_photo_hud() -> void:
 if nia == null or ! is_instance_valid(nia) or ! nia.is_freecam: return
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null: _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _cl: CanvasLayer = _layer as CanvasLayer
 if _cl == null: return
 if _cl.visible:
  _photo_hud_manual_hidden = true
  _cl.hide()
 else:
  _photo_hud_manual_hidden = false
  _photo_hud_force_visible = true
  _cl.show()
  _photo_idle_reset()
func _fit_screen_filters() -> void:
 var _w: float = 480.0 * _get_render_aspect()
 var _sx: float = (_w + 16.0) / 200.0
 for _n in [%post_blur.get_parent(), %post_dither.get_parent()]:
  _n.scale = Vector2(_sx, 2.44)
  _n.position = Vector2(-8.0 + 99.688 * _sx, 240.0)
func _adjust_window_size():
 if ! OS.has_feature("web"):
  var _w: int = 1280
  var _h: int = maxi(240, roundi(_w / _get_render_aspect()))
  get_viewport().get_window().size = Vector2i(_w, _h)
signal config_updated
func apply_config():
 _apply_render_mode()
 config.active_wallpaper = clamp(config.active_wallpaper, 0, len(all_wallpaper) - 1)
 AudioServer.set_bus_volume_linear(0, config.audio_master_volume)
 AudioServer.set_bus_volume_linear(2, config.audio_snd_volume)
 AudioServer.set_bus_volume_linear(3, config.audio_mus_volume)
 AudioServer.set_bus_volume_linear(4, config.audio_amb_volume)
 AudioServer.set_bus_volume_linear(6, config.audio_step_volume)
 match config.language:
  1: TranslationServer.set_locale("ja")
  2: TranslationServer.set_locale("de")
  3: TranslationServer.set_locale("ru")
  _: TranslationServer.set_locale("en")
 match config.antialiasing:
  true: if get_viewport().msaa_3d != Viewport.MSAA_2X:
   get_viewport().msaa_3d = Viewport.MSAA_2X
   if game.find("menu_view"): game.find("menu_view").msaa_3d = Viewport.MSAA_2X
  _: if get_viewport().msaa_3d != Viewport.MSAA_DISABLED:
   get_viewport().msaa_3d = Viewport.MSAA_DISABLED
   if game.find("menu_view"): game.find("menu_view").msaa_3d = Viewport.MSAA_DISABLED
 match config.vsync:
  true:
   Engine.max_fps = 0
   DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_ENABLED)
  _:
   Engine.max_fps = config.max_framerate
   DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
 match config.fullscreen:
  true:
   if DisplayServer.window_get_mode() != 4 and DisplayServer.window_get_mode() == 0 or DisplayServer.window_get_mode() == 2:
    _no_render_fix()
    DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_EXCLUSIVE_FULLSCREEN)
  _:
   if DisplayServer.window_get_mode() == 4:
    _no_render_fix()
    DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED)
    get_window().set_min_size(Vector2i(320, 240))
    _adjust_window_size()
 config.current_screen = DisplayServer.window_get_current_screen()
 if %post_blur.visible != config.screen_filter:
  %post_blur.visible = config.screen_filter
  %post_dither.visible = true
  _no_render_fix()
 for _prop in config.get_script().get_script_property_list(): _temp_config.set_value("setting", _prop.name, config.get(_prop.name))
 _temp_config.save("user://config.ini")
 config_updated.emit()
 _ensure_photo_hud()
 if is_debug: print_debug("a change has been made to nophenias configuration.")
func unlock_random_wallpaper():
 var _test = range(len(all_wallpaper))
 _test.shuffle()
 for _a in _test:
  if _a in config.unlocked_wallpaper:
   continue
  config.unlocked_wallpaper.append(_a)
  game.new_mail += 1
  break
var _is_end: bool = false
func change_stage(_stage: String = ""):
 if transing: return
 if ! _stage:
  change_stage_rand()
  return
 trans_id = randi_range(0, 8)
 _is_end = true if _stage == "stage_end" else false
 await trans(true)
 await RenderingServer.frame_post_draw
 if ! ResourceLoader.exists(_stage): _stage = "res://stage/%s.tscn" %_stage
 get_tree().unload_current_scene()
 var _error = get_tree().change_scene_to_file(_stage)
 if _error: change_stage("stage_title")
 await get_tree().tree_changed
 await get_tree().process_frame
 trans(false)
 show_location()
 _ensure_photo_hud()
 if is_instance_valid(active_stage):
  if ! active_stage.is_static:
   audio.play_snd(preload ("res://audio/sfx/door_shut.ogg"), -1.0, 0.2)
var _location_tween: Tween
var _temp_stage_name: String
func show_location():
 if active_stage:
  if active_stage.stage_name and ! active_stage.is_static:
   if active_stage.stage_name == _temp_stage_name: return
   %location.scale.x = 0.6
   if config.language in [1]: %location.scale.x = 0.8
   _temp_stage_name = active_stage.stage_name
   %location.show()
   var _stage_name: String = tr(active_stage.stage_name).replace(" ", "_").to_lower()
   if active_stage.anomaly_occurring:
    _stage_name = "???"
   for _child_name in %location.get_children():
    _child_name.text = "[shake rate=8.0]%s" %_stage_name
    _child_name.add_theme_color_override("font_outline_color", _child_name.get_theme_color("font_outline_color").inverted())
    _child_name.add_theme_color_override("font_shadow_color", _child_name.get_theme_color("font_shadow_color").inverted())
    _child_name.add_theme_color_override("default_color", _child_name.get_theme_color("default_color").inverted())
    %location_gradient.texture.gradient.colors[0] = %location_gradient.texture.gradient.colors[0].inverted()
   _location_tween = tween(_location_tween)
   _location_tween.tween_property(%location, "modulate:a", 1.0, 0.6)
   await _location_tween.tween_property(%location, "modulate:a", 0.0, 2.0).set_delay(5.0).finished
   %location.hide()
   return
 %location.hide()
var _damaging: bool = false
func damage_her():
 if _damaging: return
 get_window().request_attention()
 config.outlived += 1
 config.has_killed_her = true
 loadres("mat_player").next_pass.albedo_color = Color("80131cff")
 if is_instance_valid(nia):
  nia.get_node("%view").fov = 30
  nia.vignette(true)
  nia._head.set_blend_shape_value(7, 1.0)
 _damaging = true
 game.rumble(0, randf_range(0.4, 0.8), randf_range(0.4, 0.8), 0.2)
 %damage_visual.show()
 %damage_visual_overlay.show()
 audio.play_snd(loadres("damage"), -1.0, 0.7)
 audio.play_snd(loadres("nia_damage"), -1.0, 0.1)
 create_tween().tween_property(%damage_visual_overlay, "modulate:a", 0.5, 0.2).from(0)
 await create_tween().tween_property(%damage_visual, "scale:y", 2.8, 0.15).from(0).finished
 create_tween().tween_property(%damage_visual, "scale:y", 0.0, 0.01).set_trans(Tween.TRANS_CIRC)
 await create_tween().tween_property(%damage_visual_overlay, "modulate:a", 0.0, 0.8).set_trans(Tween.TRANS_CIRC).finished
 %damage_visual_overlay.hide()
 await get_tree().create_timer(1.0).timeout
 _damaging = false
func pos_around_player() -> Vector3:
 if is_instance_valid(nia):
  var _temp_nia = nia
  if nia.is_freecam: _temp_nia.get_node("%freecam")
  var _angle = randf_range(0.0, TAU)
  var _distance = randf_range(20.0, 30.0)
  var _rand_x = _distance * cos(_angle)
  var _rand_y = _temp_nia.global_position.y + randf_range(-2.0, 2.0)
  var _rand_z = _distance * sin(_angle)
  var _offset = Vector3(_rand_x, _rand_y, _rand_z)
  return _temp_nia.global_position + _offset
 return Vector3.ZERO
var _dream_attempt: int = 0
const _max_dream_attempt: int = 128
func change_stage_rand():
 _traverse_random.shuffle()
 to_entrance = 0
 for _n in _traverse_random:
  var _dream = ResourceUID.get_id_path(ResourceUID.text_to_id(_n)).get_file().get_basename()
  if _dream not in config.visited:
   change_stage(_dream)
   return
 config.last_visited = "stage_end"
 _dream_attempt = 0
 change_stage("stage_title")
 get_window().request_attention()
func loadres(_res: String):
 if $resource_preloader.has_resource(_res): return $resource_preloader.get_resource(_res)
func validate_folder(_folder): if ! DirAccess.open("user://%s/" %_folder): DirAccess.make_dir_absolute("user://%s/" %_folder)
func screenshot(_lq: bool = false):
 if is_instance_valid(active_stage):
  if active_stage.anomaly_occurring: return
 steam_api.triggerScreenshot()
 var _pl: Node = null
 if nia != null and is_instance_valid(nia): _pl = nia.get_node_or_null("%photo_mode_layer")
 if _pl == null: _pl = get_tree().root.find_child("photo_mode_layer", true, false)
 var _pl_was: bool = _pl != null and is_instance_valid(_pl) and (_pl as CanvasLayer).visible
 if _pl_was:
  _photo_shot_busy = true
  (_pl as CanvasLayer).hide()
  await RenderingServer.frame_post_draw
  await RenderingServer.frame_post_draw
 var _view = get_viewport().get_texture().get_image()
 validate_folder("gallery")
 var _temp_name: String = "dream"
 if active_stage.stage_name:
  _temp_name = active_stage.stage_name
 var _name: String = "%s_%s.png" %[tr(_temp_name).to_lower().replace(" ", "_"), int(Time.get_unix_time_from_system())]
 var _filename: String = "user://gallery/%s" %_name
 if OS.has_feature("web"):
  if _lq: JavaScriptBridge.download_buffer(_view.save_jpg_to_buffer(randf_range(0.35, 0.4)), _name)
  else: JavaScriptBridge.download_buffer(_view.save_png_to_buffer(), _name)
 else:
  if _lq: _view.save_jpg(_filename, randf_range(0.35, 0.4))
  else: _view.save_png(_filename)
 var _sfx = loadres("screenshot_lq") if _lq else loadres("screenshot")
 audio.play_snd(_sfx, -1.0, 0.5)
 for _temp in 5: await RenderingServer.frame_post_draw
 if _pl_was and _pl != null and is_instance_valid(_pl):
  (_pl as CanvasLayer).show()
 _photo_shot_busy = false
 _photo_idle_reset()
var _screenshot_thread: Thread
func view_screenshots():
 _screenshot_thread = Thread.new()
 _screenshot_thread.start(view_screenshots_thread)
func view_screenshots_thread():
 OS.shell_open(ProjectSettings.globalize_path("user://gallery/"))
 OS.shell_open("steam://open/screenshots/3979330")
func find(_id):
 if get_tree().get_nodes_in_group(_id).size() > 0: return (get_tree().get_nodes_in_group(_id)[0])
 else: return null
func findall(_id) -> Array:
 if get_tree().get_nodes_in_group(_id).size() > 0: return (get_tree().get_nodes_in_group(_id))
 else: return []
func findall_type(_type):
 if is_instance_valid(get_tree().current_scene):
  return get_tree().current_scene.find_children("*", _type)
 return []
var _game_closing: bool = false
signal translation_changed
signal focus_changed
signal input_changed
var is_using_gamepad: bool = false
func _notification(_a: int) -> void:
 match _a:
  NOTIFICATION_WM_CLOSE_REQUEST: close_game()
  NOTIFICATION_TRANSLATION_CHANGED: translation_changed.emit()
  NOTIFICATION_APPLICATION_FOCUS_IN: focus_changed.emit()
func mouse_position(): return get_viewport().get_mouse_position().clamp(Vector2.ZERO, get_viewport().get_visible_rect().size)
func tween(_tween: Tween, _create_tween: bool = true):
 if _tween: if _tween.is_running: _tween.kill()
 if _create_tween:
  _tween = create_tween()
  return _tween
func ran_array(_array: Array, _index_only: bool = false):
 if _index_only: return randi_range(0, len(_array) - 1)
 if _array: return _array[randi_range(0, len(_array) - 1)]
func _marry_mio(): return false

func _process(delta: float) -> void:
 if _start_stage != "":
  _start_stage_wait += delta
  if _start_stage_wait > 1.5 and ! transing and get_tree().current_scene != null:
   var _ss: String = _start_stage
   _start_stage = ""
   _start_stage_clear()
   change_stage(_ss)
 if _overlay_rect_ids.size() > 0:
  var _ovs: Vector2 = get_viewport().get_visible_rect().size
  if _ovs.x > 0.0:
   for _oi in _overlay_rect_ids:
    var _on: Node = instance_from_id(_oi)
    if _on != null and _on is ColorRect and (_on as ColorRect).size != _ovs: (_on as ColorRect).size = _ovs
 _overlay_scan_t += delta
 if _overlay_scan_t >= 0.2:
  _overlay_scan_t = 0.0
  _fit_overlay_rects()
 if nia == null or ! is_instance_valid(nia): return
 var _ot: Node3D = nia.get_node_or_null("%nia_outline_trans")
 if _ot != null and _ot.visible:
  var _vw: Camera3D = _ot.get_parent() as Camera3D
  if _vw != null:
   var _od: float = absf(_ot.position.z)
   var _oh: float = 2.0 * _od * tan(deg_to_rad(_vw.fov * 0.5)) * 1.08
   var _ow: float = _oh * _get_render_aspect()
   _ot.scale = Vector3(maxf(1.0, _ow), maxf(1.0, _oh), 1.0)
 _update_exposure()
 var _isfc: bool = nia.is_freecam
 if _camera_enhance:
  if _isfc and ! _photo_was_freecam: _photo_enter()
  elif ! _isfc and _photo_was_freecam: _photo_leave()
 _photo_was_freecam = _isfc
 if ! _isfc:
  if _camera_enhance and _game_aspects:
   if InputMap.has_action("photo_aspect_prev") and Input.is_action_just_pressed("photo_aspect_prev"):
    _cycle_aspect(-1)
   if InputMap.has_action("photo_aspect_next") and Input.is_action_just_pressed("photo_aspect_next"):
    _cycle_aspect(1)
  return
 if ! _camera_enhance:
  return
 if InputMap.has_action("photo_toggle_hud") and Input.is_action_just_pressed("photo_toggle_hud"):
  _toggle_photo_hud()
 if InputMap.has_action("photo_aspect_prev") and Input.is_action_just_pressed("photo_aspect_prev"):
  _cycle_aspect(-1)
 if InputMap.has_action("photo_aspect_next") and Input.is_action_just_pressed("photo_aspect_next"):
  _cycle_aspect(1)
 if InputMap.has_action("photo_exposure_down") and Input.is_action_just_pressed("photo_exposure_down"):
  _bump_exposure(-1)
 if InputMap.has_action("photo_exposure_up") and Input.is_action_just_pressed("photo_exposure_up"):
  _bump_exposure(1)
 var _fc: Node3D = nia.get_node_or_null("%freecam")
 if _fc == null: return
 _update_focal_display(_fc)
 _align_photo_hint_rows()
 _align_right_hint_rows()
 var _dir: float = 0.0
 if Input.is_key_pressed(KEY_Z): _dir += 1.0
 if Input.is_key_pressed(KEY_C): _dir -= 1.0
 if _dir != 0.0:
  var _spd: float = 45.0 if Input.is_key_pressed(KEY_SHIFT) else 90.0
  _fc.rotate_object_local(Vector3(0.0, 0.0, 1.0), deg_to_rad(_dir * _spd * delta))
  _photo_idle_reset()
 if Input.is_key_pressed(KEY_X):
  _photo_zero_roll(_fc)
  _photo_idle_reset()
 if Input.is_action_just_pressed("reset_freecam"):
  _photo_idle_reset()
 if Input.is_key_pressed(KEY_SHIFT) and ! _photo_shot_busy:
  _photo_idle_reset()
 if is_instance_valid(_photo_level_node):
  _photo_level_node.queue_redraw()
func _on_tree_node_added(_n: Node) -> void:
 if (_photo_grid or _photo_level) and _n.name == "photo_mode_layer":
  _ensure_photo_hud()
 if _n is ColorRect:
  call_deferred("_fit_one_overlay", _n)

func _fit_one_overlay(_cr: Node) -> void:
 if _cr == null or ! is_instance_valid(_cr): return
 var _c: ColorRect = _cr as ColorRect
 if _c == null: return
 if ! (_c.get_parent() is CanvasLayer): return
 var _vs: Vector2 = get_viewport().get_visible_rect().size
 if _vs.x <= 0.0: return
 var _iid: int = _c.get_instance_id()
 if _iid in _overlay_rect_ids or (absf(_c.size.x - 640.0) < 0.6 and absf(_c.size.y - 480.0) < 0.6):
  if _iid not in _overlay_rect_ids: _overlay_rect_ids.append(_iid)
  if _c.size != _vs: _c.size = _vs

func _fit_overlay_rects() -> void:
 var _keep: Array = []
 for _iid in _overlay_rect_ids:
  if instance_from_id(_iid) != null: _keep.append(_iid)
 _overlay_rect_ids = _keep
 var _vs: Vector2 = get_viewport().get_visible_rect().size
 if _vs.x <= 0.0: return
 for _n in get_tree().root.find_children("*", "ColorRect", true, false):
  if _n is ColorRect:
   _fit_one_overlay(_n)
 _fit_trans_circular()

func _fit_trans_circular() -> void:
 var _tc: CanvasItem = get_node_or_null("%trans_circular") as CanvasItem
 if _tc == null: return
 var _m: ShaderMaterial = _tc.material as ShaderMaterial
 if _m == null: return
 var _vs: Vector2 = get_viewport().get_visible_rect().size
 if _vs.x <= 0.0: return
 var _cw = _m.get_shader_parameter("screen_width")
 if _cw == null or absf(float(_cw) - _vs.x) > 0.01:
  _m.set_shader_parameter("screen_width", _vs.x)
  _m.set_shader_parameter("screen_height", _vs.y)

func _trans_circular_max() -> float:
 _fit_trans_circular()
 var _ratio: float = 16.0 / 9.0
 var _tc: CanvasItem = get_node_or_null("%trans_circular") as CanvasItem
 if _tc != null:
  var _m: ShaderMaterial = _tc.material as ShaderMaterial
  if _m != null:
   var _sw = _m.get_shader_parameter("screen_width")
   var _sh = _m.get_shader_parameter("screen_height")
   if _sw != null and _sh != null and float(_sh) > 0.0:
    _ratio = float(_sw) / float(_sh)
 var _d: float = sqrt(0.25 * _ratio * _ratio + 0.25)
 return maxf(1.1, _d + 0.06)

func _center_photo_viewfinder() -> void:
 var _layer: Node = get_tree().root.find_child("photo_mode_layer", true, false)
 if _layer == null and nia != null:
  _layer = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _vf: TextureRect = _layer.get_node_or_null("viewfinder") as TextureRect
 if _vf == null: return
 if _vf.stretch_mode != TextureRect.STRETCH_KEEP_CENTERED:
  _vf.stretch_mode = TextureRect.STRETCH_KEEP_CENTERED

func _align_photo_hint_rows() -> void:
 if ! is_instance_valid(_photo_roll_hints) and ! is_instance_valid(_photo_aspect_hints): return
 if nia == null or ! is_instance_valid(nia): return
 var _layer: Node = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _orig: Node = _layer.get_node_or_null("v_box_container/control_hint_smile_howl")
 if _orig == null: return
 var _src: Array = _orig.get_children()
 if _src.size() < 2: return
 var _s0: Control = _src[0] as Control
 var _s1: Control = _src[1] as Control
 if _s0 == null or _s1 == null: return
 var _w0: float = _s0.custom_minimum_size.x
 var _w1: float = _s1.custom_minimum_size.x
 if _w0 <= 0.0: _w0 = _s0.size.x
 if _w1 <= 0.0: _w1 = _s1.size.x
 if _w0 <= 0.0 or _w1 <= 0.0: return
 var _lk: Control = _s1.get_node_or_null("%hint_key_info") as Control
 if _lk == null: return
 var _lx: float = _lk.position.x
 for _row in [_layer.get_node_or_null("v_box_container/h_box_container"), _photo_roll_hints, _photo_aspect_hints]:
  if _row == null or ! is_instance_valid(_row): continue
  var _rc: Array = _row.get_children()
  if _rc.size() < 2: continue
  for _i in 2:
   var _c: Control = _rc[_i] as Control
   if _c == null: continue
   var _tw: float = _w0 if _i == 0 else _w1
   if absf(_c.custom_minimum_size.x - _tw) > 0.25: _c.custom_minimum_size.x = _tw
   var _pv: Control = _c.get_node_or_null("%hint_preview") as Control
   if _pv != null and absf(_pv.custom_minimum_size.x - _tw) > 0.25: _pv.custom_minimum_size.x = _tw
   if _i == 1:
    var _ki: Control = _c.get_node_or_null("%hint_key_info") as Control
    if _ki != null and absf(_ki.position.x - _lx) > 0.25: _ki.position.x = _lx

func _align_right_hint_rows() -> void:
 if nia == null or ! is_instance_valid(nia): return
 var _layer: Node = nia.get_node_or_null("%photo_mode_layer")
 if _layer == null: return
 var _rows: Array = []
 var _lasts: Array = []
 var _pvs: Array = []
 var _pads: Array = []
 for _rn in ["photo_exposure_hints", "photo_slowmove_hints", "photo_fastmove_hints", "photo_zoom_hints", "photo_reset_camera_hint", "photo_hideui_hint"]:
  var _r: Control = _layer.get_node_or_null(_rn) as Control
  if _r == null: continue
  var _last: Control = null
  for _k in _r.get_children():
   if _k is Control and (_k as Control).get_node_or_null("%hint_preview") != null:
    _last = _k
  if _last == null: return
  var _pv: Control = _last.get_node_or_null("%hint_preview") as Control
  if _pv.get_global_rect().size.x < 5.0: return
  var _pad: Control = _r.get_node_or_null("row_pad") as Control
  if _pad == null:
   _pad = Control.new()
   _pad.name = "row_pad"
   _pad.mouse_filter = Control.MOUSE_FILTER_IGNORE
   _r.add_child(_pad)
  _rows.append(_r)
  _lasts.append(_last)
  _pvs.append(_pv)
  _pads.append(_pad)
 if _rows.size() < 2: return
 var _vs: float = get_viewport().get_visible_rect().size.x
 var _lmar: float = 13.1
 var _orig_row: Node = _layer.get_node_or_null("v_box_container/control_hint_smile_howl")
 if _orig_row != null and _orig_row.get_child_count() > 0:
  var _m0: Control = _orig_row.get_child(0) as Control
  if _m0 != null:
   var _mpv: Control = _m0.get_node_or_null("%hint_preview") as Control
   if _mpv != null and _mpv.get_global_rect().size.x > 5.0:
    _lmar = _mpv.get_global_rect().position.x
 var _sh: Array = []
 var _mx: float = 0.0
 for _i in _rows.size():
  var _c: Control = _lasts[_i] as Control
  var _pv2: Control = _pvs[_i] as Control
  var _sv: float = _c.get_global_rect().end.x - _pv2.get_global_rect().end.x
  if _sv < 0.0: _sv = 0.0
  _sh.append(_sv)
  if _sv > _mx: _mx = _sv
 if _mx <= 0.0: return
 var _or: float = _mx + 4.0 - _lmar
 for _i in _rows.size():
  var _r2: Control = _rows[_i] as Control
  if absf(_r2.offset_right - _or) > 0.15:
   _r2.offset_right = _or
  var _p: Control = _pads[_i] as Control
  var _want: float = round(_mx - float(_sh[_i]))
  if absf(_p.custom_minimum_size.x - _want) > 0.15:
   _p.custom_minimum_size.x = _want
