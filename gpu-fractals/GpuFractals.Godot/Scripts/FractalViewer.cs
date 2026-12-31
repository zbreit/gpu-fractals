using Godot;
using GpuFractals.Core;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace GpuFractals;

public class GraphBounds
{
	public FixedPoint8_56 x0;
	public FixedPoint8_56 x1;
	public FixedPoint8_56 y0;
	public FixedPoint8_56 y1;


	public static int GetSign(byte signFlags, int i)
	{
		int val = (signFlags >> i) & 1;

		return val == 1 ? -1 : 1;
	}

	// Godot passes uvec2's in Vector2I, so we have to bitwise reinterpret the values.
	public static ImmutableArray<uint> ToArray(Vector2I vec)
	{
		return [
			Unsafe.As<int, uint>(ref vec.X),
			Unsafe.As<int, uint>(ref vec.Y)
		];
	}

	// Godot passes uvec2's in Vector2I, so we have to bitwise reinterpret the values.
	public static Vector2I ToVector(ImmutableArray<uint> arr)
	{
		Vector2I result = new();

		for (int i = 0; i < arr.Length; i++)
		{
			uint val = arr[i];
			int converted = Unsafe.As<uint, int>(ref val);
			result[i] = converted;
		}

		return result;
	}

	public uint GetSigns()
	{
		static uint signToBit(int sign)
		{
			return sign < 0 ? 1U : 0;
		}

		return
			(signToBit(x0.Num.Sign) << 0) |
			(signToBit(y0.Num.Sign) << 1) |
			(signToBit(x1.Num.Sign) << 2) |
			(signToBit(y1.Num.Sign) << 3);
	}


	public static GraphBounds FromCanvasItem(CanvasItem canvasItem)
	{
		var signs = (byte)canvasItem.GetInstanceShaderParameter("signs");
		var x0Param = (Vector2I)canvasItem.GetInstanceShaderParameter("x0");
		var y0Param = (Vector2I)canvasItem.GetInstanceShaderParameter("y0");
		var x1Param = (Vector2I)canvasItem.GetInstanceShaderParameter("x1");
		var y1Param = (Vector2I)canvasItem.GetInstanceShaderParameter("y1");

		return new GraphBounds()
		{
			x0 = new FixedPoint8_56(new BigInt64(GetSign(signs, 0), ToArray(x0Param))),
			y0 = new FixedPoint8_56(new BigInt64(GetSign(signs, 1), ToArray(y0Param))),
			x1 = new FixedPoint8_56(new BigInt64(GetSign(signs, 2), ToArray(x1Param))),
			y1 = new FixedPoint8_56(new BigInt64(GetSign(signs, 3), ToArray(y1Param))),
		};
	}

	public void UpdateGraph(CanvasItem canvasItem)
	{
		canvasItem.SetInstanceShaderParameter("signs", GetSigns());
		canvasItem.SetInstanceShaderParameter("x0", ToVector(x0.Num.Nums));
		canvasItem.SetInstanceShaderParameter("y0", ToVector(y0.Num.Nums));
		canvasItem.SetInstanceShaderParameter("x1", ToVector(x1.Num.Nums));
		canvasItem.SetInstanceShaderParameter("y1", ToVector(y1.Num.Nums));
	}

	public override string ToString()
	{
		return $"({x0}, {y0}) -> ({x1}, {y1})";
	}
}

public partial class FractalViewer : TextureRect
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// Init the fractal bounds from the designer
		_initBounds = GraphBounds.FromCanvasItem(this);
		_currentBounds = _initBounds;

		GetTree().Root.SizeChanged += OnResize;

		_mouseCoordsLabel = GetChild<Label>(0);

		// Call OnResize manually once, to adjust the bounds
		OnResize();
	}

	public override void _Input(InputEvent @event)
	{

		if (@event is InputEventMouseMotion motionEvent)
		{
			// Have to divide by the window width because the width likely
			// exceeds the maximum size of a fixed point number (255).
			var mouseX = new FixedPoint8_56(motionEvent.Position.X / _windowRect.Size.X);
			var windowX = new FixedPoint8_56(_windowRect.Position.X);
			var windowW = new FixedPoint8_56(1);
			var mouseY = new FixedPoint8_56(motionEvent.Position.Y / _windowRect.Size.Y);
			var windowY = new FixedPoint8_56(_windowRect.Position.Y);
			var windowH = new FixedPoint8_56(1);
			_currX = MapRange(mouseX, windowX, windowW, _currentBounds.x0, _currentBounds.x1 - _currentBounds.x0);
			_currY = MapRange(mouseY, windowY, windowH, _currentBounds.y0, _currentBounds.y1 - _currentBounds.y0);
			_mouseCoordsLabel.Text = $"({_currX}, {_currY}i)";
		}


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
				var w = _dragStartBounds.x1 - _dragStartBounds.x0;
				var h = _dragStartBounds.y1 - _dragStartBounds.y0;
				var x0 = _dragStartBounds.x0 - w * new FixedPoint8_56(distance.X / _windowRect.Size.X);
				var y0 = _dragStartBounds.y0 - h * new FixedPoint8_56(distance.Y / _windowRect.Size.Y);
				SetBounds(new GraphBounds()
				{
					x0 = x0,
					y0 = y0,
					x1 = x0 + w,
					y1 = y0 + h
				});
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

				try
				{
					var newBounds = ZoomTo(_currentBounds, _currX, _currY, zoom);
					SetBounds(newBounds);
				}
				catch (OverflowException)
				{
					GD.Print("Overflow attempt!");
				}
				break;
		}
	}

	private static GraphBounds MatchAspectRatio(GraphBounds bounds, float aspectRatio)
	{
		var h = bounds.y1 - bounds.y0;
		var w = bounds.x1 - bounds.x0;
		var oldRatio = (w / h).Abs();

		// Width > height
		if (aspectRatio > 1)
		{
			var W = w / oldRatio * new FixedPoint8_56(aspectRatio);
			var x0 = bounds.x0 + (w - W) / new FixedPoint8_56(2);
			var x1 = x0 + W;
			return new GraphBounds()
			{
				x0 = x0,
				y0 = bounds.y0,
				x1 = x1,
				y1 = bounds.y1
			};
		}

		var H = h * oldRatio / new FixedPoint8_56(aspectRatio);
		var y0 = bounds.y0 + (h - H) / new FixedPoint8_56(2);
		var y1 = y0 + H;
		return new GraphBounds()
		{
			x0 = bounds.x0,
			y0 = y0,
			x1 = bounds.x1,
			y1 = y1
		};
	}

	private void OnResize()
	{
		_windowRect = GetViewportRect();
		var aspectRatio = _windowRect.Size.X / _windowRect.Size.Y;
		var newBounds = MatchAspectRatio(_currentBounds, aspectRatio);
		SetBounds(newBounds);
	}

	private void SetBounds(GraphBounds newBounds)
	{
		_currentBounds = newBounds;
		_currentBounds.UpdateGraph(this);

		// NOCOMMIT
		List<FixedPoint8_56> vals = [_currentBounds.x0, _currentBounds.x1, _currentBounds.y0, _currentBounds.y1];
		foreach (var val in vals)
		{
			decimal error = decimal.Abs(val.ToDecimal() - (decimal)val.ToFloat());
			if (error > (decimal)1e-3)
			{
				GD.Print($"Error of {error}");
			}
		}
	}

	private static FixedPoint8_56 MapRange(FixedPoint8_56 x, FixedPoint8_56 x0, FixedPoint8_56 w0, FixedPoint8_56 x1, FixedPoint8_56 w1)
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
	private static GraphBounds ZoomTo(GraphBounds bounds, FixedPoint8_56 px, FixedPoint8_56 py, float zoom)
	{
		var X = bounds.x0;
		var Y = bounds.y0;
		var W = bounds.x1 - bounds.x0;
		var H = bounds.y1 - bounds.y0;
		var zoomFp = new FixedPoint8_56(zoom);
		var zoom2 = new FixedPoint8_56(1 - 1 / zoom);

		var x0 = X + (px - X) * zoom2;
		var y0 = Y + (py - Y) * zoom2;
		var x1 = x0 + W / zoomFp;
		var y1 = y0 + H / zoomFp;

		return new GraphBounds() { x0 = x0, y0 = y0, x1 = x1, y1 = y1 };
	}

	private Rect2 _windowRect;
	private GraphBounds _currentBounds;
	private GraphBounds _initBounds;
	private bool _isDragging;
	private Vector2 _dragStartPoint;
	private GraphBounds _dragStartBounds;
	private Label _mouseCoordsLabel;
	private FixedPoint8_56 _currX;
	private FixedPoint8_56 _currY;
}
