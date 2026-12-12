using UnityEngine;

namespace HeavyHaulers.Audio
{
    /// <summary>
    /// Spatial ambience beds for the launch city. Clips are authored separately and assigned in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldAudioAmbience : MonoBehaviour
    {
        [System.Serializable]
        public sealed class AmbienceLayer
        {
            public string layerName;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.35f;
            [Min(1f)] public float maxDistance = 180f;
            [Range(0f, 1f)] public float spatialBlend = 0.75f;
            [Range(0f, 1f)] public float dayNightWeight = 1f;
            public Vector3 localPosition;
            [HideInInspector] public AudioSource source;
        }

        [SerializeField] private AmbienceLayer[] layers = new AmbienceLayer[0];
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
        [SerializeField, Min(0f)] private float fadeSpeed = 0.8f;
        [SerializeField] private Transform listenerTarget;
        [Header("Ambient traffic events")]
        [SerializeField] private AudioClip[] distantVehiclePassByClips = new AudioClip[0];
        [SerializeField, Min(1f)] private float vehiclePassByMinInterval = 55f;
        [SerializeField, Min(1f)] private float vehiclePassByMaxInterval = 100f;
        [SerializeField, Range(0f, 1f)] private float vehiclePassByVolume = 0.12f;
        [SerializeField] private Vector3 vehiclePassByLocalPosition = new Vector3(95f, 1f, 30f);
        [SerializeField, Min(10f)] private float vehiclePassByMaxDistance = 220f;

        private AudioSource vehiclePassBySource;
        private float nextVehiclePassByTime;

        private void Awake()
        {
            if (listenerTarget == null && Camera.main != null)
                listenerTarget = Camera.main.transform;

            foreach (AmbienceLayer layer in layers)
            {
                if (layer == null) continue;
                GameObject sourceObject = new GameObject(string.IsNullOrWhiteSpace(layer.layerName)
                    ? "World Ambience" : layer.layerName);
                sourceObject.transform.SetParent(transform, false);
                sourceObject.transform.localPosition = layer.localPosition;
                layer.source = sourceObject.AddComponent<AudioSource>();
                layer.source.clip = layer.clip;
                layer.source.loop = true;
                layer.source.playOnAwake = false;
                layer.source.volume = 0f;
                layer.source.dopplerLevel = 0f;
                layer.source.spatialBlend = layer.spatialBlend;
                layer.source.rolloffMode = AudioRolloffMode.Logarithmic;
                layer.source.minDistance = 12f;
                layer.source.maxDistance = Mathf.Max(20f, layer.maxDistance);
                if (layer.clip != null) layer.source.Play();
            }

            if (distantVehiclePassByClips != null && distantVehiclePassByClips.Length > 0)
            {
                GameObject passByObject = new GameObject("Distant Heavy Vehicle Pass By");
                passByObject.transform.SetParent(transform, false);
                passByObject.transform.localPosition = vehiclePassByLocalPosition;
                vehiclePassBySource = passByObject.AddComponent<AudioSource>();
                vehiclePassBySource.playOnAwake = false;
                vehiclePassBySource.volume = 1f;
                vehiclePassBySource.dopplerLevel = 0f;
                vehiclePassBySource.spatialBlend = 1f;
                vehiclePassBySource.rolloffMode = AudioRolloffMode.Logarithmic;
                vehiclePassBySource.minDistance = 22f;
                vehiclePassBySource.maxDistance = Mathf.Max(30f, vehiclePassByMaxDistance);
                nextVehiclePassByTime = Time.time + Random.Range(vehiclePassByMinInterval,
                    Mathf.Max(vehiclePassByMinInterval, vehiclePassByMaxInterval));
            }
        }

        private void Update()
        {
            foreach (AmbienceLayer layer in layers)
            {
                if (layer == null || layer.source == null) continue;
                float distanceWeight = 1f;
                if (listenerTarget != null && layer.spatialBlend > 0f)
                {
                    float distance = Vector3.Distance(listenerTarget.position, layer.source.transform.position);
                    distanceWeight = 1f - Mathf.Clamp01(distance / Mathf.Max(1f, layer.maxDistance));
                }

                float targetVolume = layer.clip == null ? 0f :
                    layer.volume * masterVolume * AudioCategoryPreferences.GetVolume(AudioCategory.Ambience) * layer.dayNightWeight * distanceWeight;
                layer.source.volume = Mathf.MoveTowards(layer.source.volume, targetVolume,
                    Mathf.Max(0.01f, fadeSpeed) * Time.unscaledDeltaTime);
                if (layer.clip != null && !layer.source.isPlaying) layer.source.Play();
            }

            if (vehiclePassBySource != null && Time.timeScale > 0f &&
                Time.time >= nextVehiclePassByTime && !vehiclePassBySource.isPlaying)
            {
                int index = Random.Range(0, distantVehiclePassByClips.Length);
                AudioClip clip = distantVehiclePassByClips[index];
                if (clip != null)
                    vehiclePassBySource.PlayOneShot(clip,
                        vehiclePassByVolume * masterVolume * AudioCategoryPreferences.GetVolume(AudioCategory.Ambience));
                nextVehiclePassByTime = Time.time + Random.Range(vehiclePassByMinInterval,
                    Mathf.Max(vehiclePassByMinInterval, vehiclePassByMaxInterval));
            }
        }

        public void SetListener(Transform target)
        {
            listenerTarget = target;
        }

        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
        }
    }
}
