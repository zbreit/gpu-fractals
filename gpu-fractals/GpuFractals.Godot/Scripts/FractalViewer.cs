using Godot;
using GpuFractals.Core;
using System;

namespace GpuFractals;

// public class GraphBounds
// {
// 	public FixedPoint8_120 x0;
// 	public FixedPoint8_120 x1;
// 	public FixedPoint8_120 y0;
// 	public FixedPoint8_120 y1;

// 	public static GraphBounds FromCanvasItem(CanvasItem canvasItem)
// 	{
// 		(Vector4I)canvasItem.GetInstanceShaderParameter(BOUNDS_X0);
// 	}

// 	public static void UpdateGraph(CanvasItem canvasItem)
// 	{
// 		(Vector4I)canvasItem.GetInstanceShaderParameter(BOUNDS_X0);
// 	}

// 	public static FixedPoint8_120 NumFromShaderParam(Variant val)
// 	{
// 		return
// 	}

// 	public const string BOUNDS_X0 = "x0";
// 	public const string BOUNDS_X1 = "x1";
// 	public const string BOUNDS_Y0 = "y0";
// 	public const string BOUNDS_Y1 = "y0";
// 	public const string SIGNS = "SIGNS";
// }

public partial class FractalViewer : TextureRect
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// Init the fractal bounds from the designer
		_initBounds = (Vector4I)GetInstanceShaderParameter("fractal_bounds");
		_currentBounds = _initBounds;

		GetTree().Root.SizeChanged += OnResize;

		// Call OnResize manually once, to adjust the bounds
		OnResize();
	}

	public override void _Input(InputEvent @event)
	{
		switch (@event)
		{
			case InputEventKey e when e.IsReleased() && (e.Keycode == Key.R || e.Keycode == Key.Escape):
				// Reset keypress (need to resize the bounds in case the window has changed since startup)
				_currentBounds = _initBounds;
				OnResize();
				break;
			case InputEventMouseButton e when e.ButtonIndex == MouseButton.Left && e.IsPressed() && !_isDragging:
				// Drag start
				_isDragging = true;
				_dragStartPoint = e.Position;
				_dragStartBounds = _currentBounds;
				break;
			case InputEventMouseButton e when e.ButtonIndex == MouseButton.Left && e.IsReleased():
				// Drag end
				_isDragging = false;
				break;
			case InputEventMouseMotion e when _isDragging:
				// Handle drag motion
				var distance = e.Position - _dragStartPoint;
				var w = _dragStartBounds[2] - _dragStartBounds[0];
				var h = _dragStartBounds[3] - _dragStartBounds[1];
				var x0 = _dragStartBounds[0] - w * distance.X / _windowRect.Size.X;
				var y0 = _dragStartBounds[1] - h * distance.Y / _windowRect.Size.Y;
				SetBounds(new Vector4(x0, y0, x0 + w, y0 + h));
				break;
			case InputEventMouseButton e when e.Pressed:

				// Handle zoom event
				var mousePoint = e.Position;
				float zoom;

				switch (e.ButtonIndex)
				{
					case MouseButton.WheelUp:
						zoom = 1.1f;
						break;
					case MouseButton.WheelDown:
						zoom = 0.9f;
						break;
					default:
						return;
				}
				;

				var x = MapRange(mousePoint.X, _windowRect.Position.X, _windowRect.Size.X, _currentBounds[0], _currentBounds[2] - _currentBounds[0]);
				var y = MapRange(mousePoint.Y, _windowRect.Position.Y, _windowRect.Size.Y, _currentBounds[1], _currentBounds[3] - _currentBounds[1]);
				var newBounds = ZoomTo(_currentBounds, new Vector2(x, y), zoom);
				SetBounds(newBounds);
				break;
		}
	}

	private static Vector4 MatchAspectRatio(Vector4 bounds, float aspectRatio)
	{
		var h = bounds[3] - bounds[1];
		var w = bounds[2] - bounds[0];
		var oldRatio = Math.Abs(w / h);

		// Width > height
		if (aspectRatio > 1)
		{
			var W = w / oldRatio * aspectRatio;
			var x0 = bounds[0] + (w - W) / 2;
			var x1 = x0 + W;
			return new Vector4(
				x0,
				bounds[1],
				x1,
				bounds[3]
			);
		}

		var H = h * oldRatio / aspectRatio;
		var y0 = bounds[1] + (h - H) / 2;
		var y1 = y0 + H;
		return new Vector4(
			bounds[0],
			y0,
			bounds[2],
			y1
		);
	}

	private void OnResize()
	{
		_windowRect = GetViewportRect();
		var aspectRatio = _windowRect.Size.X / _windowRect.Size.Y;
		GD.Print($"Updating bounds {_currentBounds} to aspect ratio {aspectRatio}");
		var newBounds = MatchAspectRatio(_currentBounds, aspectRatio);
		SetBounds(newBounds);
	}

	private void SetBounds(Vector4 newBounds)
	{
		_currentBounds = newBounds;
		SetInstanceShaderParameter("fractal_bounds", _currentBounds);
		GD.Print($"New bounds {_currentBounds}");
	}

	private static float MapRange(float x, float x0, float w0, float x1, float w1)
	{
		return (x - x0) / w0 * w1 + x1;
	}


	/// Zooms to a given point by the specified zoom amount. Maintains the relative position
	/// of the supplied point in the viewport.
	///
	/// The equations here were derived as follows (for a single dimension):
	/// [codeblock]
	/// |--------.--------------------------------|
	/// X     x  m               x+w              X+W
	/// [/codeblock]
	///
	/// X, W are the original x/width values [br]
	/// x, w are the new x/width values [br]
	/// m is the zoom point [br]
	/// z is the zoom factor [br]
	/// p is m's percent in the viewport (see below for the calculation) [br]
	///
	/// We know m, X, W, and z. We can compute p directly. So we are solving for
	/// x and w using the equations below. [br]
	/// 1. p = (m - X) / W  <-- Percent in original viewport from [0, 1] [br]
	/// 2. m = X + p * W    <-- m is p% in the original viewport [br]
	/// 3. m = x + p * w    <-- m is also p% in the new viewport [br]
	/// 4. z = W / w        <-- The zoom factor scales the input range to the output range [br]
	///
	/// You can solve the system of equations via substitution for x and w, and you get the equations below.
	/// bounds = (x0, y0, x1, y1), where (x0, y0) is the top-left corner and (x1, y1) is the bottom-right
	/// corner.
	private static Vector4 ZoomTo(Vector4 bounds, Vector2 point, float zoom)
	{
		var X = bounds[0];
		var Y = bounds[1];
		var W = bounds[2] - bounds[0];
		var H = bounds[3] - bounds[1];

		var x0 = X + (point[0] - X) * (1 - 1 / zoom);
		var y0 = Y + (point[1] - Y) * (1 - 1 / zoom);
		var x1 = x0 + W / zoom;
		var y1 = y0 + H / zoom;

		return new Vector4(x0, y0, x1, y1);
	}

	private Rect2 _windowRect;
	private Vector4 _currentBounds;
	private Vector4 _initBounds;
	private bool _isDragging;
	private Vector2 _dragStartPoint;
	private Vector4 _dragStartBounds;
}
