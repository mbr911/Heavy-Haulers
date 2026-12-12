using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class WheelVisualBinding
    {
        public WheelCollider wheelCollider;
        public Transform[] visualRoots = Array.Empty<Transform>();
    }

    public sealed class WheelVisualSync : MonoBehaviour
    {
        [SerializeField] private WheelCollider[] wheelColliders = new WheelCollider[0];
        [SerializeField] private Transform[] wheelMeshes = new Transform[0];
        [SerializeField] private WheelVisualBinding[] wheelBindings = Array.Empty<WheelVisualBinding>();
        [SerializeField] private Vector3 visualRotationOffsetEuler = new Vector3(0f, 0f, 90f);

        private Quaternion visualRotationOffset;

        public WheelVisualBinding[] WheelBindings => wheelBindings;

        private void Awake()
        {
            visualRotationOffset = Quaternion.Euler(visualRotationOffsetEuler);
        }

        private void LateUpdate()
        {
            if (wheelBindings != null && wheelBindings.Length > 0)
            {
                foreach (WheelVisualBinding binding in wheelBindings)
                {
                    if (binding == null || binding.wheelCollider == null || binding.visualRoots == null)
                        continue;

                    binding.wheelCollider.GetWorldPose(out Vector3 position, out Quaternion rotation);
                    Quaternion visualRotation = rotation * visualRotationOffset;
                    foreach (Transform visualRoot in binding.visualRoots)
                    {
                        if (visualRoot != null)
                            visualRoot.SetPositionAndRotation(position, visualRotation);
                    }
                }
                return;
            }

            int count = Mathf.Min(wheelColliders.Length, wheelMeshes.Length);
            for (int i = 0; i < count; i++)
            {
                if (wheelColliders[i] == null || wheelMeshes[i] == null)
                    continue;

                wheelColliders[i].GetWorldPose(out Vector3 position, out Quaternion rotation);
                wheelMeshes[i].SetPositionAndRotation(position, rotation * visualRotationOffset);
            }
        }
    }
}
