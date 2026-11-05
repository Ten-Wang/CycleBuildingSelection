using System.Collections.Generic;
using Xunit;

namespace CycleItemsSelection.Tests {
    public class CycleMathTests {
        private static bool AllValid(int i) => true;

        [Theory]
        [InlineData(0, 1, 5, 1)]   // next
        [InlineData(4, 1, 5, 0)]   // last wraps to first
        [InlineData(2, -1, 5, 1)]  // previous
        [InlineData(0, -1, 5, 4)]  // first wraps to last
        public void NextValidIndex_WrapsAround(int current, int step, int count, int expected) {
            Assert.Equal(expected, CycleMath.NextValidIndex(current, step, count, AllValid));
        }

        [Fact]
        public void NextValidIndex_SkipsDestroyedItems() {
            // Items 1 and 2 were destroyed since the list was built
            bool IsValid(int i) => i != 1 && i != 2;
            Assert.Equal(3, CycleMath.NextValidIndex(0, 1, 5, IsValid));
            Assert.Equal(0, CycleMath.NextValidIndex(3, -1, 5, IsValid));
        }

        [Fact]
        public void NextValidIndex_AllOthersInvalid_ReturnsMinusOne() {
            bool OnlyCurrent(int i) => i == 2;
            Assert.Equal(-1, CycleMath.NextValidIndex(2, 1, 5, OnlyCurrent));
        }

        [Theory]
        [InlineData(0, 0)]   // empty list (v1.1 crash: division by zero)
        [InlineData(0, 1)]   // only one item, nothing to cycle to
        public void NextValidIndex_FewerThanTwoItems_ReturnsMinusOne(int current, int count) {
            Assert.Equal(-1, CycleMath.NextValidIndex(current, 1, count, AllValid));
        }

        [Theory]
        [InlineData(-1)]  // selected item was not in the list
        [InlineData(5)]   // stale index past the end
        public void NextValidIndex_CurrentOutOfRange_ReturnsMinusOne(int current) {
            Assert.Equal(-1, CycleMath.NextValidIndex(current, 1, 5, AllValid));
        }

        [Fact]
        public void ComparePositions_HigherComesFirst() {
            Assert.True(CycleMath.ComparePositions(50f, 100f, 0f, 10f) < 0);
            Assert.True(CycleMath.ComparePositions(0f, 10f, 50f, 100f) > 0);
        }

        [Fact]
        public void ComparePositions_SameRow_LeftComesFirst() {
            Assert.True(CycleMath.ComparePositions(1f, 5f, 9f, 5f) < 0);
            Assert.Equal(0, CycleMath.ComparePositions(3f, 5f, 3f, 5f));
        }

        [Fact]
        public void ComparePositions_SortsInReadingOrder() {
            var points = new List<(float x, float y)> { (9, 1), (1, 1), (5, 9), (1, 9) };
            points.Sort((a, b) => CycleMath.ComparePositions(a.x, a.y, b.x, b.y));
            Assert.Equal(new List<(float, float)> { (1, 9), (5, 9), (1, 1), (9, 1) }, points);
        }
    }
}
