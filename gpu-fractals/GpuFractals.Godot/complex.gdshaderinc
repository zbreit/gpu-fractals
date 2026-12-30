#ifndef COMPLEX_SHADERINC
#define COMPLEX_SHADERINC

#include "fp128.gdshaderinc"

struct Complex {
	fp128 real;
	fp128 imag;
};

const Complex COMPLEX_ZERO = Complex(fp128(i128(1, uvec4(0, 0, 0, 0))), fp128(i128(1, uvec4(0, 0, 0, 0))));

Complex mul(Complex a, Complex b) {
	return Complex(
		fp128_sub(fp128_mul(a.real, b.real), fp128_mul(a.imag, b.imag)),
		fp128_add(fp128_mul(a.real, b.imag), fp128_mul(a.imag, b.real))
	);
}

fp128 square_mag(Complex z) {
	return fp128_add(fp128_mul(z.real, z.real), fp128_mul(z.imag, z.imag));
}

Complex plus(Complex a, Complex b) {
	return Complex(fp128_add(a.real, b.real), fp128_add(a.imag, b.imag));
}

#endif
