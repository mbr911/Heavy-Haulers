using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Gameplay Loop 1 controller for the Atbara_Main scene.
    /// Automates everything around driving: accepts the sand contract, loads sand
    /// automatically while the truck is stopped inside the Atbara Sand Supplier trigger,
    /// unloads automatically while stopped inside the Atbara East Construction Delivery
    /// Site trigger, credits the contract reward (existing board/save logic), saves the
    /// career and repeats the cycle.
    ///
    /// Driving itself stays with the player (touch HUD, or the temporary TEST_ONLY keyboard
    /// driver). Progress is reported in the Console with the [LOOP1] prefix; no Inspector
    /// setup is needed. This component creates itself in Atbara_Main only.
    /// Delete this file (and its .meta) to remove it completely.
    ///
    /// Money: the existing contract reward funds. XP: session-only counter (+100 per
    /// completed cycle, logged); there is no persistent driver-XP save field yet.
    /// A completed contract cannot be accepted again in the same career
    /// (CompanySaveSystem rejects it), so after the first paid cycle the loop keeps
    /// cycling in practice mode (load/unload, no reward) until a New Career is started.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameplayLoop1Controller : MonoBehaviour
    {
        private const string LogPrefix = "[LOOP1] ";
        private const string SandContractId = "atbara-sand-001";
        private const string DeliverySiteId = "atbara-site-east-01";
        private const float StopSpeedKph = 0.5f;
        private const float EmptyVolumeEpsilon = 0.001f;
        private const float TickIntervalSeconds = 0.25f;
        private const float ErrorLogCooldownSeconds = 5f;
        private const long XpPerCompletedCycle = 100L;

        private enum LoopState
        {
            ResolveScene,
            NeedContract,
            GoToSupplier,
            GoToSite,
            Unloading,
            LoweringBody
        }

        private static bool created;

        private LoopState state = LoopState.ResolveScene;
        private float tickTimer;
        private float stateTimer;
        private float nextLogTime;
        private bool waitingLogged;
        private bool wasResolved;
        private bool stateHintLogged;
        private bool stopHintLogged;
        private bool lowerHintLogged;

        private CompanySaveSystem save;
        private CompanyContractBoard board;
        private TruckGarageSpawnService garage;
        private MaterialLoadingStation station;
        private ContractDeliveryZone deliveryZone;
        private TruckVehicleController truck;
        private TruckDumpBodyController dumpBody;

        private DeliveryContractDefinition contract;
        private float targetVolumeCubicMetres = 3f;
        private bool paidCycle;
        private long sessionXp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateForAtbaraMain()
        {
            if (created || !Application.isPlaying)
                return;
            if (SceneManager.GetActiveScene().name != "Atbara_Main")
                return;
            created = true;
            GameObject go = new GameObject("GameplayLoop1Controller");
            DontDestroyOnLoad(go);
            go.AddComponent<GameplayLoop1Controller>();
        }

        private void OnDestroy()
        {
            created = false;
        }

        private void Update()
        {
            tickTimer += Time.unscaledDeltaTime;
            stateTimer += Time.unscaledDeltaTime;
            if (tickTimer < TickIntervalSeconds)
                return;
            tickTimer = 0f;

            bool resolved = ResolveSceneObjects();
            if (!resolved)
            {
                wasResolved = false;
                LogWaitingOnce("Waiting for career save, contract board, sand supplier, delivery site and spawned truck...");
                return;
            }
            if (!wasResolved)
            {
                wasResolved = true;
                waitingLogged = false;
            }

            switch (state)
            {
                case LoopState.NeedContract:
                    TickNeedContract();
                    break;
                case LoopState.GoToSupplier:
                    TickGoToSupplier();
                    break;
                case LoopState.GoToSite:
                    TickGoToSite();
                    break;
                case LoopState.Unloading:
                    TickUnloading();
                    break;
                case LoopState.LoweringBody:
                    TickLoweringBody();
                    break;
                default:
                    SetState(LoopState.NeedContract);
                    break;
            }
        }

        private void TickNeedContract()
        {
            DeliveryContractDefinition active = board.ActiveContract;
            if (active != null)
            {
                if (active.RequiredMaterial != PayloadMaterialType.Sand)
                {
                    LogErrorThrottled("Active contract '" + active.ContractId + "' needs " +
                        active.RequiredMaterial + " but the supplier only stocks Sand. " +
                        "Cancel it in the Hub or finish it first.");
                    return;
                }

                BeginContractCycle(active, true);
                return;
            }

            if (!station.IsInitialized)
            {
                LogErrorThrottled("Sand supplier is not initialized yet; waiting for the career stockpile...");
                return;
            }

            if (board.TryAccept(SandContractId, out string acceptError))
            {
                BeginContractCycle(board.ActiveContract, true);
                return;
            }

            if (acceptError != null && acceptError.IndexOf("already been completed", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                DeliveryContractDefinition sand = FindSandContractDefinition();
                if (sand != null)
                    targetVolumeCubicMetres = sand.RequiredVolumeCubicMetres;
                paidCycle = false;
                Debug.Log(LogPrefix + "Sand contract already completed in this career. " +
                    "Loop 1 continues in practice mode (load/unload, no reward). " +
                    "Start a New Career to earn the reward again.");
                SetState(LoopState.GoToSupplier);
                return;
            }

            LogErrorThrottled("Contract accept failed: " + acceptError);
        }

        private void TickGoToSupplier()
        {
            if (HasSandPayload())
            {
                Debug.Log(LogPrefix + "Truck already carries sand; drive to the Atbara East Construction Delivery Site.");
                SetState(LoopState.GoToSite);
                return;
            }

            if (!station.IsTruckInsideZone(truck))
            {
                stopHintLogged = false;
                lowerHintLogged = false;
                LogStateOnce("Drive to Atbara Sand Supplier (quarry) and stop inside its zone.");
                return;
            }

            if (!station.IsInitialized)
            {
                LogErrorThrottled("Inside the supplier zone, but the stockpile is not initialized yet.");
                return;
            }

            if (truck.SpeedKph > StopSpeedKph)
            {
                if (!stopHintLogged)
                {
                    stopHintLogged = true;
                    Debug.Log(LogPrefix + "Inside Atbara Sand Supplier. Stop the truck to load.");
                }
                return;
            }

            if (!dumpBody.IsLowered)
            {
                if (!lowerHintLogged)
                {
                    lowerHintLogged = true;
                    Debug.Log(LogPrefix + "Lower the dump body fully to load sand.");
                }
                return;
            }

            if (station.TryLoad(truck, dumpBody, targetVolumeCubicMetres, out float loaded, out string error))
            {
                Debug.Log(LogPrefix + "Loaded " + loaded.ToString("0.00") + " m3 of sand at Atbara Sand Supplier. " +
                    "Drive to the Atbara East Construction Delivery Site.");
                SetState(LoopState.GoToSite);
            }
            else
            {
                LogErrorThrottled("Loading failed: " + error);
            }
        }

        private void TickGoToSite()
        {
            if (!HasSandPayload())
            {
                Debug.Log(LogPrefix + "Load is empty; returning to Atbara Sand Supplier.");
                SetState(LoopState.GoToSupplier);
                return;
            }

            if (!IsTruckInsideDeliveryZone())
            {
                stopHintLogged = false;
                LogStateOnce("Drive to the Atbara East Construction Delivery Site and stop inside its zone.");
                return;
            }

            if (truck.SpeedKph > StopSpeedKph)
            {
                if (!stopHintLogged)
                {
                    stopHintLogged = true;
                    Debug.Log(LogPrefix + "Inside the delivery site. Stop the truck to unload.");
                }
                return;
            }

            if (dumpBody.CanBeginRaise(out string reason))
            {
                dumpBody.SetRaiseCommand(true);
                Debug.Log(LogPrefix + "Unloading sand at the Atbara East Construction Delivery Site...");
                SetState(LoopState.Unloading);
            }
            else
            {
                LogErrorThrottled("Cannot raise dump body: " + reason);
            }
        }

        private void TickUnloading()
        {
            if (CurrentPayloadVolume() <= EmptyVolumeEpsilon)
            {
                dumpBody.SetRaiseCommand(false);
                Debug.Log(LogPrefix + "Unload complete. Lowering dump body...");
                SetState(LoopState.LoweringBody);
                return;
            }

            if (stateTimer > 60f)
                LogErrorThrottled("Unloading is taking long; keep the truck stopped inside the delivery site.");
        }

        private void TickLoweringBody()
        {
            if (!dumpBody.IsLowered)
                return;

            bool wasPaidCycle = paidCycle;
            contract = null;
            paidCycle = false;

            sessionXp += XpPerCompletedCycle;
            if (wasPaidCycle)
            {
                Debug.Log(LogPrefix + "Delivery complete. Reward credited: company funds = " +
                    save.CompanyFunds + ". Session XP = " + sessionXp + ".");
            }
            else
            {
                Debug.Log(LogPrefix + "Practice cycle complete (no reward: contract already completed in this career). " +
                    "Session XP = " + sessionXp + ".");
            }

            if (garage.SaveCareerStateNow(out string saveError))
                Debug.Log(LogPrefix + "Career saved.");
            else
                Debug.LogWarning(LogPrefix + "Career save after delivery failed: " + saveError);

            Debug.Log(LogPrefix + "Loop 1 cycle complete. Drive back to Atbara Sand Supplier to repeat.");
            SetState(LoopState.NeedContract);
        }

        private void BeginContractCycle(DeliveryContractDefinition definition, bool isPaidCycle)
        {
            contract = definition;
            paidCycle = isPaidCycle;
            targetVolumeCubicMetres = definition.RequiredVolumeCubicMetres;
            Debug.Log(LogPrefix + "Contract active: " + definition.ContractId + " (" +
                definition.DisplayName + ") - load " +
                targetVolumeCubicMetres.ToString("0.00") + " m3 of " + definition.RequiredMaterial +
                ", reward " + definition.RewardFunds + ".");
            SetState(LoopState.GoToSupplier);
        }

        private bool ResolveSceneObjects()
        {
            if (save == null)
                save = FindAnyObjectByType<CompanySaveSystem>(FindObjectsInactive.Include);
            if (board == null)
                board = FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            if (garage == null)
                garage = FindAnyObjectByType<TruckGarageSpawnService>(FindObjectsInactive.Include);

            if (station == null)
            {
                foreach (MaterialLoadingStation candidate in
                         FindObjectsByType<MaterialLoadingStation>(FindObjectsInactive.Exclude))
                {
                    if (candidate.Material != null &&
                        candidate.Material.MaterialType == PayloadMaterialType.Sand)
                    {
                        station = candidate;
                        break;
                    }
                }
            }

            if (deliveryZone == null)
            {
                foreach (ContractDeliveryZone candidate in
                         FindObjectsByType<ContractDeliveryZone>(FindObjectsInactive.Exclude))
                {
                    if (string.Equals(candidate.DeliverySiteId, DeliverySiteId, StringComparison.OrdinalIgnoreCase))
                    {
                        deliveryZone = candidate;
                        break;
                    }
                }
            }

            TruckVehicleController currentTruck = garage != null ? garage.ActiveVehicle : null;
            if (currentTruck == null)
                currentTruck = FindAnyObjectByType<TruckVehicleController>(FindObjectsInactive.Exclude);
            if (currentTruck != truck)
            {
                truck = currentTruck;
                dumpBody = truck != null ? truck.GetComponent<TruckDumpBodyController>() : null;
            }

            return save != null && save.IsInitialized &&
                   board != null && garage != null &&
                   station != null && deliveryZone != null &&
                   truck != null && dumpBody != null;
        }

        private DeliveryContractDefinition FindSandContractDefinition()
        {
            foreach (DeliveryContractDefinition definition in board.AvailableContracts)
            {
                if (definition != null &&
                    string.Equals(definition.ContractId, SandContractId, StringComparison.OrdinalIgnoreCase))
                    return definition;
            }
            return null;
        }

        private bool IsTruckInsideDeliveryZone()
        {
            Collider zoneCollider = deliveryZone.GetComponent<Collider>();
            return zoneCollider != null && zoneCollider.bounds.Contains(truck.transform.position);
        }

        private float CurrentPayloadVolume()
        {
            return truck.CurrentPayload == null ? 0f : truck.CurrentPayload.volumeCubicMetres;
        }

        private bool HasSandPayload()
        {
            PayloadMassModel payload = truck.CurrentPayload;
            return payload != null && payload.hasMaterialType &&
                   payload.materialType == PayloadMaterialType.Sand &&
                   payload.volumeCubicMetres > EmptyVolumeEpsilon;
        }

        private void SetState(LoopState next)
        {
            state = next;
            stateTimer = 0f;
            stateHintLogged = false;
            stopHintLogged = false;
            lowerHintLogged = false;
        }

        private void LogWaitingOnce(string message)
        {
            if (waitingLogged)
                return;
            waitingLogged = true;
            Debug.Log(LogPrefix + message);
        }

        private void LogStateOnce(string message)
        {
            if (stateHintLogged)
                return;
            stateHintLogged = true;
            Debug.Log(LogPrefix + message);
        }

        private void LogErrorThrottled(string message)
        {
            float now = Time.unscaledTime;
            if (now < nextLogTime)
                return;
            nextLogTime = now + ErrorLogCooldownSeconds;
            Debug.LogWarning(LogPrefix + message);
        }
    }
}


