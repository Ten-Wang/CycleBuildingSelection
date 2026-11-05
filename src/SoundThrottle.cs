/*
 * Copyright: CycleItemsSelection Plugin
 * This file limits how often the selection sound can play
 */

namespace CycleItemsSelection {
    /// <summary>
    /// Limits how often a sound can play
    /// Every switch should play exactly one sound so the sound matches the rhythm of the
    /// switching (skipping some sounds felt out of sync). The interval is just under the
    /// fastest hold-to-repeat interval, so it never drops a sound today and only acts as a
    /// safety net if switching is ever made faster
    ///
    /// Pure logic: time is passed in, so it can be unit tested without the game
    /// </summary>
    public sealed class SoundThrottle {
        public const float MinInterval = KeyRepeater.MinInterval * 0.9f;

        // Time the sound last played; starts far in the past so the first call always plays
        private float lastPlayTime = float.NegativeInfinity;

        /// <summary>
        /// Returns true (and records the time) if enough time has passed since the last sound
        /// </summary>
        /// <param name="now">Real time in seconds (unaffected by game speed or pause)</param>
        public bool ShouldPlay(float now) {
            if (now - lastPlayTime < MinInterval) return false;
            lastPlayTime = now;
            return true;
        }
    }
}
