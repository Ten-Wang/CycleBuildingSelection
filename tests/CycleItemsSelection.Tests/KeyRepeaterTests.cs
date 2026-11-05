using System.Collections.Generic;
using Xunit;

namespace CycleItemsSelection.Tests {
    /// <summary>
    /// Hold-to-repeat timing. Frames are simulated at 60 FPS, so expected times allow one frame
    /// of error
    /// </summary>
    public class KeyRepeaterTests {
        private const float Frame = 1f / 60f;
        private const float Tolerance = Frame + 0.001f;

        /// <summary>
        /// Simulate holding the key from time 0 for the given duration and return when it fired
        /// </summary>
        private static List<float> Hold(KeyRepeater repeater, float duration, float start = 0f) {
            var fires = new List<float>();
            bool first = true;
            for (float t = start; t <= start + duration; t += Frame) {
                if (repeater.Update(first, true, t)) fires.Add(t);
                first = false;
            }
            return fires;
        }

        [Fact]
        public void Tap_FiresExactlyOnce() {
            var repeater = new KeyRepeater();
            Assert.True(repeater.Update(true, true, 0f));
            // Released right after: never fires again
            for (float t = Frame; t < 3f; t += Frame)
                Assert.False(repeater.Update(false, false, t));
        }

        [Fact]
        public void ShortHold_UnderDelay_DoesNotRepeat() {
            var fires = Hold(new KeyRepeater(), KeyRepeater.RepeatDelay - 2 * Frame);
            Assert.Single(fires);
        }

        [Fact]
        public void Hold_FirstRepeatComesAfterDelay() {
            var fires = Hold(new KeyRepeater(), 1f);
            Assert.True(fires.Count >= 2);
            Assert.InRange(fires[1], KeyRepeater.RepeatDelay, KeyRepeater.RepeatDelay + Tolerance);
        }

        [Fact]
        public void Hold_IntervalsShrinkUntilMinimum() {
            var fires = Hold(new KeyRepeater(), 4f);

            // Intervals between repeats (skip the press itself and the initial delay)
            var intervals = new List<float>();
            for (int i = 2; i < fires.Count; i++) intervals.Add(fires[i] - fires[i - 1]);

            Assert.InRange(intervals[0], KeyRepeater.StartInterval - Tolerance, KeyRepeater.StartInterval + Tolerance);
            for (int i = 1; i < intervals.Count; i++) {
                // Never speeds up past the minimum, never slows down
                Assert.True(intervals[i] >= KeyRepeater.MinInterval - Tolerance, $"interval {i} = {intervals[i]}");
                Assert.True(intervals[i] <= intervals[i - 1] + Tolerance, $"interval {i} slowed down");
            }
            // After 4 seconds it has reached the top speed
            Assert.InRange(intervals[intervals.Count - 1], KeyRepeater.MinInterval - Tolerance, KeyRepeater.MinInterval + Tolerance);
        }

        [Fact]
        public void Release_StopsRepeatingImmediately() {
            var repeater = new KeyRepeater();
            float t = 0f;
            Hold(repeater, 3f);
            for (t = 3f; t < 6f; t += Frame)
                Assert.False(repeater.Update(false, false, t));
        }

        [Fact]
        public void NewPress_RestartsFromSlowSpeed() {
            var repeater = new KeyRepeater();
            Hold(repeater, 3f);
            repeater.Update(false, false, 3.5f);

            var fires = Hold(repeater, 1.5f, 4f);
            Assert.InRange(fires[1] - fires[0], KeyRepeater.RepeatDelay - Tolerance, KeyRepeater.RepeatDelay + Tolerance);
            Assert.InRange(fires[2] - fires[1], KeyRepeater.StartInterval - Tolerance, KeyRepeater.StartInterval + Tolerance);
        }
    }
}
