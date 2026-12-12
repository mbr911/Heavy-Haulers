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
        [SerializeField] private AudioClip[] distantTrafficEventClips = new AudioClip[0];
        [SerializeField, Min(1f)] private float trafficEventMinInterval = 55f;
        [SerializeField, Min(1f)] private float trafficEventMaxInterval = 100f;
        [SerializeField, Range(0f, 1f)] private float trafficEventVolume = 0.12f;
        [SerializeField] private Vector3 trafficEventLocalPosition = new Vector3(95f, 1f, 30f);
        [SerializeField, Min(10f)] private float trafficEventMaxDistance = 220f;

        private AudioSource trafficEventSource;
        private float nextTrafficEventTime;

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

            if (distantTrafficEventClips != null && distantTrafficEventClips.Length > 0)
            {
                GameObject passByObject = new GameObject("Distant Traffic Event");
                passByObject.transform.SetParent(transform, false);
                passByObject.transform.localPosition = trafficEventLocalPosition;
                trafficEventSource = passByObject.AddComponent<AudioSource>();
                trafficEventSource.playOnAwake = false;
                trafficEventSource.volume = 1f;
                trafficEventSource.dopplerLevel = 0f;
                trafficEventSource.spatialBlend = 1f;
                trafficEventSource.rolloffMode = AudioRolloffMode.Logarithmic;
                trafficEventSource.minDistance = 22f;
                trafficEventSource.maxDistance = Mathf.Max(30f, trafficEventMaxDistance);
                nextTrafficEventTime = Time.time + Random.Range(trafficEventMinInterval,
                    Mathf.Max(trafficEventMinInterval, trafficEventMaxInterval));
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

            if (trafficEventSource != null && Time.timeScale > 0f &&
                Time.time >= nextTrafficEventTime && !trafficEventSource.isPlaying)
            {
                int index = Random.Range(0, distantTrafficEventClips.Length);
                AudioClip clip = distantTrafficEventClips[index];
                if (clip != null)
                    trafficEventSource.PlayOneShot(clip,
                        trafficEventVolume * masterVolume * AudioCategoryPreferences.GetVolume(AudioCategory.Ambience));
                nextTrafficEventTime = Time.time + Random.Range(trafficEventMinInterval,
                    Mathf.Max(trafficEventMinInterval, trafficEventMaxInterval));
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
