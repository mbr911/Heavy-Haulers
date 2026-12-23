using System.Collections;
using HeavyHaulers.World;
using UnityEngine;
using HeavyHaulers.Audio;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Presents the available material volume and requests a safe partial/full truck load.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MaterialLoadingStationUI : MonoBehaviour
    {
        [SerializeField] private MaterialLoadingStation loadingStation;
        [SerializeField] private TruckVehicleController activeTruck;
        [SerializeField] private TruckDumpBodyController dumpBody;
        [SerializeField] private Slider requestedVolumeSlider;
        [SerializeField] private Button loadButton;
        [SerializeField] private Text materialStatusText;
        [SerializeField] private Text truckCapacityText;
        [SerializeField] private Text requestedVolumeText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private RoadNavigationTracker navigationTracker;
        [SerializeField] private RoadNetworkCatalog deliveryNavigationCatalog;
        [SerializeField] private string deliveryRouteId = "atbara-delivery-target";

        [Header("Loading audio")]
        [SerializeField] private AudioSource loadingAudioSource;
        [SerializeField] private AudioClip loadingLoopClip;
        [SerializeField] private AudioClip loadingCompleteClip;

        private static readonly Color LimitingCapacityColor = new Color(0.94f, 0.66f, 0.18f, 1f);
        private static readonly Color MutedCapacityColor = new Color(0.68f, 0.63f, 0.55f, 1f);

        private float maximumLoadableVolume;
        private bool interactionReady;
        private bool isLoading;
        private Coroutine loadingRoutine;
        private bool hasSwitchedToDelivery;
        private CompanyContractBoard contractBoard;

        private void Awake()
        {
            if (loadingAudioSource == null)
                loadingAudioSource = GetComponent<AudioSource>();
            if (loadingAudioSource == null)
                loadingAudioSource = gameObject.AddComponent<AudioSource>();
            loadingAudioSource.playOnAwake = false;
            loadingAudioSource.loop = false;
            loadingAudioSource.spatialBlend = 0.8f;
            loadingAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            loadingAudioSource.minDistance = 4f;
            loadingAudioSource.maxDistance = 45f;
        }

        private void StartLoadingAudio()
        {
            if (loadingAudioSource == null || loadingLoopClip == null) return;
            loadingAudioSource.Stop();
            loadingAudioSource.clip = loadingLoopClip;
            loadingAudioSource.loop = true;
            loadingAudioSource.Play();
        }

        private void StopLoadingAudio(bool completed)
        {
            if (loadingAudioSource == null) return;
            loadingAudioSource.Stop();
            loadingAudioSource.loop = false;
            loadingAudioSource.clip = null;
            if (completed && loadingCompleteClip != null)
                loadingAudioSource.PlayOneShot(loadingCompleteClip,
                    0.9f * AudioCategoryPreferences.GetVolume(AudioCategory.Effects));
        }

        private void OnEnable()
        {
            if (requestedVolumeSlider != null)
                requestedVolumeSlider.onValueChanged.AddListener(UpdateRequestedLabel);
            if (loadButton != null)
                loadButton.onClick.AddListener(LoadMaterial);
            Refresh();
        }

        private void OnDisable()
        {
            if (requestedVolumeSlider != null)
                requestedVolumeSlider.onValueChanged.RemoveListener(UpdateRequestedLabel);
            if (loadButton != null)
                loadButton.onClick.RemoveListener(LoadMaterial);
            if (loadingRoutine != null)
                StopCoroutine(loadingRoutine);
            loadingRoutine = null;
            isLoading = false;
            StopLoadingAudio(false);
        }

        public void Configure(MaterialLoadingStation station, TruckVehicleController truck)
        {
            loadingStation = station;
            if (activeTruck != truck)
                hasSwitchedToDelivery = false;
            activeTruck = truck;
            dumpBody = truck == null ? null : truck.GetComponent<TruckDumpBodyController>();
            if (navigationTracker == null)
                navigationTracker = FindAnyObjectByType<RoadNavigationTracker>();
            Refresh();
        }

        public void ConfigureTruck(TruckVehicleController truck)
        {
            if (activeTruck != truck)
                hasSwitchedToDelivery = false;
            activeTruck = truck;
            dumpBody = truck == null ? null : truck.GetComponent<TruckDumpBodyController>();
            Refresh();
        }

        public void Refresh()
        {
            maximumLoadableVolume = 0f;
            interactionReady = false;

            if (loadingStation == null || activeTruck == null || dumpBody == null ||
                loadingStation.Material == null || activeTruck.Profile == null)
            {
                SetText(materialStatusText, "Loading station, material or truck setup is unavailable.");
                SetText(truckCapacityText, string.Empty);
                SetSliderMaximum(0f);
                return;
            }

            if (contractBoard == null)
                contractBoard = FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            string lockReason = string.Empty;
            bool activeContractAllows = contractBoard == null ||
                contractBoard.IsLoadingStationForActiveContract(loadingStation, activeTruck, out lockReason);

            PayloadMaterialDefinition material = loadingStation.Material;
            PayloadMassModel current = activeTruck.CurrentPayload;
            float currentVolume = current == null ? 0f : current.volumeCubicMetres;
            float currentMass = current == null ? 0f : current.MassKg;
            float density = material.BulkDensityKgPerCubicMetre;
            bool payloadCompatible = current == null ||
                (current.HasValidPhysicalValues && current.hasMaterialType &&
                 current.materialType == material.MaterialType);

            TruckPhysicsProfile profile = activeTruck.Profile;
            float bodyCapacity = Mathf.Max(0f, profile.bodyCapacityCubicMetres * profile.bodyFillFactor);
            float remainingBodyVolume = Mathf.Max(0f, bodyCapacity - currentVolume);
            float remainingPayloadMass = Mathf.Max(0f, profile.maxPayloadMassKg - currentMass);
            float maximumByMass = density > 0f ? remainingPayloadMass / density : 0f;

            maximumLoadableVolume = payloadCompatible
                ? Mathf.Min(
                    loadingStation.AvailableVolumeCubicMetres,
                    remainingBodyVolume,
                    maximumByMass)
                : 0f;

            if (!PayloadMassModel.IsFinite(maximumLoadableVolume))
                maximumLoadableVolume = 0f;

            interactionReady = requestedVolumeSlider != null && activeContractAllows &&
                loadingStation.IsTruckInsideZone(activeTruck) &&
                activeTruck.SpeedKph <= loadingStation.MaximumLoadingSpeedKph &&
                dumpBody.IsLowered && maximumLoadableVolume > 0.0001f;

            string reason = string.Empty;
            if (!activeContractAllows)
                reason = lockReason;
            else if (!payloadCompatible)
                reason = "Unload the different/invalid material before loading this material.";
            else if (!loadingStation.IsTruckInsideZone(activeTruck))
                reason = "Move the truck into the loading area.";
            else if (activeTruck.SpeedKph > loadingStation.MaximumLoadingSpeedKph)
                reason = "Stop the truck before loading.";
            else if (!dumpBody.IsLowered)
                reason = "Lower the dump body before loading.";
            else if (maximumLoadableVolume <= 0.0001f)
                reason = "No load available: stockpile empty or truck at capacity.";

            PlayerTextLocalization.Set(materialStatusText,
                "{0} | Stock: {1} m3\\n{2}",
                material.MaterialType.ToString(),
                loadingStation.AvailableVolumeCubicMetres.ToString("0.00"),
                reason);
            float truckLimitByMass = maximumByMass;
            float truckLimitByVolume = remainingBodyVolume;
            float truckOnlyLimit = Mathf.Min(truckLimitByMass, truckLimitByVolume);
            string limitingConstraint;
            if (loadingStation.AvailableVolumeCubicMetres <= truckOnlyLimit + 0.0001f)
                limitingConstraint = "Stockpile limit first";
            else if (Mathf.Abs(truckLimitByMass - truckLimitByVolume) <= 0.0001f)
                limitingConstraint = "Mass and body volume limits are equal";
            else
                limitingConstraint = truckLimitByMass < truckLimitByVolume
                    ? "Limit reached first: mass"
                    : "Limit reached first: body volume";

            PlayerTextLocalization.Set(truckCapacityText,
                "Truck payload: {0} / {1} kg | Body: {2} / {3} m3 | {4}",
                currentMass.ToString("N0"),
                profile.maxPayloadMassKg.ToString("N0"),
                currentVolume.ToString("0.00"),
                bodyCapacity.ToString("0.00"),
                limitingConstraint);
            if (truckCapacityText != null)
                truckCapacityText.color = limitingConstraint == "Stockpile limit first"
                    ? MutedCapacityColor
                    : LimitingCapacityColor;

            SetSliderMaximum(maximumLoadableVolume);
            if (isLoading)
            {
                if (requestedVolumeSlider != null) requestedVolumeSlider.interactable = false;
                if (loadButton != null) loadButton.interactable = false;
            }

            TrySwitchNavigationToDelivery();
        }

        public void LoadMaterial()
        {
            if (isLoading || !interactionReady || loadingStation == null ||
                activeTruck == null || dumpBody == null || requestedVolumeSlider == null)
                return;

            float requestedVolume = requestedVolumeSlider.value;
            if (requestedVolume <= 0.0001f || requestedVolume > maximumLoadableVolume + 0.0001f)
                return;

            loadingRoutine = StartCoroutine(LoadMaterialRoutine(requestedVolume));
        }

        private IEnumerator LoadMaterialRoutine(float requestedVolume)
        {
            isLoading = true;
            StartLoadingAudio();
            if (requestedVolumeSlider != null) requestedVolumeSlider.interactable = false;
            if (loadButton != null) loadButton.interactable = false;

            float secondsPerCubicMetre = GetLoadingSecondsPerCubicMetre(loadingStation.Material.MaterialType);
            float duration = Mathf.Clamp(requestedVolume * secondsPerCubicMetre, 3f, 30f);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (!CanContinueLoading())
                {
                    isLoading = false;
                    StopLoadingAudio(false);
                    loadingRoutine = null;
                    SetText(feedbackText, "Loading cancelled. Keep the truck stopped inside the loading bay.");
                    Refresh();
                    yield break;
                }

                elapsed += Time.deltaTime;
                int percent = Mathf.Clamp(Mathf.RoundToInt(elapsed / duration * 100f), 0, 100);
                PlayerTextLocalization.Set(feedbackText, "Loading material: {0}%",
                    percent.ToString());
                yield return null;
            }

            float loadedVolume;
            string error = string.Empty;
            bool canLoadNow = CanContinueLoading();
            if (canLoadNow && loadingStation.TryLoad(
                activeTruck, dumpBody, requestedVolume,
                out loadedVolume, out error))
            {
                PlayerTextLocalization.Set(feedbackText, "Loaded {0} m3 of {1}.",
                    loadedVolume.ToString("0.00"), loadingStation.Material.MaterialType.ToString());
            }
            else
            {
                SetText(feedbackText, CanContinueLoading()
                    ? error
                    : "Loading cancelled because the truck left the loading bay or started moving.");
            }

            isLoading = false;
            StopLoadingAudio(canLoadNow && string.IsNullOrEmpty(error));
            loadingRoutine = null;
            Refresh();
        }

        private bool CanContinueLoading()
        {
            if (contractBoard == null)
                contractBoard = FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            bool activeContractAllows = contractBoard == null ||
                contractBoard.IsLoadingStationForActiveContract(loadingStation, activeTruck, out _);

            return loadingStation != null && activeTruck != null && dumpBody != null && activeContractAllows &&
                loadingStation.IsTruckInsideZone(activeTruck) &&
                activeTruck.SpeedKph <= loadingStation.MaximumLoadingSpeedKph &&
                dumpBody.IsLowered;
        }

        private void TrySwitchNavigationToDelivery()
        {
            if (hasSwitchedToDelivery || activeTruck == null || deliveryNavigationCatalog == null)
                return;

            if (contractBoard == null)
                contractBoard = FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            DeliveryContractDefinition contract = contractBoard != null ? contractBoard.ActiveContract : null;
            PayloadMassModel payload = activeTruck.CurrentPayload;
            if (contract == null || !contractBoard.IsLoadingStationForActiveContractMaterial(loadingStation) ||
                payload == null || !payload.hasMaterialType ||
                payload.materialType != contract.RequiredMaterial ||
                payload.volumeCubicMetres + 0.0001f < contract.RequiredVolumeCubicMetres)
                return;

            if (navigationTracker == null)
                navigationTracker = FindAnyObjectByType<RoadNavigationTracker>();
            if (navigationTracker == null)
                return;

            navigationTracker.SetNetworkAndDestination(deliveryNavigationCatalog, deliveryRouteId);
            NavigationMinimapHUD minimap = FindAnyObjectByType<NavigationMinimapHUD>();
            if (minimap != null)
                minimap.Configure(navigationTracker, deliveryNavigationCatalog, activeTruck.transform);

            // Once loaded, route the truck to the delivery site.
            // SetDestination takes a route id, not a world position.
            RoadNavigationTracker tracker = FindFirstObjectByType<RoadNavigationTracker>();
            ContractDeliveryZone delivery = FindFirstObjectByType<ContractDeliveryZone>();
            if (tracker != null && delivery != null)
                tracker.SetDestination(deliveryRouteId);

            hasSwitchedToDelivery = true;
        }

        private static float GetLoadingSecondsPerCubicMetre(PayloadMaterialType type)
        {
            switch (type)
            {
                case PayloadMaterialType.Sand: return 4f;
                case PayloadMaterialType.Concrete: return 6f;
                case PayloadMaterialType.CrushedAggregate: return 5f;
                case PayloadMaterialType.MudMortar: return 4.5f;
                default: return 5f;
            }
        }

        private void SetSliderMaximum(float maximum)
        {
            if (requestedVolumeSlider == null)
                return;

            requestedVolumeSlider.minValue = 0f;
            maximum = PayloadMassModel.IsFinite(maximum) ? Mathf.Max(0f, maximum) : 0f;
            requestedVolumeSlider.maxValue = maximum;
            requestedVolumeSlider.SetValueWithoutNotify(maximum);
            requestedVolumeSlider.interactable = interactionReady && maximum > 0.0001f;
            UpdateRequestedLabel(requestedVolumeSlider.value);
        }

        private void UpdateRequestedLabel(float volume)
        {
            PlayerTextLocalization.Set(requestedVolumeText, "Requested: {0} m3",
                Mathf.Max(0f, volume).ToString("0.00"));
            if (loadButton != null)
                loadButton.interactable = !isLoading && interactionReady && volume > 0.0001f &&
                    volume <= maximumLoadableVolume + 0.0001f;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, value);
        }
    }
}