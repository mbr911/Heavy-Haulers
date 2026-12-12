using UnityEngine;
using HeavyHaulers.Vehicle;

namespace HeavyHaulers.Audio
{
    /// <summary>
    /// Layered vehicle audio driven by live truck telemetry. Audio clips are assigned by the Unity authoring workflow.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TruckVehicleController))]
    public sealed class TruckAudioController : MonoBehaviour
    {
        [Header("Engine")]
        [SerializeField] private AudioSource engineSource;
        [SerializeField] private AudioClip engineLoop;
        [SerializeField, Min(0f)] private float engineVolume = 0.85f;
        [SerializeField] private Vector2 enginePitchRange = new Vector2(0.78f, 1.42f);
        [SerializeField, Min(1f)] private float enginePitchRpmRange = 2200f;

        [Header("Road and drivetrain")]
        [SerializeField] private AudioSource rollingSource;
        [SerializeField] private AudioClip asphaltRollingLoop;
        [SerializeField] private AudioClip dirtRollingLoop;
        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioClip gearShiftClip;
        [SerializeField] private AudioClip airBrakeReleaseClip;
        [SerializeField] private AudioClip handbrakeClip;
        [SerializeField] private AudioClip hornClip;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.8f;

        [Header("Dump body")]
        [SerializeField] private AudioSource hydraulicSource;
        [SerializeField] private AudioClip hydraulicLoop;
        [SerializeField, Range(0f, 1f)] private float hydraulicVolume = 0.7f;

        private TruckVehicleController truck;
        private int previousGear;
        private bool previousHandbrake;
        private bool hydraulicCommand;
        private bool wasBraking;

        private void Awake()
        {
            truck = GetComponent<TruckVehicleController>();
            previousGear = truck.CurrentGear;
            EnsureSource(ref engineSource, "Engine Audio");
            EnsureSource(ref rollingSource, "Tyre Audio");
            EnsureSource(ref effectsSource, "Truck Effects Audio");
            EnsureSource(ref hydraulicSource, "Hydraulic Audio");
            ConfigureLoop(engineSource, engineLoop);
            ConfigureLoop(rollingSource, asphaltRollingLoop);
            ConfigureLoop(hydraulicSource, hydraulicLoop);
        }

        private void Update()
        {
            if (truck == null) return;
            UpdateEngine();
            UpdateRolling();
            UpdateGearAndBrakeEvents();
            UpdateHydraulics();
        }

        private void UpdateEngine()
        {
            if (engineSource == null) return;
            if (engineLoop != engineSource.clip)
            {
                engineSource.clip = engineLoop;
                if (engineLoop != null && !engineSource.isPlaying) engineSource.Play();
            }

            float rpm01 = Mathf.InverseLerp(550f, enginePitchRpmRange, truck.EngineRpm);
            engineSource.pitch = Mathf.Lerp(enginePitchRange.x, enginePitchRange.y, rpm01);
            float speedLoad = Mathf.InverseLerp(0f, 1f, Mathf.Clamp01(truck.SpeedKph / 45f));
            engineSource.volume = engineLoop == null ? 0f : engineVolume * Mathf.Lerp(0.72f, 1f, speedLoad);
            if (engineLoop != null && !engineSource.isPlaying) engineSource.Play();
            if (engineLoop == null && engineSource.isPlaying) engineSource.Stop();
        }

        private void UpdateRolling()
        {
            if (rollingSource == null) return;
            AudioClip selected = truck.SpeedKph < 2f ? null :
                (truck.SpeedKph > 0f ? (asphaltRollingLoop != null ? asphaltRollingLoop : dirtRollingLoop) : null);
            if (rollingSource.clip != selected)
            {
                rollingSource.Stop();
                rollingSource.clip = selected;
                if (selected != null) rollingSource.Play();
            }
            rollingSource.volume = selected == null ? 0f :
                Mathf.Clamp01(truck.SpeedKph / 35f) * 0.65f;
            if (selected != null && !rollingSource.isPlaying) rollingSource.Play();
        }

        private void UpdateGearAndBrakeEvents()
        {
            if (truck.CurrentGear != previousGear)
            {
                PlayOneShot(gearShiftClip);
                previousGear = truck.CurrentGear;
            }

            bool braking = truck.SpeedKph > 1f && truck.EngineRpm > 0f &&
                truck.IsHandbrakeApplied;
            if (truck.IsHandbrakeApplied != previousHandbrake && truck.IsHandbrakeApplied)
                PlayOneShot(handbrakeClip);
            if (braking && !wasBraking)
                PlayOneShot(airBrakeReleaseClip);
            previousHandbrake = truck.IsHandbrakeApplied;
            wasBraking = braking;
        }

        private void UpdateHydraulics()
        {
            if (hydraulicSource == null) return;
            if (hydraulicCommand && hydraulicLoop != null && !hydraulicSource.isPlaying)
                hydraulicSource.Play();
            if ((!hydraulicCommand || hydraulicLoop == null) && hydraulicSource.isPlaying)
                hydraulicSource.Stop();
            hydraulicSource.volume = hydraulicCommand ? hydraulicVolume : 0f;
        }

        public void SetHydraulicOperation(bool active)
        {
            hydraulicCommand = active;
        }

        public void PlayAirBrakeRelease()
        {
            PlayOneShot(airBrakeReleaseClip);
        }

        public void PlayHorn()
        {
            PlayOneShot(hornClip);
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (clip != null && effectsSource != null)
                effectsSource.PlayOneShot(clip, effectsVolume);
        }

        private static void ConfigureLoop(AudioSource source, AudioClip clip)
        {
            if (source == null) return;
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            if (clip != null) source.Play();
        }

        private void EnsureSource(ref AudioSource source, string sourceName)
        {
            if (source != null) return;
            Transform child = transform.Find(sourceName);
            GameObject sourceObject = child == null ? new GameObject(sourceName) : child.gameObject;
            if (child == null) sourceObject.transform.SetParent(transform, false);
            source = sourceObject.GetComponent<AudioSource>();
            if (source == null) source = sourceObject.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3f;
            source.maxDistance = 65f;
            source.playOnAwake = false;
        }
    }
}
