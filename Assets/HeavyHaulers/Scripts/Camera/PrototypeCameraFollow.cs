using UnityEngine;

namespace HeavyHaulers.CameraSystem
{
    public sealed class PrototypeCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.1f)] private float distance = 8f;
        [SerializeField, Min(0.1f)] private float height = 4f;
        [SerializeField, Min(0.1f)] private float followSharpness = 5f;

        public void SetTarget(Transform followTarget) => target = followTarget;

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 desiredPosition = target.position - target.forward * distance + Vector3.up * height;
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
            transform.LookAt(target.position + Vector3.up * 0.6f);
        }
    }
}
