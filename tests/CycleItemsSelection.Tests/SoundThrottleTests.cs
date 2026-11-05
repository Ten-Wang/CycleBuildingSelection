using Xunit;

namespace CycleItemsSelection.Tests {
    public class SoundThrottleTests {
        [Fact]
        public void FirstSound_AlwaysPlays() {
            Assert.True(new SoundThrottle().ShouldPlay(0f));
        }

        [Fact]
        public void SoundWithinInterval_IsSkipped() {
            var throttle = new SoundThrottle();
            Assert.True(throttle.ShouldPlay(1f));
            Assert.False(throttle.ShouldPlay(1f + SoundThrottle.MinInterval / 2));
            // Small margin: 1.15f - 1f is 0.14999998 in float, just under the exact boundary
            Assert.True(throttle.ShouldPlay(1f + SoundThrottle.MinInterval + 0.001f));
        }

        [Fact]
        public void SeparateTaps_EachPlay() {
            var throttle = new SoundThrottle();
            Assert.True(throttle.ShouldPlay(0f));
            Assert.True(throttle.ShouldPlay(0.5f));
            Assert.True(throttle.ShouldPlay(1f));
        }

        /// <summary>
        /// Regression test (in-game test 2026-11-05): a 0.15 s throttle dropped some sounds at top
        /// speed, so the sound rhythm did not match the switching. Holding a key must play
        /// exactly one sound per switch
        /// </summary>
        [Fact]
        public void HeldKey_EverySwitchPlaysOneSound() {
            var repeater = new KeyRepeater();
            var throttle = new SoundThrottle();
            const float frame = 1f / 60f;
            const float duration = 5f;
            int switches = 0, sounds = 0;
            bool first = true;

            for (float t = 0f; t <= duration; t += frame) {
                if (repeater.Update(first, true, t)) {
                    switches++;
                    if (throttle.ShouldPlay(t)) sounds++;
                }
                first = false;
            }

            Assert.Equal(switches, sounds);
        }

        [Fact]
        public void FasterThanRepeat_IsStillLimited() {
            // Safety net: calls faster than the fastest repeat (e.g. every frame) are dropped
            var throttle = new SoundThrottle();
            int sounds = 0;
            for (float t = 0f; t < 1f; t += 1f / 60f)
                if (throttle.ShouldPlay(t)) sounds++;
            Assert.True(sounds <= 1f / SoundThrottle.MinInterval + 1, $"{sounds} sounds in 1s");
        }
    }
}
