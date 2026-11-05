/*
 * Copyright: CycleItemsSelection Plugin
 * This file contains the hold-to-repeat timing for one key
 */

namespace CycleItemsSelection {
    /// <summary>
    /// Hold-to-repeat timing for one key, with acceleration
    /// Fires once when the key is pressed, waits RepeatDelay so a normal tap never jumps twice,
    /// then repeats starting at StartInterval and shortening the interval on every repeat until
    /// MinInterval, which is still slow enough to see each item
    ///
    /// Pure logic: key state and time are passed in, so it can be unit tested without the game
    /// </summary>
    public sealed class KeyRepeater {
        public const float RepeatDelay = 0.5f;
        public const float StartInterval = 0.3f;
        public const float MinInterval = 0.1f;
        public const float Acceleration = 0.85f;

        // Time when the held key repeats next
        private float nextRepeatTime;

        // Current repeat interval, reset on every new key press
        private float repeatInterval = StartInterval;

        /// <summary>
        /// Call once per frame
        /// </summary>
        /// <param name="pressedThisFrame">True only on the frame the key went down</param>
        /// <param name="held">True while the key is down</param>
        /// <param name="now">Real time in seconds (unaffected by game speed or pause)</param>
        /// <returns>True when the action should run this frame</returns>
        public bool Update(bool pressedThisFrame, bool held, float now) {
            if (pressedThisFrame) {
                nextRepeatTime = now + RepeatDelay;
                repeatInterval = StartInterval;
                return true;
            }
            if (held && now >= nextRepeatTime) {
                nextRepeatTime = now + repeatInterval;
                repeatInterval = System.Math.Max(MinInterval, repeatInterval * Acceleration);
                return true;
            }
            return false;
        }
    }
}
