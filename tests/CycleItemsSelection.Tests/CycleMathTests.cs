using System.Collections.Generic;
using Xunit;

namespace CycleItemsSelection.Tests {
    public class CycleMathTests {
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
