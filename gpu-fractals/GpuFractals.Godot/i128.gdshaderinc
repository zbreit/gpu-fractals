#ifndef I128_SHADERINC
#define I128_SHADERINC

const int LENGTH = 4;
const uint BITS_PER_NUM = 32U;
const uint HALF_WORD_BITS = 64U;

struct i128 {
	/// <summary>
	/// Sign of the number, either +/- 1.
	/// </summary>
	int sign;
	/// <summary>
	/// The internal numbers, stored from most-to-least significant.
	/// The ordering of the numbers was chosen for enhanced readability
	/// (i.e., so [0, 0, 0xDEAD, 0xBEEF] == 0xDEADBEEF).
	/// Stored as uint32 values to match the shader, which is limited to 32 bits.
	/// </summary>
	uvec4 nums;
};

// Private Helpers

i128 _i128_add_same_sign(i128 left, i128 right) {
	i128 result;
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

i128 _i128_sub_same_sign(i128 left, i128 right) {
	i128 result;
	result.sign = left.sign;

	// At this point, we know that the signs match and
	// magnitude(this) >= magnitude(right). We can safely subtract.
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
	return x >> 16u;
}

uint _uint_lo(uint x)
{
	return ((1U << 16u) - 1u) & x;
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

 	uint result = s1 << 16u | s0;
 	carry = s3 << 16u | s2;

 	return result;
 }

i128 i128_from_uint(uint num) {
	return i128(1, uvec4(0u, 0u, 0u, num));
}

i128 i128_from_int(int num) {
	return i128(num >= 0 ? 1 : -1, uvec4(0u, 0u, 0u, abs(num)));
}

int i128_compare_magnitude(i128 left, i128 right)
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

int i128_compare(i128 left, i128 right)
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

i128 i128_negate(i128 num)
{
	return i128(-num.sign, num.nums);
}

i128 i128_add(i128 left, i128 right)
{
	int signDiff = left.sign - right.sign;
	if (signDiff > 0) {
		return _i128_sub_same_sign(left, i128_negate(right));
	}

	if (signDiff < 0) {
		return _i128_sub_same_sign(right, i128_negate(left));
	}

	return _i128_add_same_sign(left, right);
}

i128 i128_sub(i128 left, i128 right)
{
	int signDiff = left.sign - right.sign;
	if (signDiff < 0 || signDiff > 0)
	{
		return _i128_add_same_sign(left, i128_negate(right));
	}

	// Subtracting away a larger magnitude number, so we have to flip the
	// direction of subtraction.
	if (i128_compare_magnitude(left, right) < 0)
	{
		i128 result = _i128_sub_same_sign(right, left);
		result.sign = -result.sign;
		return result;
	}

	return _i128_sub_same_sign(left, right);
}

i128 i128_mul(i128 left, i128 right)
{
	i128 result = i128(left.sign * right.sign, uvec4(0, 0, 0, 0));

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
i128 i128_rshift(i128 val, uint shift)
{
	int wholeShifts = int(shift / BITS_PER_NUM);
	uint partialShifts = shift % BITS_PER_NUM;

	i128 result;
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
i128 i128_lshift(i128 val, uint shift)
{
	int wholeShifts = int(shift / BITS_PER_NUM);
	uint partialShifts = shift % BITS_PER_NUM;

	i128 result;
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

//i128 i128_and(i128 left, i128 right)
//{
//	i128 result;
//	result.sign = left.sign;
//
//	for (int i = 0; i < LENGTH; i++)
//	{
//		result.nums[i] = left.nums[i] & right.nums[i];
//	}
//
//	return result;
//}
//
i128 i128_or(i128 left, i128 right)
{
	i128 result;
	result.sign = left.sign;

	for (int i = 0; i < LENGTH; i++)
	{
		result.nums[i] = left.nums[i] | right.nums[i];
	}

	return result;
}

i128 _i128_hi(i128 x)
{
	return i128_rshift(x, HALF_WORD_BITS);
}

i128 _i128_lo(i128 x)
{
	return i128_rshift(i128_lshift(x, HALF_WORD_BITS), HALF_WORD_BITS);
}

i128 i128_mul_with_carry(i128 l, i128 r, out i128 carry)
{
 	i128 s0, s1, s2, s3;

 	i128 x = i128_mul(_i128_lo(l), _i128_lo(r));
 	s0 = _i128_lo(x);

 	x = i128_add(i128_mul(_i128_hi(l), _i128_lo(r)), _i128_hi(x));
 	s1 = _i128_lo(x);
 	s2 = _i128_hi(x);

 	x = i128_add(s1, i128_mul(_i128_lo(l), _i128_hi(r)));
 	s1 = _i128_lo(x);

 	x = i128_add(i128_add(s2, i128_mul(_i128_hi(l), _i128_hi(r))), _i128_hi(x));
 	s2 = _i128_lo(x);
 	s3 = _i128_hi(x);

 	i128 result = i128_or(i128_lshift(s1, HALF_WORD_BITS), s0);
 	carry = i128_or(i128_lshift(s3, HALF_WORD_BITS), s2);

 	return result;
 }

#endif
