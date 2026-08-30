namespace HowToFish.MoreKnives
{
    /// <summary>Canonical, signed mechanical coordinates for the Butterfly-only inspect layer.</summary>
    internal static class ButterflyInspectMechanics
    {
        internal const float SafeHandlePhysicalOpenAngle = 175f;
        internal const float BiteHandleSignedHinge = 0f;
        private static readonly float[] GoldenTimes = { 0f, 0.06f, 0.16f, 0.30f, 0.44f, 0.52f, 0.66f, 0.80f, 0.90f, 1f };
        private static readonly float[] SafeHandleAngles = { 0f, 0f, 75f, 155f, SafeHandlePhysicalOpenAngle, SafeHandlePhysicalOpenAngle, 110f, 10f, 0f, 0f };
        private static readonly float[] BladeAngles = { 0f, 0f, 4f, -6f, 0f, 0f, 8f, -5f, 0f, 0f };
        private static readonly float[] BladeClearance = { 0f, 0f, 3f, 6f, 2f, 0f, -4f, -2f, 0f, 0f };
        private static readonly float[] SafeHandleClearance = { 0f, 0f, 10f, 20f, 8f, 0f, -16f, -8f, 0f, 0f };

        internal static int KeyframeCount { get { return GoldenTimes.Length; } }
        internal static float GoldenTimeAt(int index) { return GoldenTimes[index]; }
        internal static float SafeHandleAngleAt(int index) { return SafeHandleAngles[index]; }
        internal static float BladeAngleAt(int index) { return BladeAngles[index]; }

        internal static void Evaluate(float normalizedTime, out float safeHandleHinge, out float bladeHinge, out float safeClearance, out float bladeClearance)
        {
            safeHandleHinge = EvaluateTrack(normalizedTime, SafeHandleAngles);
            bladeHinge = EvaluateTrack(normalizedTime, BladeAngles);
            safeClearance = EvaluateTrack(normalizedTime, SafeHandleClearance);
            bladeClearance = EvaluateTrack(normalizedTime, BladeClearance);
        }

        internal static float EvaluateTrack(float normalizedTime, float[] values)
        {
            if (values == null || values.Length != GoldenTimes.Length) return 0f;
            if (normalizedTime <= GoldenTimes[0]) return values[0];
            for (int index = 1; index < GoldenTimes.Length; index++)
            {
                if (normalizedTime <= GoldenTimes[index])
                {
                    float segment = (normalizedTime - GoldenTimes[index - 1]) / (GoldenTimes[index] - GoldenTimes[index - 1]);
                    return values[index - 1] + (values[index] - values[index - 1]) * Smooth01(segment);
                }
            }
            return values[values.Length - 1];
        }

        internal static float Smooth01(float value)
        {
            if (value <= 0f) return 0f;
            if (value >= 1f) return 1f;
            return value * value * (3f - 2f * value);
        }
    }
}
