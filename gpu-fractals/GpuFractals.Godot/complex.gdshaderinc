#ifndef COMPLEX_SHADERINC
#define COMPLEX_SHADERINC

#include "fixed_point.gdshaderinc"

struct Complex {
	fp64 real;
	fp64 imag;
};

const Complex COMPLEX_ZERO = Complex(fp64(i64(1, uvec2(0, 0))), fp64(i64(1, uvec2(0, 0))));

Complex complex_mul(Complex a, Complex b) {
	return Complex(
		fp64_sub(fp64_mul(a.real, b.real), fp64_mul(a.imag, b.imag)),
		fp64_add(fp64_mul(a.real, b.imag), fp64_mul(a.imag, b.real))
	);
}

fp64 complex_square_mag(Complex z) {
	return fp64_add(fp64_mul(z.real, z.real), fp64_mul(z.imag, z.imag));
}

Complex complex_plus(Complex a, Complex b) {
	return Complex(fp64_add(a.real, b.real), fp64_add(a.imag, b.imag));
}

#endif
