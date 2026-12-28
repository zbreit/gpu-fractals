namespace GpuFractals.Tests;

[TestClass]
public sealed class BigInt128Tests
{
	private static readonly BigInt128 NegativeZero = new(-1, [0, 0, 0, 0]);

	[TestMethod]
	public void TestSmallNumComparisons()
	{
		// Positives
		Assert.IsGreaterThan(new BigInt128(0), new BigInt128(1));
		Assert.IsLessThan(new BigInt128(1), new BigInt128(0));
		Assert.AreEqual(new BigInt128(1), new BigInt128(1));

		// Negatives
		Assert.IsGreaterThan(new BigInt128(-2), new BigInt128(-1));
		Assert.IsLessThan(new BigInt128(-1), new BigInt128(-2));
		Assert.AreEqual(new BigInt128(-1), new BigInt128(-1));

		// Mixed signs
		Assert.IsGreaterThan(new BigInt128(-1), new BigInt128(1));
		Assert.IsGreaterThan(new BigInt128(-2), new BigInt128(1));
		Assert.IsLessThan(new BigInt128(1), new BigInt128(-1));
		Assert.IsLessThan(new BigInt128(1), new BigInt128(-2));

		// Zero
		Assert.AreEqual(new BigInt128(0), new BigInt128(0));
		Assert.AreEqual(NegativeZero, new BigInt128(0));
	}

	[TestMethod]
	public void TestLargeComparisons()
	{
		// Positives
		Assert.IsGreaterThan(new BigInt128(1, [1, 0, 0, 0]), new BigInt128(1, [0, 1, 0, 0]));
		Assert.IsGreaterThan(new BigInt128(1, [2, 0, 0, 0]), new BigInt128(1, [0, 1, 0, 0]));
		Assert.AreEqual(new BigInt128(1, [1, 2, 3, 4]), new BigInt128(1, [1, 2, 3, 4]));

		// Negatives
		Assert.IsLessThan(new BigInt128(-1, [1, 0, 0, 0]), new BigInt128(-1, [0, 1, 0, 0]));
		Assert.IsLessThan(new BigInt128(-1, [2, 0, 0, 0]), new BigInt128(-1, [0, 1, 0, 0]));
		Assert.AreEqual(new BigInt128(-1, [1, 2, 3, 4]), new BigInt128(-1, [1, 2, 3, 4]));

		// Mixed signs
		Assert.IsGreaterThan(new BigInt128(-1, [1, 0, 0, 0]), new BigInt128(1, [1, 0, 0, 0]));
		Assert.IsGreaterThan(new BigInt128(-1, [2, 0, 0, 0]), new BigInt128(1, [1, 0, 0, 0]));
		Assert.IsLessThan(new BigInt128(1, [1, 0, 0, 0]), new BigInt128(-1, [1, 0, 0, 0]));
		Assert.IsLessThan(new BigInt128(1, [1, 0, 0, 0]), new BigInt128(-1, [2, 0, 0, 0]));
	}

	[TestMethod]
	public void TestNegation()
	{
		Assert.AreEqual(new BigInt128(-1), -new BigInt128(1));
		Assert.AreEqual(new BigInt128(1), -new BigInt128(-1));
	}

	[TestMethod]
	public void TestAddition()
	{
		Assert.AreEqual(new BigInt128(5), new BigInt128(3) + new BigInt128(2));
		Assert.AreEqual(new BigInt128(1), new BigInt128(3) + new BigInt128(-2));
		Assert.AreEqual(new BigInt128(-1), new BigInt128(-3) + new BigInt128(2));
		Assert.AreEqual(new BigInt128(-5), new BigInt128(-3) + new BigInt128(-2));
		Assert.AreEqual(new BigInt128(1, [0, 1, 0, 0]), new BigInt128(1, [uint.MaxValue, 0, 0, 0]) + new BigInt128(1));
		Assert.AreEqual(new BigInt128(0), BigInt128.MaxValue + new BigInt128(1));
	}

	[TestMethod]
	public void TestSubtraction()
	{
		Assert.AreEqual(new BigInt128(1), new BigInt128(3) - new BigInt128(2));
		Assert.AreEqual(new BigInt128(5), new BigInt128(3) - new BigInt128(-2));
		Assert.AreEqual(new BigInt128(-5), new BigInt128(-3) - new BigInt128(2));
		Assert.AreEqual(new BigInt128(-1), new BigInt128(-3) - new BigInt128(-2));
		Assert.AreEqual(new BigInt128(1, [uint.MaxValue, uint.MaxValue, uint.MaxValue, 0]), new BigInt128(1, [0, 0, 0, 1]) - new BigInt128(1));
		Assert.AreEqual(new BigInt128(0), BigInt128.MinValue - new BigInt128(1));
	}
}
