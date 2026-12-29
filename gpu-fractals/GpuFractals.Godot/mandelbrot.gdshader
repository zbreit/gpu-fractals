shader_type canvas_item;

const int MAX_ITERS = 255;
const float ESCAPE_MAG_SQUARED = 4.0;

group_uniforms fractal_bounds;

// Takes the form (x0, y0, x1, y1), where x0, y0 is the top left
// of the bounds and (x1, y1) is the bottom-right of the bounds.
// +x points right and +y points up, matching math conventions for
// the mandelbrot set.
instance uniform uvec4 x0;
instance uniform uvec4 x1;
instance uniform uvec4 y0;
instance uniform uvec4 y1;
instance uniform bvec4 signs;

struct Complex {
	float real;
	float imag;
};

Complex mul(Complex a, Complex b) {
	return Complex(
		a.real * b.real - a.imag * b.imag,
		a.real * b.imag + a.imag * b.real
	);
}

float square_mag(Complex z) {
	return z.real * z.real + z.imag * z.imag;
}

Complex plus(Complex a, Complex b) {
	return Complex(a.real + b.real, a.imag + b.imag);
}

// Computes whether the given complex point is bounded for the Mandelbrot set.
// A negative value indicates the value is bounded, otherwise the iteration
// index is returned
int mandelbrot(Complex c) {
	Complex z = Complex(0.0, 0.0);

	for(int i = 0; i < MAX_ITERS; ++i) {
		z = plus(mul(z, z), c);

		if(square_mag(z) > ESCAPE_MAG_SQUARED) {
			return i;
		}
	}

	return -1;
}

void fragment() {
	// Note: UV goes from top left (0, 0) to bottom right (1, 1), which
	// matches the convention from the bounds that (x0, y0) is the top-left
	// corner and (x1, y1) is the bottom-right corner.
	// Complex c = Complex(x0 + (x1 - x0) * UV.x, y0 + (y1 - y0) * UV.y);

	// int i = mandelbrot(c);

	// if (i < 0) {
	// 	COLOR = vec4(0, 0, 0, 1);
	// }
	// else {
	// 	float percent = float(i) / float(MAX_ITERS);
	// 	//float percent = 1.0;
	// 	COLOR = vec4(percent, percent / 2.0, percent / 4.0, 1);
	// }
}
