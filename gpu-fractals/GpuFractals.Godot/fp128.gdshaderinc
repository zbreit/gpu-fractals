#ifndef FP128_SHADERINC
#define FP128_SHADERINC

#include "i128.gdshaderinc"

#define FP128_FROM_FLOAT(f) \
	fp128(i128( \
		int(f >= 0.0 ? 1 : -1), \
		uvec4(uint(round(f * SCALING_FACTOR)) >> WORD_BITS, uint(round(f * SCALING_FACTOR)), 0, 0) \
	))

struct fp128 {
	i128 num;
};

/// <summary>
/// Whole number bits
/// </summary>
const uint WHOLE_BITS = 8U;
/// <summary>
/// Decimal bits.
/// </summary>
const uint DECIMAL_BITS = 120U;

const float SCALING_FACTOR = float(1U << DECIMAL_BITS);

const uint WORD_BITS = BITS_PER_NUM;

fp128 fp128_from_uint(uint i)
{
	return fp128(i128_lshift(i128_from_uint(i), DECIMAL_BITS));
}

fp128 fp128_from_uint(int i)
{
	return fp128(i128_lshift(i128_from_int(i), DECIMAL_BITS));
}

fp128 fp128_from_float(float f)
{
	return FP128_FROM_FLOAT(f);
}

fp128 fp128_add(fp128 left, fp128 right)
{
	return fp128(i128_add(left.num, right.num));
}

fp128 fp128_sub(fp128 left, fp128 right)
{
	return fp128(i128_sub(left.num, right.num));
}

fp128 fp128_mul(fp128 left, fp128 right)
{
	i128 carry;
	i128 product = i128_mul_with_carry(left.num, right.num, carry);
	i128 hi = i128_lshift(carry, WHOLE_BITS);
	i128 lo = i128_rshift(product, DECIMAL_BITS);
	return fp128(i128_or(hi, lo));
}

fp128 fp128_negate(fp128 val)
{
	return fp128(i128_negate(val.num));
}

int fp128_compare(fp128 left, fp128 right)
{
	return i128_compare(left.num, right.num);
}

#endif
