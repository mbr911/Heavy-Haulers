using UnityEngine;

namespace HeavyHaulers.World
{
    [RequireComponent(typeof(Collider))]
    public sealed class SurfaceGripSurface : MonoBehaviour
    {
        [SerializeField] private SurfaceGrip surfaceProfile;
        public SurfaceGrip Profile => surfaceProfile;

        public void SetProfile(SurfaceGrip profile)
        {
            surfaceProfile = profile;
        }
    }
}
