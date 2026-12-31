#ifndef FIXED_POINT_SHADERINC
#define FIXED_POINT_SHADERINC

#include "big_int.gdshaderinc"

#define FP64_FROM_FLOAT(f) \
	fp64(i64( \
		int(f >= 0.0 ? 1 : -1), \
		uvec2(uint(round(f * SCALING_FACTOR / WORD_SCALE)), uint(round(f * SCALING_FACTOR))) \
	))

struct fp64 {
	i64 num;
};

/// <summary>
/// Whole number bits
/// </summary>
const uint WHOLE_BITS = 8U;
/// <summary>
/// Decimal bits.
/// </summary>
const uint DECIMAL_BITS = 56U;

const float SCALING_FACTOR = 72057594037927936.0; // 1 << 56
const float WORD_SCALE = 4294967296.0; // 1 << 32

const uint WORD_BITS = BITS_PER_NUM;

fp64 fp64_from_float(float f)
{
	return FP64_FROM_FLOAT(f);
}

fp64 fp64_add(fp64 left, fp64 right)
{
	i64_add(left.num, right.num);
	return fp64(left.num);
}

fp64 fp64_sub(fp64 left, fp64 right)
{
	i64_sub(left.num, right.num);
	return fp64(left.num);
}

fp64 fp64_mul(fp64 left, fp64 right)
{
	i64 carry;
	i64_mul_with_carry(left.num, right.num, carry);
	i64_lshift(carry, WHOLE_BITS); // hi
	i64_rshift(left.num, DECIMAL_BITS); // lo
	i64_or(left.num, carry);
	return fp64(left.num);
}

int fp64_compare(fp64 left, fp64 right)
{
	return i64_compare(left.num, right.num);
}

float fp64_to_float(fp64 val) {
	float hi = float(val.num.nums[0]);
	float lo = float(val.num.nums[1]);

	return ((hi * WORD_SCALE) + lo) / SCALING_FACTOR * float(val.num.sign);
}

#endif
