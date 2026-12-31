#ifndef FIXED_POINT_SHADERINC
#define FIXED_POINT_SHADERINC

#include "big_int.gdshaderinc"

#define fp64 i64

#define FP64_FROM_FLOAT(f) \
	fp64( \
		int(f >= 0.0 ? 1 : -1), \
		uvec2(uint(round(f * SCALING_FACTOR / WORD_SCALE)), uint(round(f * SCALING_FACTOR))) \
	)

/// <summary>
/// Whole number bits
/// </summary>
const uint WHOLE_BITS = 8U;
/// <summary>
/// Decimal bits.
/// </summary>
const uint DECIMAL_BITS = 56U;

const float SCALING_FACTOR = 72057594037927936.0; // 1 << DECIMAL_BITS = 1 << 56
const float WORD_SCALE = 4294967296.0; // 1 << sizeof(uint) = 1 << 32

fp64 fp64_from_float(float f)
{
	return FP64_FROM_FLOAT(f);
}

fp64 fp64_add(fp64 left, fp64 right)
{
	return i64_add(left, right);
}

fp64 fp64_sub(fp64 left, fp64 right)
{
	return i64_sub(left, right);
}

fp64 fp64_mul(fp64 left, fp64 right)
{
	i64 carry;
	i64 product = i64_mul_with_carry(left, right, carry);
	i64 hi = i64_lshift(carry, WHOLE_BITS);
	i64 lo = i64_rshift(product, DECIMAL_BITS);
	return i64_or(hi, lo);
}

int fp64_compare(fp64 left, fp64 right)
{
	return i64_compare(left, right);
}

float fp64_to_float(fp64 val) {
	float hi = float(val.nums[0]);
	float lo = float(val.nums[1]);

	return ((hi * WORD_SCALE) + lo) / SCALING_FACTOR * float(val.sign);
}

#endif
