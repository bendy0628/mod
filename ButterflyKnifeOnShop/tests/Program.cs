using System;
using HowToFish.MoreKnives;

internal static class Program
{
    private static int _passed;
    private static int _failed;
    private static void Main()
    {
        Run("safe hinge stays within physical bounds", TestSafeBounds);
        Run("safe maximum equals declared physical open angle", TestSafeMaximum);
        Run("safe track has no wrap or hidden revolution", TestNoWrap);
        Run("mechanics start and end at canonical idle", TestEndpoints);
        Run("bite handle remains baseline by design", TestBiteHandle);
        Run("blade and safe handle share one linkage coordinate", TestBladeTracksSafeHandle);
        Run("grip only changes hands while the mechanism is seated open", TestGripTransferIsSeated);
        Run("golden normalized timing points are retained", TestGoldenTimes);
        Run("golden smoothstep interpolation is retained", TestSmoothstep);
        Run("cancellation and restart resolve to baseline", TestCancellationAndRestart);
        Console.WriteLine("Passed: " + _passed + "; Failed: " + _failed);
        Environment.ExitCode = _failed == 0 ? 0 : 1;
    }
    private static void Run(string name, Action test) { try { test(); _passed++; Console.WriteLine("PASS " + name); } catch (Exception exception) { _failed++; Console.WriteLine("FAIL " + name + ": " + exception.Message); } }
    private static void Expect(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Evaluate(float t, out float safe, out float blade, out float safeClearance, out float bladeClearance) { ButterflyInspectMechanics.Evaluate(t, out safe, out blade, out safeClearance, out bladeClearance); }
    private static void TestSafeBounds()
    {
        for (int sample = 0; sample <= 10000; sample++) { float safe, blade, safeClearance, bladeClearance; Evaluate(sample / 10000f, out safe, out blade, out safeClearance, out bladeClearance); Expect(safe < 180f && safe > -180f, "safe hinge left physical range at sample " + sample); }
    }
    private static void TestSafeMaximum()
    {
        float maximum = float.MinValue;
        for (int sample = 0; sample <= 10000; sample++) { float safe, blade, safeClearance, bladeClearance; Evaluate(sample / 10000f, out safe, out blade, out safeClearance, out bladeClearance); maximum = Math.Max(maximum, safe); }
        Expect(Math.Abs(maximum - ButterflyInspectMechanics.SafeHandlePhysicalOpenAngle) < 0.001f, "maximum must equal the declared physical open angle");
    }
    private static void TestNoWrap()
    {
        float prior = ButterflyInspectMechanics.SafeHandleAngleAt(0); float travel = 0f;
        for (int index = 1; index < ButterflyInspectMechanics.KeyframeCount; index++) { float current = ButterflyInspectMechanics.SafeHandleAngleAt(index); Expect(Math.Abs(current - prior) < 180f, "keyframe segment crosses a wrap boundary"); travel += Math.Abs(current - prior); prior = current; }
        Expect(travel < 360f, "track contains a hidden full revolution");
    }
    private static void TestEndpoints()
    {
        float safe, blade, safeClearance, bladeClearance; Evaluate(0f, out safe, out blade, out safeClearance, out bladeClearance); Expect(safe == 0f && blade == 0f, "start must be baseline"); Evaluate(1f, out safe, out blade, out safeClearance, out bladeClearance); Expect(safe == 0f && blade == 0f && safeClearance == 0f && bladeClearance == 0f, "end must be baseline");
    }
    private static void TestBiteHandle() { Expect(ButterflyInspectMechanics.BiteHandleSignedHinge == 0f, "BiteHandlePivot must remain at its captured baseline."); }
    private static void TestBladeTracksSafeHandle()
    {
        for (int index = 0; index < ButterflyInspectMechanics.KeyframeCount; index++)
            Expect(ButterflyInspectMechanics.BladeAngleAt(index) == ButterflyInspectMechanics.SafeHandleAngleAt(index), "blade and safe handle must run one linkage coordinate, differing at keyframe " + index);
        float peak = 0f;
        for (int index = 0; index < ButterflyInspectMechanics.KeyframeCount; index++) peak = Math.Max(peak, Math.Abs(ButterflyInspectMechanics.BladeAngleAt(index)));
        Expect(peak >= 90f, "blade must actually swing; with the bite handle pinned this track IS its motion relative to the hand");
    }
    private static void TestGripTransferIsSeated()
    {
        Expect(ButterflyInspectMechanics.EvaluateGripTransfer(0f) == 0f, "flourish must start on the bite handle");
        Expect(ButterflyInspectMechanics.EvaluateGripTransfer(1f) == 0f, "flourish must end back on the bite handle");
        for (int index = 1; index < ButterflyInspectMechanics.KeyframeCount; index++)
        {
            if (ButterflyInspectMechanics.GripTransferAt(index) == ButterflyInspectMechanics.GripTransferAt(index - 1)) continue;
            Expect(ButterflyInspectMechanics.SafeHandleAngleAt(index) == 0f && ButterflyInspectMechanics.SafeHandleAngleAt(index - 1) == 0f,
                "the hand can only change handles where the knife is seated open, but the transfer at keyframe " + index + " is mid-swing");
        }
    }
    private static void TestGoldenTimes()
    {
        float[] expected = { 0f, 0.06f, 0.16f, 0.30f, 0.44f, 0.52f, 0.66f, 0.80f, 0.90f, 1f };
        Expect(ButterflyInspectMechanics.KeyframeCount == expected.Length, "keyframe count changed"); for (int index = 0; index < expected.Length; index++) Expect(ButterflyInspectMechanics.GoldenTimeAt(index) == expected[index], "golden time changed at " + index);
    }
    private static void TestSmoothstep()
    {
        float sampleTime = 0.16f + (0.30f - 0.16f) * 0.25f; float safe, blade, safeClearance, bladeClearance; Evaluate(sampleTime, out safe, out blade, out safeClearance, out bladeClearance);
        Expect(Math.Abs(safe - 87.5f) < 0.001f, "quarter segment must use cubic smoothstep, not linear interpolation");
    }
    private static void TestCancellationAndRestart()
    {
        float safe, blade, safeClearance, bladeClearance; Evaluate(0.44f, out safe, out blade, out safeClearance, out bladeClearance); Expect(safe == ButterflyInspectMechanics.SafeHandlePhysicalOpenAngle, "inspect sample must open the safe handle"); Evaluate(0f, out safe, out blade, out safeClearance, out bladeClearance); Expect(safe == 0f && blade == 0f, "restart baseline must be exact");
    }
}
