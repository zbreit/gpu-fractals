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

i64 _i64_add_same_sign(i64 left, i64 right) {
	i64 result;
	result.sign = left.sign;

	uint carry = 0u;
	for (int i = LENGTH - 1; i >= 0; i--)
	{
		uint sum = left.nums[i] + right.nums[i] + carry;
		carry = (sum < left.nums[i] || sum < right.nums[i]) ? 1u : 0u;
		result.nums[i] = sum;
	}

	return result;
}

// Precondition: sign(left) == sign(right) and abs(left) >= abs(right)
i64 _i64_sub_same_sign_unsafe(i64 left, i64 right) {
	i64 result;
	result.sign = left.sign;

	uint borrow = 0u;
	for (int i = LENGTH - 1; i >= 0; i--)
	{
		uint diff = left.nums[i] - borrow - right.nums[i];

		// We have to borrow from the next digit if our diff is ever larger than
		// the current minuend.
		borrow = (diff > left.nums[i]) ? 1u : 0u;
		result.nums[i] = diff;
	}

	return result;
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

int i64_compare_magnitude(i64 left, i64 right)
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

i64 _i64_sub_same_sign(i64 left, i64 right) {
	// Subtracting away a larger magnitude number, so we have to flip the
	// direction of subtraction.
	if (i64_compare_magnitude(left, right) < 0)
	{
		i64 result = _i64_sub_same_sign_unsafe(right, left);
		result.sign = -result.sign;
		return result;
	}

	return _i64_sub_same_sign_unsafe(left, right);
}

int i64_compare(i64 left, i64 right)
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

i64 i64_negate(i64 num)
{
	return i64(-num.sign, num.nums);
}

i64 i64_add(i64 left, i64 right)
{
	int signDiff = left.sign - right.sign;
	if (signDiff > 0) {
		return _i64_sub_same_sign(left, i64_negate(right));
	}

	if (signDiff < 0) {
		return _i64_sub_same_sign(right, i64_negate(left));
	}

	return _i64_add_same_sign(left, right);
}

i64 i64_sub(i64 left, i64 right)
{
	int signDiff = left.sign - right.sign;
	if (signDiff < 0 || signDiff > 0)
	{
		return _i64_add_same_sign(left, i64_negate(right));
	}

	return _i64_sub_same_sign(left, right);
}

i64 i64_mul(i64 left, i64 right)
{
	i64 result = i64(left.sign * right.sign, uvec2(0, 0));

	for (int rDigit = LENGTH - 1; rDigit >= 0; rDigit--)
	{
		uint carry = 0u;
		for (int lDigit = LENGTH - 1; lDigit + rDigit - LENGTH + 1 >= 0; lDigit--)
		{
			uint new_carry;
			uint prod = uint_mul_with_carry(left.nums[lDigit], right.nums[rDigit], new_carry);

			int destDigit = rDigit + lDigit - LENGTH + 1;
			uint old = result.nums[destDigit];
			result.nums[destDigit] += prod + carry;

			// Handle any overflow while performing the addition of the partial products.
			while (destDigit > 0 && old > result.nums[destDigit])
			{
				destDigit--;
				old = result.nums[destDigit];
				result.nums[destDigit] += 1U;
			}

			carry = new_carry;
		}
	}

	return result;
}

/// <summary>
/// Right-shifts the number, preserving the sign.
/// </summary>
i64 i64_rshift(i64 val, uint shift)
{
	int wholeShifts = int(shift / BITS_PER_NUM);
	uint partialShifts = shift % BITS_PER_NUM;

	i64 result;
	result.sign = val.sign;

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
			result.nums[i] = 0U;
		}
		else
		{
			int src = i - wholeShifts;
			uint lo = val.nums[src] >> partialShifts;
			result.nums[i] = carry | lo;

			carry = (val.nums[src] << carryShifts) & carryMask;
		}
	}

	return result;
}

/// <summary>
/// Left-shifts the number, preserving the sign.
/// </summary>
i64 i64_lshift(i64 val, uint shift)
{
	int wholeShifts = int(shift / BITS_PER_NUM);
	uint partialShifts = shift % BITS_PER_NUM;

	i64 result;
	result.sign = val.sign;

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
			result.nums[i] = 0U;
		}
		else
		{
			int src = i + wholeShifts;
			uint hi = val.nums[src] << partialShifts;
			result.nums[i] = hi | carry;

			carry = (val.nums[src] >> carryShifts) & carryMask;
		}
	}

	return result;
}

i64 i64_or(i64 left, i64 right)
{
	i64 result;
	result.sign = left.sign;

	for (int i = 0; i < LENGTH; i++)
	{
		result.nums[i] = left.nums[i] | right.nums[i];
	}

	return result;
}

i64 i64_and(i64 left, i64 right)
{
	i64 result;
	result.sign = left.sign;

	for (int i = 0; i < LENGTH; i++)
	{
		result.nums[i] = left.nums[i] & right.nums[i];
	}

	return result;
}

i64 _i64_hi(i64 x)
{
	return i64_rshift(x, HALF_WORD_BITS);
}

i64 _i64_lo(i64 x)
{
	return i64_and(x, i64(1, uvec2(0U, 0xFFFFFFFFU)));
}

i64 i64_mul_with_carry(i64 l, i64 r, out i64 carry)
{
 	i64 s0, s1, s2, s3;
	
	i64 lo_l = _i64_lo(l);
	i64 lo_r = _i64_lo(r);
	i64 hi_l = _i64_hi(l);
	i64 hi_r = _i64_hi(r);

 	i64 x = i64_mul(lo_l, lo_r);
 	s0 = _i64_lo(x);

 	x = i64_add(i64_mul(hi_l, lo_r), _i64_hi(x));
 	s1 = _i64_lo(x);
 	s2 = _i64_hi(x);

 	x = i64_add(s1, i64_mul(lo_l, hi_r));
 	s1 = _i64_lo(x);

 	x = i64_add(i64_add(s2, i64_mul(hi_l, hi_r)), _i64_hi(x));
 	s2 = _i64_lo(x);
 	s3 = _i64_hi(x);

 	i64 result = i64_or(i64_lshift(s1, HALF_WORD_BITS), s0);
 	carry = i64_or(i64_lshift(s3, HALF_WORD_BITS), s2);

 	return result;
 }

#endif
