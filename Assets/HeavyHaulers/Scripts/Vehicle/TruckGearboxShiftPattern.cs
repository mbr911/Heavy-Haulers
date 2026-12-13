using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum TruckGearboxSelectorTopology
    {
        Unsupported = 0,
        HPattern = 1,
        MultiRangePattern = 2,
        AutomaticSelector = 3,
        Sequential = 4
    }

    public enum TruckGearboxPatternEvidence
    {
        Unverified = 0,
        Provisional = 1,
        Verified = 2
    }

    public enum TruckGearboxRangeControlMethod
    {
        None = 0,
        NeutralGate = 1,
        KnobSwitch = 2
    }

    [Serializable]
    public sealed class TruckGearboxShiftPosition
    {
        public string positionId;
        [Tooltip("Positive values are forward gears, zero is neutral, negative values are reverse positions.")]
        public int gearNumber;
        [Tooltip("Lever destination in normalized selector coordinates.")]
        public Vector2 normalizedPosition;
        public int rangeIndex = -1;
        public int splitterIndex = -1;
        public bool crawler;
    }

    [Serializable]
    public sealed class TruckGearboxGateTrack
    {
        public string trackId;
        public Vector2 start;
        public Vector2 end;
        [Min(0.001f)] public float normalizedWidth = 0.04f;
    }

    [Serializable]
    public sealed class TruckGearboxNeutralCorridor
    {
        public int rangeIndex = -1;
        public Vector2[] points = Array.Empty<Vector2>();
        [Min(0.001f)] public float normalizedHalfWidth = 0.04f;
    }

    [Serializable]
    public sealed class TruckGearboxShiftPatternDefinition
    {
        public string gearboxModel;
        public TruckGearboxSelectorTopology selectorTopology = TruckGearboxSelectorTopology.Unsupported;
        public TruckGearboxPatternEvidence evidence = TruckGearboxPatternEvidence.Unverified;
        [TextArea] public string sourceReference;
        [TextArea] public string evidenceNote;
        public TruckGearboxRangeControlMethod rangeControlMethod = TruckGearboxRangeControlMethod.None;
        public string[] rangeLabels = Array.Empty<string>();
        public string[] splitterLabels = Array.Empty<string>();
        public bool hasReverseLock;
        public bool supportsManualOverride;
        public TruckGearboxShiftPosition[] positions = Array.Empty<TruckGearboxShiftPosition>();
        public TruckGearboxGateTrack[] gateTracks = Array.Empty<TruckGearboxGateTrack>();
        public TruckGearboxNeutralCorridor[] neutralCorridors = Array.Empty<TruckGearboxNeutralCorridor>();

        public bool TryValidateForRuntime(out string reason)
        {
            reason = string.Empty;
            if (evidence != TruckGearboxPatternEvidence.Verified)
            {
                reason = "The selected gearbox shift pattern is not manufacturer-verified.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(gearboxModel) || string.IsNullOrWhiteSpace(sourceReference))
            {
                reason = "An exact gearbox model and source reference are required.";
                return false;
            }
            if (selectorTopology == TruckGearboxSelectorTopology.Unsupported)
            {
                reason = "The gearbox selector topology is unsupported or unknown.";
                return false;
            }
            if (positions == null || positions.Length == 0)
            {
                reason = "The verified gearbox pattern has no selector positions.";
                return false;
            }

            HashSet<string> positionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool hasNeutral = false;
            for (int i = 0; i < positions.Length; i++)
            {
                TruckGearboxShiftPosition position = positions[i];
                if (position == null || string.IsNullOrWhiteSpace(position.positionId) ||
                    !positionIds.Add(position.positionId))
                {
                    reason = "Every selector position needs a unique non-empty ID.";
                    return false;
                }
                if (position.normalizedPosition.x < 0f || position.normalizedPosition.x > 1f ||
                    position.normalizedPosition.y < 0f || position.normalizedPosition.y > 1f)
                {
                    reason = "Selector positions must use normalized coordinates from zero to one.";
                    return false;
                }
                if (position.gearNumber == 0)
                    hasNeutral = true;
                if (position.rangeIndex >= 0 && (rangeLabels == null || position.rangeIndex >= rangeLabels.Length))
                {
                    reason = "A selector position references an undefined range state.";
                    return false;
                }
                if (position.splitterIndex >= 0 && (splitterLabels == null || position.splitterIndex >= splitterLabels.Length))
                {
                    reason = "A selector position references an undefined splitter state.";
                    return false;
                }
            }
            if (!hasNeutral)
            {
                reason = "A selector pattern must define its neutral position.";
                return false;
            }

            if (gateTracks == null || gateTracks.Length == 0)
            {
                reason = "The selector pattern has no valid lever tracks.";
                return false;
            }
            HashSet<string> trackIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < gateTracks.Length; i++)
            {
                TruckGearboxGateTrack track = gateTracks[i];
                if (track == null || string.IsNullOrWhiteSpace(track.trackId) || !trackIds.Add(track.trackId) ||
                    track.normalizedWidth <= 0f ||
                    !IsNormalized(track.start) || !IsNormalized(track.end) ||
                    Vector2.SqrMagnitude(track.end - track.start) < 0.000001f)
                {
                    reason = "Every lever track needs a unique ID, valid normalized endpoints and a positive width.";
                    return false;
                }
            }

            if (rangeControlMethod != TruckGearboxRangeControlMethod.None)
            {
                if (selectorTopology != TruckGearboxSelectorTopology.MultiRangePattern)
                {
                    reason = "A range-controlled gearbox must use a multi-range selector definition.";
                    return false;
                }
                if (rangeLabels == null || rangeLabels.Length < 2)
                {
                    reason = "A range-controlled gearbox must define at least two range labels.";
                    return false;
                }
                if (neutralCorridors == null || neutralCorridors.Length == 0)
                {
                    reason = "A range-controlled gearbox must define its neutral transition corridor.";
                    return false;
                }
            }
            if (rangeControlMethod == TruckGearboxRangeControlMethod.KnobSwitch &&
                selectorTopology != TruckGearboxSelectorTopology.MultiRangePattern)
            {
                reason = "A knob-mounted range switch requires a multi-range selector definition.";
                return false;
            }
            if (splitterLabels == null)
                splitterLabels = Array.Empty<string>();

            for (int i = 0; i < neutralCorridors.Length; i++)
            {
                TruckGearboxNeutralCorridor corridor = neutralCorridors[i];
                if (corridor == null || corridor.points == null || corridor.points.Length < 2 ||
                    corridor.normalizedHalfWidth <= 0f)
                {
                    reason = "Every neutral corridor needs at least two points and a positive width.";
                    return false;
                }
                for (int pointIndex = 0; pointIndex < corridor.points.Length; pointIndex++)
                {
                    if (!IsNormalized(corridor.points[pointIndex]))
                    {
                        reason = "Neutral corridor points must use normalized coordinates from zero to one.";
                        return false;
                    }
                }
            }
            return true;
        }

        private static bool IsNormalized(Vector2 point)
        {
            return point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
        }
    }
}
