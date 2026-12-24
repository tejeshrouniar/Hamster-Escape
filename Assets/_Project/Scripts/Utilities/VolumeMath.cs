using System;

namespace HamsterEscape.Utilities
{
    /// <summary>
    /// Converts linear [0..1] volume slider values to AudioMixer decibels.
    /// </summary>
    public static class VolumeMath
    {
        public const float MinDecibels = -80f;
        public const float MinLinearThreshold = 0.0001f;

        public static float LinearToDecibels(float linear)
        {
            if (float.IsNaN(linear) || float.IsInfinity(linear) || linear <= MinLinearThreshold)
            {
                return MinDecibels;
            }

            if (linear > 1f)
            {
                linear = 1f;
            }

            return (float)(Math.Log10(linear) * 20.0);
        }
    }
}
