 shader_type canvas_item;

 #include "big_complex.gdshaderinc"

group_uniforms draw_settings;
instance uniform int max_fractal_iters = 20;
instance uniform float escape_magnitude_squared = 4.0;

 group_uniforms fractal_bounds;

 // Takes the form (x0, y0, x1, y1), where x0, y0 is the top left
 // of the bounds and (x1, y1) is the bottom-right of the bounds.
 // +x points right and +y points up, matching math conventions for
 // the mandelbrot set.
 instance uniform uvec2 x0;
 instance uniform uvec2 x1;
 instance uniform uvec2 y0;
 instance uniform uvec2 y1;
 instance uniform bvec4 signs;

 // Computes whether the given complex point is bounded for the Mandelbrot set.
 // A negative value indicates the value is bounded, otherwise the iteration
 // index is returned
 int mandelbrot(big_complex c) {
 	big_complex z = COMPLEX_ZERO;
	fp64 escape_mag_squared = FP64_FROM_FLOAT(escape_magnitude_squared);
 	for(int i = 0; i < max_fractal_iters; ++i) {
 		 z = complex_plus(complex_mul(z, z), c);
		
 		  if(fp64_compare(complex_square_mag(z), escape_mag_squared) > 0) {
 		 	return i;
 		  }
 	}

 	return -1;
 }

 int get_sign(int i) {
 	return signs[i] ? -1 : 1;
 }

 void fragment() {
	fp64 x0_f = fp64(i64(get_sign(0), x0));
	fp64 y0_f = fp64(i64(get_sign(1), y0));
	fp64 x1_f = fp64(i64(get_sign(2), x1));
	fp64 y1_f = fp64(i64(get_sign(3), y1));

	//// Note: UV goes from top left (0, 0) to bottom right (1, 1), which
	//// matches the convention from the bounds that (x0, y0) is the top-left
	//// corner and (x1, y1) is the bottom-right corner.
	fp64 real = fp64_add(x0_f, fp64_mul(fp64_sub(x1_f, x0_f), fp64_from_float(UV.x)));
	fp64 imag = fp64_add(y0_f, fp64_mul(fp64_sub(y1_f, y0_f), fp64_from_float(UV.y)));
	big_complex c = big_complex(real, imag);

	int i = mandelbrot(c);

	// TODO: why does it crash?
	if (i < 0) {
		COLOR = vec4(0, 0, 0, 1);
	}
	else {
		float percent = float(i) / float(max_fractal_iters);
		//float percent = 1.0;
		COLOR = vec4(percent, percent / 2.0, percent / 4.0, 1);
	}
 }
