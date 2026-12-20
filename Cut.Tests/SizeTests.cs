using Cut.Data;
using Xunit;

namespace Cut.Tests
{
    public class SizeTests
    {
        [Fact]
        public void EqualSizes_HaveSameHashCode_AndWorkInHashSet()
        {
            var a = new Size(100, 200);
            var b = new Size(100, 200);

            Assert.Equal(a, b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());

            var set = new HashSet<Size> { a };
            Assert.Contains(b, set);
            Assert.Single(set);
        }

        [Fact]
        public void CompareTo_IsDeterministic_ForDifferentSizesWithSameArea()
        {
            var a = new Size(2, 6);
            var b = new Size(3, 4);

            Assert.Equal(12, a.Area);
            Assert.Equal(12, b.Area);
            Assert.NotEqual(0, a.CompareTo(b));
            Assert.Equal(-Math.Sign(b.CompareTo(a)), Math.Sign(a.CompareTo(b)));
        }

        [Fact]
        public void Constructor_RejectsNonPositiveDimensions()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Size(0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Size(10, -1));
        }
    }
}
