#ifndef COMPLEX_FLOAT_SHADERINC
#define COMPLEX_FLOAT_SHADERINC

struct complex_float {
	float real;
	float imag;
};

complex_float complex_float_mul(complex_float a, complex_float b) {
	return complex_float(
		a.real * b.real - a.imag * b.imag,
		a.real * b.imag + a.imag * b.real
	);
}

float complex_float_square_mag(complex_float z) {
	return z.real * z.real + z.imag * z.imag;
}

complex_float complex_float_plus(complex_float a, complex_float b) {
	return complex_float(a.real + b.real, a.imag + b.imag);
}

#endif
