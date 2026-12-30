#ifndef BIG_COMPLEX_SHADERINC
#define BIG_COMPLEX_SHADERINC

#include "fixed_point.gdshaderinc"

struct big_complex {
	fp64 real;
	fp64 imag;
};

const big_complex COMPLEX_ZERO = big_complex(fp64(i64(1, uvec2(0, 0))), fp64(i64(1, uvec2(0, 0))));

big_complex complex_mul(big_complex a, big_complex b) {
	return big_complex(
		fp64_sub(fp64_mul(a.real, b.real), fp64_mul(a.imag, b.imag)),
		fp64_add(fp64_mul(a.real, b.imag), fp64_mul(a.imag, b.real))
	);
}

fp64 complex_square_mag(big_complex z) {
	return fp64_add(fp64_mul(z.real, z.real), fp64_mul(z.imag, z.imag));
}

big_complex complex_plus(big_complex a, big_complex b) {
	return big_complex(fp64_add(a.real, b.real), fp64_add(a.imag, b.imag));
}

#endif
