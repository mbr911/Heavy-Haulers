using UnityEngine;

namespace HeavyHaulers.World
{
    public static class SurfaceGripPhysics
    {
        private const float MaximumRollingResistance = 0.6f;
        private const float SoftGroundResistanceScale = 2f;
        private const float SlipReference = 1.5f;
        private const float MaximumSoftGroundSlipLoss = 0.45f;

        public static float GetRollingResistance(SurfaceGrip profile)
        {
            if (profile == null)
                return 0f;

            float baseResistance = IsFinite(profile.rollingResistance)
                ? Mathf.Clamp(profile.rollingResistance, 0f, 0.3f)
                : 0f;
            float sinkFactor = IsFinite(profile.sinkFactor)
                ? Mathf.Clamp01(profile.sinkFactor)
                : 0f;

            return Mathf.Clamp(
                baseResistance * (1f + sinkFactor * SoftGroundResistanceScale),
                0f,
                MaximumRollingResistance);
        }

        public static float GetSlipGripMultiplier(
            SurfaceGrip profile,
            float forwardSlip,
            float sidewaysSlip)
        {
            if (profile == null)
                return 1f;

            float sinkFactor = IsFinite(profile.sinkFactor)
                ? Mathf.Clamp01(profile.sinkFactor)
                : 0f;
            if (sinkFactor <= 0f)
                return 1f;

            float safeForwardSlip = IsFinite(forwardSlip) ? Mathf.Abs(forwardSlip) : 0f;
            float safeSidewaysSlip = IsFinite(sidewaysSlip) ? Mathf.Abs(sidewaysSlip) : 0f;
            float slipAmount = Mathf.Clamp01(
                Mathf.Max(safeForwardSlip, safeSidewaysSlip) / SlipReference);
            float gripLoss = sinkFactor * MaximumSoftGroundSlipLoss * slipAmount;

            return Mathf.Clamp01(1f - gripLoss);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
