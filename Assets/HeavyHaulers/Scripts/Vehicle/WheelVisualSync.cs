using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public sealed class WheelVisualSync : MonoBehaviour
    {
        [SerializeField] private WheelCollider[] wheelColliders = new WheelCollider[0];
        [SerializeField] private Transform[] wheelMeshes = new Transform[0];

        private void LateUpdate()
        {
            int count = Mathf.Min(wheelColliders.Length, wheelMeshes.Length);
            for (int i = 0; i < count; i++)
            {
                if (wheelColliders[i] == null || wheelMeshes[i] == null)
                    continue;

                wheelColliders[i].GetWorldPose(out Vector3 position, out Quaternion rotation);
                wheelMeshes[i].SetPositionAndRotation(position, rotation * Quaternion.Euler(0f, 0f, 90f));
            }
        }
    }
}
