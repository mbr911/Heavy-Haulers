using UnityEngine;

namespace HeavyHaulers.World
{
    public enum GroundMaterial
    {
        Asphalt,
        CompactedDirt,
        LooseSand,
        Gravel,
        Mud
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/World/Surface Grip", fileName = "SurfaceGrip")]
    public sealed class SurfaceGrip : ScriptableObject
    {
        public GroundMaterial material;
        [Range(0.05f, 2f)] public float forwardGrip = 1f;
        [Range(0.05f, 2f)] public float sidewaysGrip = 1f;
        [Range(0f, 1f)] public float rollingResistance = 0.02f;
        [Range(0f, 1f)] public float sinkFactor;
    }
}
