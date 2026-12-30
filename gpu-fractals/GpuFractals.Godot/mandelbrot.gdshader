 shader_type canvas_item;

 #include "complex.gdshaderinc"

 const int MAX_ITERS = 255;
 const fp128 ESCAPE_MAG_SQUARED = FP128_FROM_FLOAT(4.0);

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

 // Computes whether the given complex point is bounded for the Mandelbrot set.
 // A negative value indicates the value is bounded, otherwise the iteration
 // index is returned
 int mandelbrot(Complex c) {
 	Complex z = COMPLEX_ZERO;

 	for(int i = 0; i < MAX_ITERS; ++i) {
 		 z = complex_plus(complex_mul(z, z), c);

 		  if(fp128_compare(complex_square_mag(z), ESCAPE_MAG_SQUARED) > 0) {
 		 	return i;
 		  }
 	}

 	return -1;
 }

 int get_sign(int i) {
 	return signs[i] ? -1 : 1;
 }

 void fragment() {
	fp128 x0_f = fp128(i128(get_sign(0), x0));
	fp128 y0_f = fp128(i128(get_sign(1), y0));
	fp128 x1_f = fp128(i128(get_sign(2), x1));
	fp128 y1_f = fp128(i128(get_sign(3), y1));

	//// Note: UV goes from top left (0, 0) to bottom right (1, 1), which
	//// matches the convention from the bounds that (x0, y0) is the top-left
	//// corner and (x1, y1) is the bottom-right corner.
	fp128 real = fp128_add(x0_f, fp128_mul(fp128_sub(x1_f, x0_f), fp128_from_float(UV.x)));
	fp128 imag = fp128_add(y0_f, fp128_mul(fp128_sub(y1_f, y0_f), fp128_from_float(UV.y)));
	Complex c = Complex(real, imag);

	int i = mandelbrot(c);

	// TODO: why does it crash?
	if (i < 0) {
		COLOR = vec4(0, 0, 0, 1);
	}
	else {
		float percent = float(i) / float(MAX_ITERS);
		//float percent = 1.0;
		COLOR = vec4(percent, percent / 2.0, percent / 4.0, 1);
	}
 }
