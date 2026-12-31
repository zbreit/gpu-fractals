#ifndef COMPLEX_FP_SHADERINC
#define COMPLEX_FP_SHADERINC

#include "fixed_point.gdshaderinc"

struct complex_fp {
	fp64 real;
	fp64 imag;
};

const complex_fp COMPLEX_ZERO = complex_fp(fp64(i64(1, uvec2(0, 0))), fp64(i64(1, uvec2(0, 0))));

complex_fp complex_fp_mul(complex_fp a, complex_fp b) {
	return complex_fp(
		fp64_sub(fp64_mul(a.real, b.real), fp64_mul(a.imag, b.imag)),
		fp64_add(fp64_mul(a.real, b.imag), fp64_mul(a.imag, b.real))
	);
}

fp64 complex_fp_square_mag(complex_fp z) {
	return fp64_add(fp64_mul(z.real, z.real), fp64_mul(z.imag, z.imag));
}

complex_fp complex_fp_plus(complex_fp a, complex_fp b) {
	return complex_fp(fp64_add(a.real, b.real), fp64_add(a.imag, b.imag));
}

#endif
