#ifndef BIG_INT_SHADERINC
#define BIG_INT_SHADERINC

const int LENGTH = 2;
const uint BITS_PER_NUM = 32U;
const uint HALF_WORD_BITS = 32U;
const uint UINT_HALF_WORD_BITS = 16U;

struct i64 {
	/// <summary>
	/// Sign of the number, either +/- 1.
	/// </summary>
	int sign;
	/// <summary>
	/// The internal numbers, stored from most-to-least significant.
	/// The ordering of the numbers was chosen for enhanced readability
	/// (i.e., so [0xDEAD, 0xBEEF] == 0xDEADBEEF).
	/// Stored as uint32 values to match the shader, whose max data size is 32 bits.
	/// </summary>
	uvec2 nums;
};

// Private Helpers

void _i64_add_same_sign(inout i64 left, i64 right) {
	uint carry = 0u;
	for (int i = LENGTH - 1; i >= 0; i--)
	{
		uint sum = left.nums[i] + right.nums[i] + carry;
		carry = (sum < left.nums[i] || sum < right.nums[i]) ? 1u : 0u;
		left.nums[i] = sum;
	}
}

// Precondition: sign(left) == sign(right) and abs(left) >= abs(right)
void _i64_sub_same_sign_unsafe(inout i64 left, i64 right) {
	uint borrow = 0u;
	for (int i = LENGTH - 1; i >= 0; i--)
	{
		uint diff = left.nums[i] - borrow - right.nums[i];

		// We have to borrow from the next digit if our diff is ever larger than
		// the current minuend.
		borrow = (diff > left.nums[i]) ? 1u : 0u;
		left.nums[i] = diff;
	}
}

uint _uint_hi(uint x)
{
	return x >> UINT_HALF_WORD_BITS;
}

uint _uint_lo(uint x)
{
	return ((1U << UINT_HALF_WORD_BITS) - 1u) & x;
}

// From https://stackoverflow.com/a/1815371
// Returns (result, carry)
 uint uint_mul_with_carry(uint l, uint r, out uint carry)
 {
 	uint s0, s1, s2, s3;

 	uint x =_uint_lo(l) * _uint_lo(r);
 	s0 = _uint_lo(x);

 	x = _uint_hi(l) * _uint_lo(r) + _uint_hi(x);
 	s1 = _uint_lo(x);
 	s2 = _uint_hi(x);

 	x = s1 + _uint_lo(l) * _uint_hi(r);
 	s1 =_uint_lo(x);

 	x = s2 + _uint_hi(l) * _uint_hi(r) + _uint_hi(x);
 	s2 = _uint_lo(x);
 	s3 = _uint_hi(x);

 	uint result = s1 << UINT_HALF_WORD_BITS | s0;
 	carry = s3 << UINT_HALF_WORD_BITS | s2;

 	return result;
}

int i64_compare_magnitude(inout i64 left, i64 right)
{
	for (int i = 0; i < LENGTH; i++)
	{
		if (left.nums[i] > right.nums[i]) {
			return 1;
		}

		if (left.nums[i] < right.nums[i]) {
			return -1;
		}
	}

	return 0;
}

void _i64_sub_same_sign(inout i64 left, i64 right) {
	// Subtracting away a larger magnitude number, so we have to flip the
	// direction of subtraction.
	if (i64_compare_magnitude(left, right) < 0)
	{
		_i64_sub_same_sign_unsafe(right, left);
		left.sign = -left.sign;
		return;
	}

	_i64_sub_same_sign_unsafe(left, right);
}

int i64_compare(inout i64 left, i64 right)
{
	bool isZero = true;
	for (int i = 0; i < LENGTH; i++)
	{
		if (left.nums[i] > right.nums[i]) {
			return left.sign == 1 ? 1 : -1;
		}

		if (left.nums[i] < right.nums[i]) {
			return right.sign == -1 ? 1 : -1;
		}

		if (left.nums[i] != 0u)
		{
			isZero = false;
		}
	}

	// At this point, all the numbers were the same. If zero, the signs can differ.
	// Otherwise, the signs can be compared.
	return isZero ? 0 : sign(left.sign - right.sign);
}

void i64_negate(inout i64 num)
{
	num.sign = -num.sign;
}

void i64_add(inout i64 left, i64 right)
{
	int signDiff = left.sign - right.sign;
	if (signDiff > 0) {
		// TODO: investigate if issues arise from negation in place.
		i64_negate(right);
		_i64_sub_same_sign(left, right);
		return;
	}

	if (signDiff < 0) {
		i64_negate(left);
		_i64_sub_same_sign(right, left);
		return;
	}

	_i64_add_same_sign(left, right);
}

void i64_sub(inout i64 left, i64 right)
{
	int signDiff = left.sign - right.sign;
	if (signDiff < 0 || signDiff > 0)
	{
		i64_negate(right);
		_i64_add_same_sign(left, right);
		return;
	}

	_i64_sub_same_sign(left, right);
}

void i64_mul(inout i64 left, i64 right)
{
	uvec2 partial_sums = uvec2(0, 0);

	for (int rDigit = LENGTH - 1; rDigit >= 0; rDigit--)
	{
		uint carry = 0u;
		for (int lDigit = LENGTH - 1; lDigit + rDigit - LENGTH + 1 >= 0; lDigit--)
		{
			uint new_carry;
			uint prod = uint_mul_with_carry(left.nums[lDigit], right.nums[rDigit], new_carry);

			int destDigit = rDigit + lDigit - LENGTH + 1;
			uint old = partial_sums[destDigit];
			partial_sums[destDigit] += prod + carry;

			// Handle any overflow while performing the addition of the partial products.
			while (destDigit > 0 && old > partial_sums[destDigit])
			{
				destDigit--;
				old = partial_sums[destDigit];
				partial_sums[destDigit] += 1U;
			}

			carry = new_carry;
		}
	}
	
	left.sign = left.sign * right.sign;
	left.nums = partial_sums;
}

/// <summary>
/// Right-shifts the number, preserving the sign.
/// </summary>
void i64_rshift(inout i64 val, uint shift)
{
	uvec2 result;
	int wholeShifts = int(shift / BITS_PER_NUM);
	uint partialShifts = shift % BITS_PER_NUM;

	// Use a shift of BITS_PER_NUM does not 0 out a number in C#. Instead,
	// it modulos the shift amount by BITS_PER_NUM - 1. To fix it, we add
	// a mask.
	uint carryShifts = BITS_PER_NUM - partialShifts;
	uint carryMask = ((1U << partialShifts) - 1U) << carryShifts;

	uint carry = 0U;
	for (int i = 0; i < LENGTH; i++)
	{
		if (i < wholeShifts)
		{
			result[i] = 0U;
		}
		else
		{
			int src = i - wholeShifts;
			uint lo = val.nums[src] >> partialShifts;
			result[i] = carry | lo;

			carry = (val.nums[src] << carryShifts) & carryMask;
		}
	}

	val.nums = result;
}

/// <summary>
/// Left-shifts the number, preserving the sign.
/// </summary>
void i64_lshift(inout i64 val, uint shift)
{
	int wholeShifts = int(shift / BITS_PER_NUM);
	uint partialShifts = shift % BITS_PER_NUM;

	uvec2 result;

	// Use a shift of BITS_PER_NUM does not 0 out a number in C#. Instead,
	// it modulos the shift amount by BITS_PER_NUM - 1. To fix it, we add
	// a mask.
	uint carryShifts = BITS_PER_NUM - partialShifts;
	uint carryMask = (1U << partialShifts) - 1U;

	uint carry = 0U;
	for (int i = LENGTH - 1; i >= 0; i--)
	{
		if (i + wholeShifts >= LENGTH)
		{
			result[i] = 0U;
		}
		else
		{
			int src = i + wholeShifts;
			uint hi = val.nums[src] << partialShifts;
			result[i] = hi | carry;

			carry = (val.nums[src] >> carryShifts) & carryMask;
		}
	}

	val.nums = result;
}

i64 i64_or(inout i64 left, i64 right)
{
	i64 result;
	result.sign = left.sign;

	for (int i = 0; i < LENGTH; i++)
	{
		result.nums[i] = left.nums[i] | right.nums[i];
	}

	return result;
}

void _i64_hi(inout i64 x)
{
	i64_rshift(x, HALF_WORD_BITS);
}

void _i64_lo(inout i64 x)
{
	i64_lshift(x, HALF_WORD_BITS);
	i64_rshift(x, HALF_WORD_BITS);
}

void i64_mul_with_carry(inout i64 l, i64 r, out i64 carry)
{
 	i64 s0, s1, s2, s3, lo_l, lo_r, hi_l, hi_r;
	
	lo_l = l;
	hi_l = l;
	lo_r = r;
	hi_r = r;
	
	_i64_lo(lo_l);
	_i64_lo(lo_r);
	_i64_hi(hi_l);
	_i64_hi(hi_r);

	i64 x = lo_l;
 	i64_mul(lo_l, lo_r);
 	s0 = x;
	_i64_lo(s0);

	s2 = x; // Using s1 as tmp for hi_x
	_i64_hi(x);
	x = hi_l;
	i64_mul(x, lo_r);
	i64_add(x, s1);
	s1 = x;
	s2 = x;
 	_i64_lo(s1);
 	_i64_hi(s2);

	s3 = lo_l; // tmp for lo(l) * hi(r)
	i64_mul(s3, hi_r);
 	i64_add(s1, s3);
 	_i64_lo(x);

	_i64_hi(x);
	i64_mul(hi_l, hi_r);
	i64_add(s2, hi_l);
	i64_add(x, s2);
	s2 = x;
	s3 = x;
 	_i64_lo(s2);
 	_i64_hi(s3);

	l = s1;
	i64_lshift(l, HALF_WORD_BITS);
	i64_or(l, s0);
	carry = s3;
	i64_lshift(carry, HALF_WORD_BITS);
 	i64_or(carry, s2);
 }

#endif
