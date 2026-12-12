using UnityEngine;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;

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
        [SerializeField] private AudioSource engineLoadSource;
        [SerializeField] private AudioClip engineLoadLoop;
        [SerializeField] private AudioClip engineStartClip;
        [SerializeField, Min(0f)] private float engineVolume = 0.85f;
        [SerializeField] private Vector2 enginePitchRange = new Vector2(0.78f, 1.42f);
        [SerializeField, Min(1f)] private float enginePitchRpmRange = 2200f;

        [Header("Road and drivetrain")]
        [SerializeField] private AudioSource rollingSource;
        [SerializeField] private AudioClip asphaltRollingLoop;
        [SerializeField] private AudioClip dirtRollingLoop;
        [SerializeField] private AudioClip looseSandRollingLoop;
        [SerializeField] private AudioClip gravelRollingLoop;
        [SerializeField] private AudioClip mudRollingLoop;
        [SerializeField] private AudioClip roughRoadImpactClip;
        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioClip gearShiftClip;
        [SerializeField] private AudioClip airBrakeReleaseClip;
        [SerializeField] private AudioClip airBrakeBurstClip;
        [SerializeField] private AudioClip handbrakeClip;
        [SerializeField] private AudioClip hornClip;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.8f;

        [Header("Dump body")]
        [SerializeField] private AudioSource hydraulicSource;
        [SerializeField] private AudioClip hydraulicLoop;
        [SerializeField] private AudioClip sandDischargeClip;
        [SerializeField] private AudioClip aggregateDischargeClip;
        [SerializeField] private AudioClip concreteDischargeClip;
        [SerializeField] private AudioClip mortarDischargeClip;
        [SerializeField, Range(0f, 1f)] private float hydraulicVolume = 0.7f;

        private TruckVehicleController truck;
        private TruckDumpBodyController dumpBody;
        private float previousDumpAngle;
        private bool hasDumpAngleSample;
        private int previousGear;
        private bool previousHandbrake;
        private bool hydraulicCommand;
        private bool externalHydraulicCommand;
        private bool wasBraking;
        private float nextDischargeSoundTime;
        private float nextRoughRoadImpactTime;

        private void Awake()
        {
            truck = GetComponent<TruckVehicleController>();
            dumpBody = GetComponent<TruckDumpBodyController>();
            if (dumpBody != null)
                dumpBody.MaterialDischarged += HandleMaterialDischarged;
            previousGear = truck.CurrentGear;
            EnsureSource(ref engineSource, "Engine Audio");
            EnsureSource(ref engineLoadSource, "Engine Load Audio");
            engineSource.volume = 0f;
            engineLoadSource.volume = 0f;
            EnsureSource(ref rollingSource, "Tyre Audio");
            EnsureSource(ref effectsSource, "Truck Effects Audio");
            EnsureSource(ref hydraulicSource, "Hydraulic Audio");
            ConfigureLoop(engineSource, engineLoop);
            ConfigureLoop(engineLoadSource, engineLoadLoop);
            ConfigureLoop(rollingSource, asphaltRollingLoop);
            ConfigureLoop(hydraulicSource, hydraulicLoop);
            nextRoughRoadImpactTime = Time.time + Random.Range(2f, 4f);
            PlayEngineOneShot(engineStartClip);
        }

        private void Update()
        {
            if (truck == null) return;
            UpdateEngine();
            UpdateRolling();
            UpdateGearAndBrakeEvents();
            UpdateHydraulics();
        }

        private void OnDestroy()
        {
            if (dumpBody != null)
                dumpBody.MaterialDischarged -= HandleMaterialDischarged;
        }

        private void UpdateEngine()
        {
            if (engineSource == null) return;
            if (engineLoop != engineSource.clip)
            {
                engineSource.clip = engineLoop;
                if (engineLoop != null && !engineSource.isPlaying) engineSource.Play();
            }

            if (engineLoadSource != null && engineLoadLoop != engineLoadSource.clip)
            {
                engineLoadSource.Stop();
                engineLoadSource.clip = engineLoadLoop;
                if (engineLoadLoop != null) engineLoadSource.Play();
            }

            float rpm01 = Mathf.InverseLerp(550f, enginePitchRpmRange, truck.EngineRpm);
            float rpmPitch = Mathf.Lerp(enginePitchRange.x, enginePitchRange.y, rpm01);
            engineSource.pitch = rpmPitch;
            float speedLoad = Mathf.Clamp01(truck.SpeedKph / 45f);
            float engineLoad = Mathf.Clamp01(truck.ThrottleInput * 0.82f + speedLoad * 0.18f);
            float categoryVolume = AudioCategoryPreferences.GetVolume(AudioCategory.Engine);
            float baseVolume = engineVolume * categoryVolume;
            engineSource.volume = engineLoop == null ? 0f :
                baseVolume * Mathf.Lerp(1f, 0.28f, engineLoad);
            if (engineLoop != null && !engineSource.isPlaying) engineSource.Play();
            if (engineLoop == null && engineSource.isPlaying) engineSource.Stop();

            if (engineLoadSource != null)
            {
                engineLoadSource.pitch = rpmPitch * 1.015f;
                engineLoadSource.volume = engineLoadLoop == null ? 0f : baseVolume * engineLoad * 0.92f;
                if (engineLoadLoop != null && !engineLoadSource.isPlaying) engineLoadSource.Play();
                if (engineLoadLoop == null && engineLoadSource.isPlaying) engineLoadSource.Stop();
            }
        }

        private void UpdateRolling()
        {
            if (rollingSource == null) return;
            AudioClip selected = null;
            if (truck.SpeedKph >= 2f)
            {
                switch (truck.GetDominantGroundMaterial())
                {
                    case GroundMaterial.Asphalt: selected = asphaltRollingLoop; break;
                    case GroundMaterial.LooseSand: selected = looseSandRollingLoop != null ? looseSandRollingLoop : dirtRollingLoop; break;
                    case GroundMaterial.Gravel: selected = gravelRollingLoop != null ? gravelRollingLoop : dirtRollingLoop; break;
                    case GroundMaterial.Mud: selected = mudRollingLoop != null ? mudRollingLoop : dirtRollingLoop; break;
                    default: selected = dirtRollingLoop; break;
                }
            }
            if (rollingSource.clip != selected)
            {
                rollingSource.Stop();
                rollingSource.clip = selected;
                if (selected != null) rollingSource.Play();
            }
            float rollingSpeed = Mathf.Clamp01(truck.SpeedKph / 35f);
            rollingSource.pitch = Mathf.Lerp(0.88f, 1.24f, rollingSpeed);
            rollingSource.volume = selected == null ? 0f :
                rollingSpeed * 0.65f * AudioCategoryPreferences.GetVolume(AudioCategory.Effects);
            if (selected != null && !rollingSource.isPlaying) rollingSource.Play();

            GroundMaterial ground = truck.GetDominantGroundMaterial();
            bool roughSurface = ground == GroundMaterial.CompactedDirt ||
                ground == GroundMaterial.LooseSand || ground == GroundMaterial.Gravel;
            if (roughSurface && truck.SpeedKph >= 8f && roughRoadImpactClip != null &&
                Time.time >= nextRoughRoadImpactTime)
            {
                PlayOneShot(roughRoadImpactClip);
                nextRoughRoadImpactTime = Time.time + Random.Range(5f, 11f);
            }
        }

        private void UpdateGearAndBrakeEvents()
        {
            if (truck.CurrentGear != previousGear)
            {
                PlayOneShot(gearShiftClip);
                previousGear = truck.CurrentGear;
            }

            bool braking = truck.BrakeInput > 0.12f && truck.SpeedKph > 1f;
            if (truck.IsHandbrakeApplied != previousHandbrake && truck.IsHandbrakeApplied)
                PlayOneShot(handbrakeClip);
            if (braking && !wasBraking && truck.HasPneumaticBrakes)
                PlayOneShot(airBrakeReleaseClip);
            if (wasBraking && !braking && truck.SpeedKph < 1.5f && truck.HasPneumaticBrakes)
                PlayOneShot(airBrakeBurstClip);
            previousHandbrake = truck.IsHandbrakeApplied;
            wasBraking = braking;
        }

        private void UpdateHydraulics()
        {
            if (dumpBody != null)
            {
                float angle = dumpBody.CurrentDumpAngleDegrees;
                bool moving = hasDumpAngleSample && Mathf.Abs(angle - previousDumpAngle) > 0.001f;
                hydraulicCommand = moving || externalHydraulicCommand;
                previousDumpAngle = angle;
                hasDumpAngleSample = true;
            }
            if (hydraulicSource == null) return;
            if (hydraulicCommand && hydraulicLoop != null && !hydraulicSource.isPlaying)
                hydraulicSource.Play();
            if ((!hydraulicCommand || hydraulicLoop == null) && hydraulicSource.isPlaying)
                hydraulicSource.Stop();
            hydraulicSource.volume = hydraulicCommand ? hydraulicVolume * AudioCategoryPreferences.GetVolume(AudioCategory.Effects) : 0f;
        }

        public void SetHydraulicOperation(bool active)
        {
            externalHydraulicCommand = active;
        }

        private void HandleMaterialDischarged(PayloadMaterialType material, float volume)
        {
            if (volume <= 0.0001f || Time.time < nextDischargeSoundTime)
                return;

            AudioClip clip = null;
            switch (material)
            {
                case PayloadMaterialType.Sand: clip = sandDischargeClip; break;
                case PayloadMaterialType.CrushedAggregate: clip = aggregateDischargeClip; break;
                case PayloadMaterialType.Concrete: clip = concreteDischargeClip; break;
                case PayloadMaterialType.MudMortar: clip = mortarDischargeClip; break;
            }

            if (clip == null)
                return;

            PlayOneShot(clip);
            nextDischargeSoundTime = Time.time + Mathf.Clamp(clip.length * 0.88f, 1.25f, 8.5f);
        }

        public void PlayAirBrakeRelease()
        {
            PlayOneShot(airBrakeReleaseClip);
        }

        public void PlayHorn()
        {
            PlayOneShot(hornClip);
        }

        private void PlayEngineOneShot(AudioClip clip)
        {
            if (clip != null && effectsSource != null)
                effectsSource.PlayOneShot(clip, engineVolume * AudioCategoryPreferences.GetVolume(AudioCategory.Engine));
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (clip != null && effectsSource != null)
                effectsSource.PlayOneShot(clip, effectsVolume * AudioCategoryPreferences.GetVolume(AudioCategory.Effects));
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
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3f;
            source.maxDistance = 65f;
            source.playOnAwake = false;
        }
    }
}
