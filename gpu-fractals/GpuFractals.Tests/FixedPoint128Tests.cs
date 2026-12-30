using GpuFractals.Core;

namespace GpuFractals.Tests;

using fp128 = FixedPoint8_120;
using i128 = BigInt128;

[TestClass]
public class FixedPoint128Tests
{
    [TestMethod]
    public void TestIntConstruction()
    {
        Assert.AreEqual(new i128(1, [0xFF000000, 0, 0, 0]), new fp128(0xFF).Num);
        Assert.AreEqual(new i128(-1, [0xFF000000, 0, 0, 0]), new fp128(-0xFF).Num);
    }

    [TestMethod]
    public void TestFloatConstruction()
    {
        Assert.AreEqual(new i128(1, [0x00800000, 0, 0, 0]), new fp128(0.5f).Num);
        Assert.AreEqual(new i128(1, [0x00400000, 0, 0, 0]), new fp128(0.25d).Num);
        Assert.AreEqual(new i128(-1, [0x00800000, 0, 0, 0]), new fp128(-0.5f).Num);
        Assert.AreEqual(new i128(-1, [0x00400000, 0, 0, 0]), new fp128(-0.25d).Num);
    }

    [TestMethod]
    public void TestComparisons()
    {
        // Both
        Assert.IsLessThan(new fp128(10.20), new fp128(10.19));
        Assert.IsGreaterThan(new fp128(10.19), new fp128(10.20));
        Assert.AreEqual(new fp128(10.20), new fp128(10.20));

        // Int Part
        Assert.IsGreaterThan(new fp128(1), new fp128(2));
        Assert.IsLessThan(new fp128(2), new fp128(1));
        Assert.AreEqual(new fp128(255), new fp128(255));

        // Decimal Part
        Assert.IsGreaterThan(new fp128(0.25), new fp128(0.5));
        Assert.IsLessThan(new fp128(0.5), new fp128(0.25));
        Assert.AreEqual(new fp128(0.25), new fp128(0.25));
    }

    [TestMethod]
    public void TestAddition()
    {
        Assert.AreEqual(new fp128(10), new fp128(5.25) + new fp128(4.75));
        Assert.AreEqual(new fp128(14.5), new fp128(20) + new fp128(-5.5));
        Assert.AreEqual(new fp128(14.5), new fp128(-5.5) + new fp128(20));
        Assert.AreEqual(new fp128(-11), new fp128(-5.5) + new fp128(-5.5));

        // Overflow
        Assert.AreEqual(new fp128(0.5), new fp128(255.5) + new fp128(1));
    }


    [TestMethod]
    public void TestSubtraction()
    {
        Assert.AreEqual(new fp128(0.5), new fp128(5.25) - new fp128(4.75));
        Assert.AreEqual(new fp128(25.5), new fp128(20) - new fp128(-5.5));
        Assert.AreEqual(new fp128(-25.5), new fp128(-5.5) - new fp128(20));
        Assert.AreEqual(new fp128(0.25), new fp128(-5.5) - new fp128(-5.75));

        // Overflow
        Assert.AreEqual(new fp128(0.5), new fp128(255.5) - new fp128(-1));
    }

    [TestMethod]
    public void TestMultiplication()
    {
        Assert.AreEqual(new fp128(8), new fp128(4) * new fp128(2));
        Assert.AreEqual(new fp128(21), new fp128(3) * new fp128(7));
        Assert.AreEqual(new fp128(0.125), new fp128(0.5) * new fp128(0.25));
        Assert.AreEqual(new fp128(-0.125), new fp128(-0.5) * new fp128(0.25));
        Assert.AreEqual(new fp128(-0.125), new fp128(0.5) * new fp128(-0.25));
        Assert.AreEqual(new fp128(0.125), new fp128(-0.5) * new fp128(-0.25));

        // Test integer overflow examples (max = 255)
        Assert.AreEqual(new fp128(0), new fp128(128) * new fp128(2));
        Assert.AreEqual(new fp128(64), new fp128(2.5) * new fp128(128));
    }

    [TestMethod]
    public void TestDivide()
    {
        Assert.AreEqual(new fp128(4), new fp128(8) / new fp128(2));
        Assert.AreEqual(new fp128(1.0 / 8), new fp128(1) / new fp128(8));
        Assert.AreEqual(new fp128(2.0 / 128), new fp128(2) / new fp128(128));
        Assert.AreEqual(new fp128(7.0 / 4), new fp128(7) / new fp128(4));
        Assert.AreEqual(new fp128(0.5 / 0.125), new fp128(0.5) / new fp128(0.125));
        Assert.AreEqual(new fp128(-0.5 / -0.125), new fp128(-0.5) / new fp128(-0.125));
        Assert.AreEqual(new fp128(0.5 / -0.125), new fp128(0.5) / new fp128(-0.125));
        Assert.AreEqual(new fp128(-0.5 / -0.125), new fp128(-0.5) / new fp128(-0.125));

        Assert.AreEqual(new fp128(1), new fp128(255) / new fp128(255));
        Assert.AreEqual(new fp128(255.0 / 2), new fp128(255) / new fp128(2));
    }
}
