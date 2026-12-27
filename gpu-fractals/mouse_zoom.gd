extends TextureRect

var window_rect: Rect2
var current_bounds: Vector4
var init_bounds: Vector4
var is_dragging: bool = false
var drag_start_point: Vector2
var drag_start_bounds: Vector4

## Updates the bounds to match the aspect ratio, growing the bounds in the longer dimension
## and keeping the subject centered.
func adjust_bounds_to_match_aspect_ratio(bounds: Vector4, aspect_ratio: float) -> Vector4:
	var h = (bounds[3] - bounds[1])
	var w = (bounds[2] - bounds[0])
	var old_ratio = w / h

	# Width > height
	if aspect_ratio > 1:
		var W = w / old_ratio * aspect_ratio
		var x0 = bounds[0] + (w - W) / 2
		var x1 = x0 + W
		return Vector4(
			x0,
			bounds[1],
			x1,
			bounds[3]
		)

	var H = h * old_ratio / aspect_ratio
	var y0 = bounds[1] + (h - H) / 2
	var y1 = y0 + H
	return Vector4(
		bounds[0],
		y0,
		bounds[2],
		y1
	)

func set_bounds(new_bounds: Vector4):
	current_bounds = new_bounds
	set_instance_shader_parameter("mandelbrot_bounds", current_bounds)
	print("New bounds %v" % [current_bounds])


func on_resize():
	window_rect = get_viewport_rect()
	var aspect_ratio = window_rect.size.x / window_rect.size.y
	print("Updating bounds %v to %f" % [current_bounds, aspect_ratio])
	var new_bounds = adjust_bounds_to_match_aspect_ratio(current_bounds, aspect_ratio)
	print("New bounds %v" % [current_bounds])
	set_bounds(new_bounds)

func _ready():
	# Init Mandelbrot bounds from the designer
	current_bounds = get_instance_shader_parameter("mandelbrot_bounds")

	get_tree().get_root().size_changed.connect(on_resize)

	# Call on_resize manually once, to adjust the bounds
	on_resize()

	# Update initial bounds only after adjusting the bounds through on_resize.
	init_bounds = current_bounds

func _input(event):
	if event is InputEventKey and event.is_released():
		if event.keycode == KEY_R or event.keycode == KEY_ESCAPE:
			current_bounds = init_bounds
			set_instance_shader_parameter("mandelbrot_bounds", current_bounds)
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		# Handle drag start/end events
		if event.is_released():
			is_dragging = false
		elif event.is_pressed() and not is_dragging:
			is_dragging = true
			drag_start_point = event.position
			drag_start_bounds = current_bounds
	elif event is InputEventMouseMotion and is_dragging:
		# Handle drag motion
		var distance = event.position - drag_start_point
		var w = drag_start_bounds[2] - drag_start_bounds[0]
		var h = drag_start_bounds[3] - drag_start_bounds[1]
		var x0 = drag_start_bounds[0] - w * distance.x / window_rect.size.x
		var y0 = drag_start_bounds[1] - h * distance.y / window_rect.size.y
		set_bounds(Vector4(x0, y0, x0 + w, y0 + h))
	elif event is InputEventMouseButton and event.pressed:
		# Handle zoom event
		var mouse_point = event.position
		var zoom

		match event.button_index:
			MOUSE_BUTTON_WHEEL_UP:
				zoom = 1.1
			MOUSE_BUTTON_WHEEL_DOWN:
				zoom = 0.9
			_:
				return

		var x = map_range(mouse_point.x, window_rect.position.x, window_rect.size.x, current_bounds[0], current_bounds[2] - current_bounds[0])
		var y = map_range(mouse_point.y, window_rect.position.y, window_rect.size.y, current_bounds[1], current_bounds[3] - current_bounds[1])
		var new_bounds = zoom_to(current_bounds, Vector2(x, y), zoom)
		set_bounds(new_bounds)

func map_range(x: float, x0: float, w0: float, x1: float, w1: float) -> float:
	return (x - x0) / w0 * w1 + x1

## Zooms to a given point by the specified zoom amount. Maintains the relative position
## of the supplied point in the viewport.
##
## The equations here were derived as follows (for a single dimension):
## [codeblock]
## |--------.--------------------------------|
## X     x  m               x+w              X+W
## [/codeblock]
##
## X, W are the original x/width values [br]
## x, w are the new x/width values [br]
## m is the zoom point [br]
## z is the zoom factor [br]
## p is m's percent in the viewport (see below for the calculation) [br]
##
## We know m, X, W, and z. We can compute p directly. So we are solving for
## x and w using the equations below. [br]
## 1. p = (m - X) / W  <-- Percent in original viewport from [0, 1] [br]
## 2. m = X + p * W    <-- m is p% in the original viewport [br]
## 3. m = x + p * w    <-- m is also p% in the new viewport [br]
## 4. z = W / w        <-- The zoom factor scales the input range to the output range [br]
##
## You can solve the system of equations via substitution for x and w, and you get the equations below.
## bounds = (x0, y0, x1, y1), where (x0, y0) is the top-left corner and (x1, y1) is the bottom-right
## corner.
func zoom_to(bounds: Vector4, point: Vector2, zoom: float) -> Vector4:
	var X = bounds[0]
	var Y = bounds[1]
	var W = bounds[2] - bounds[0]
	var H = bounds[3] - bounds[1]

	var x0 = X + (point[0] - X) * (1 - 1 / zoom)
	var y0 = Y + (point[1] - Y) * (1 - 1 / zoom)
	var x1 = x0 + W / zoom
	var y1 = y0 + H / zoom

	return Vector4(x0, y0, x1, y1)
