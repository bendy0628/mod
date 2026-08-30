namespace HowToFish.MoreKnives
{
    /// <summary>Canonical, signed mechanical coordinates for the Butterfly-only inspect layer.</summary>
    internal static class ButterflyInspectMechanics
    {
        internal const float SafeHandlePhysicalOpenAngle = 175f;
        internal const float BiteHandleSignedHinge = 0f;
        private static readonly float[] GoldenTimes = { 0f, 0.06f, 0.16f, 0.30f, 0.44f, 0.52f, 0.66f, 0.80f, 0.90f, 1f };
        private static readonly float[] SafeHandleAngles = { 0f, 0f, 75f, 155f, SafeHandlePhysicalOpenAngle, SafeHandlePhysicalOpenAngle, 110f, 10f, 0f, 0f };

        /// <summary>
        /// The blade runs the same target as the safe handle, because opening a balisong is
        /// one degree of freedom: the blade swings out about the bite pin while the far
        /// handle counter-swings about its own pin on the tang to stay alongside the near
        /// one. The rig nests SafeHandlePivot under BladePivot, so the safe handle's total
        /// turn is blade + handle - it reads 0 at the seated open pose and 360, i.e. the
        /// same pose, at the seated closed one. Sharing the array is the point: these are
        /// not two tracks that happen to agree, they are one coordinate.
        ///
        /// The blade used to run its own +8/-6 wobble instead. With BiteHandleSignedHinge
        /// pinned at baseline the blade's motion relative to the HAND is exactly this
        /// track, so a range that small meant the blade sat still in the palm while the
        /// safe handle fanned around it - the knife read as a prop with a moving part
        /// rather than as a mechanism.
        /// </summary>
        private static readonly float[] BladeAngles = SafeHandleAngles;
        /// <summary>
        /// Which handle the hand is holding across the flourish: 0 the bite handle, 1 the
        /// safe handle. A flipper does not keep one handle for a whole routine, and the
        /// transfer is most of what makes a balisong read as a mechanism rather than as a
        /// hinge - with the bite handle held the blade swings and the handles stay put;
        /// with the safe handle held the blade steadies and the bite handle whips a full
        /// turn around the hand.
        ///
        /// Both transfers sit inside the seated OPEN windows, 0.00-0.06 and 0.90-1.00,
        /// which is the only place a hand can change handles: the two handles lie
        /// alongside each other there, so the transfer costs no motion. It is also why it
        /// cannot pop - the anchor in ButterflyVisualProvider is referenced to that same
        /// seated pose, so across both windows it equals the un-anchored root exactly.
        /// </summary>
        private static readonly float[] GripTransfer = { 0f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f };

        private static readonly float[] BladeClearance = { 0f, 0f, 3f, 6f, 2f, 0f, -4f, -2f, 0f, 0f };
        private static readonly float[] SafeHandleClearance = { 0f, 0f, 10f, 20f, 8f, 0f, -16f, -8f, 0f, 0f };

        internal static int KeyframeCount { get { return GoldenTimes.Length; } }
        internal static float GoldenTimeAt(int index) { return GoldenTimes[index]; }
        internal static float SafeHandleAngleAt(int index) { return SafeHandleAngles[index]; }
        internal static float BladeAngleAt(int index) { return BladeAngles[index]; }
        internal static float GripTransferAt(int index) { return GripTransfer[index]; }
        internal static float EvaluateGripTransfer(float normalizedTime) { return EvaluateTrack(normalizedTime, GripTransfer); }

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
