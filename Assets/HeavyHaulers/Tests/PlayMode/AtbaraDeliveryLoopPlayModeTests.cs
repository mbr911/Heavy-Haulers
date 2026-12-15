using System;
using System.Collections;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HeavyHaulers.PlayModeTests
{
    /// <summary>
    /// Play-mode gate for the complete career loop after the hub: accept the starter contract,
    /// load sand at the Atbara supplier, unload at the delivery site, receive the reward,
    /// save the career and read it back the way Continue does.
    /// </summary>
    public sealed class AtbaraDeliveryLoopPlayModeTests
    {
        [UnityTest]
        public IEnumerator StarterContractCanBeLoadedDeliveredPaidAndContinued()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Atbara_Main", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null, "Atbara_Main is not in Build Settings.");
            while (!load.isDone)
                yield return null;

            float settleUntil = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < settleUntil)
                yield return null;

            CompanySaveSystem save = UnityEngine.Object.FindAnyObjectByType<CompanySaveSystem>(FindObjectsInactive.Include);
            CompanyContractBoard board = UnityEngine.Object.FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            TruckGarageSpawnService garage =
                UnityEngine.Object.FindAnyObjectByType<TruckGarageSpawnService>(FindObjectsInactive.Include);
            CompanyCareerBootstrap bootstrap =
                UnityEngine.Object.FindAnyObjectByType<CompanyCareerBootstrap>(FindObjectsInactive.Include);
            Assert.That(save, Is.Not.Null, "The career save is missing from the Atbara scene.");
            Assert.That(board, Is.Not.Null, "The contract board is missing from the Atbara scene.");
            Assert.That(garage, Is.Not.Null, "The garage spawn service is missing from the Atbara scene.");
            Assert.That(bootstrap, Is.Not.Null, "The career bootstrap is missing from the Atbara scene.");
            Assert.That(save.IsInitialized, Is.True, "The career save did not initialize.");
            Assert.That(garage.ActiveTruckInstance, Is.Not.Null, "The MAN TGS 8x4 starter truck did not spawn.");

            DeliveryContractDefinition contract = PickShortestContract(board);
            Assert.That(contract, Is.Not.Null, "The Atbara contract board offers no contract to deliver.");

            // The starter career allows the contract once. A previous test run therefore starts a clean
            // career so the loop test stays repeatable; the completed career is archived, not deleted.
#if UNITY_EDITOR
            if (HasCompleted(save, contract.ContractId))
            {
                SerializedObject bootstrapData = new SerializedObject(bootstrap);
                long startingFunds = bootstrapData.FindProperty("startingFunds").longValue;
                string starterTruckId = bootstrapData.FindProperty("starterTruckId").stringValue;
                Assert.That(save.CreateNewCareerPreservingExisting(startingFunds, starterTruckId,
                        out string archivePath, out string newCareerError), Is.True,
                    "A clean career for the delivery test could not be created: " + newCareerError);
                Assert.That(bootstrap.ReinitializeAfterNewCareer(out string resetError), Is.True,
                    "The career services did not reinitialize after the clean career: " + resetError);
                float resetUntil = Time.realtimeSinceStartup + 10f;
                while (garage.ActiveVehicle == null && Time.realtimeSinceStartup < resetUntil)
                    yield return null;
                Assert.That(garage.ActiveVehicle, Is.Not.Null,
                    "The starter truck did not respawn in the clean career. Archive: " + archivePath);
            }
#endif

            TruckVehicleController truck = garage.ActiveVehicle;
            Assert.That(truck, Is.Not.Null, "The spawned starter truck has no vehicle controller.");
            TruckDumpBodyController dumpBody = truck.GetComponent<TruckDumpBodyController>();
            Assert.That(dumpBody, Is.Not.Null, "The MAN TGS 8x4 starter truck has no dump body controller.");
            Rigidbody body = truck.GetComponent<Rigidbody>();
            Assert.That(body, Is.Not.Null, "The MAN TGS 8x4 starter truck has no Rigidbody.");

            Assert.That(board.TryAccept(contract.ContractId, out string acceptError), Is.True,
                "The starter contract could not be accepted: " + acceptError);
            long fundsBeforeDelivery = save.CompanyFunds;

            MaterialLoadingStation station = FindLoadingStation(contract.RequiredMaterial);
            Assert.That(station, Is.Not.Null,
                "No loading station supplies " + contract.RequiredMaterial + ", so cargo cannot be loaded.");
            ContractDeliveryZone zone = FindDeliveryZone(contract.DeliverySiteId);
            Assert.That(zone, Is.Not.Null,
                "No delivery zone matches the contract site " + contract.DeliverySiteId + ".");

            RigidbodyConstraints originalConstraints = body.constraints;
            float originalTimeScale = Time.timeScale;
            float[] discharged = { 0f };
            Action<PayloadMaterialType, float> onDischarged = (material, volume) =>
            {
                if (material == contract.RequiredMaterial)
                    discharged[0] += volume;
            };

            try
            {
                body.constraints = RigidbodyConstraints.FreezeAll;
                truck.TrySetGear(0);

                PlaceTruck(body, station.GetComponent<Collider>());
                yield return WaitUntil(() => station.IsTruckInsideZone(truck), 8f,
                    "The truck never entered the Atbara supplier loading zone.");

                Assert.That(station.TryLoad(truck, dumpBody, contract.RequiredVolumeCubicMetres,
                        out float loaded, out string loadError), Is.True,
                    "Loading sand failed: " + loadError);
                Assert.That(loaded + 0.01f, Is.GreaterThanOrEqualTo(contract.RequiredVolumeCubicMetres),
                    "Only " + loaded.ToString("0.00") + " m3 was loaded but the contract needs " +
                    contract.RequiredVolumeCubicMetres.ToString("0.00") + " m3.");

                PlaceTruck(body, zone.GetComponent<Collider>());
                yield return null;
                yield return new WaitForFixedUpdate();

                dumpBody.MaterialDischarged += onDischarged;
                Time.timeScale = 6f;
                Assert.That(dumpBody.CanBeginRaise(out string raiseError), Is.True,
                    "The dump body cannot be raised for delivery: " + raiseError);
                dumpBody.SetRaiseCommand(true);
                yield return WaitUntil(
                    () => discharged[0] + 0.01f >= contract.RequiredVolumeCubicMetres, 40f,
                    "Physical unloading did not discharge the required sand volume.");

                dumpBody.SetRaiseCommand(false);
                yield return WaitUntil(() => dumpBody.IsLowered, 20f,
                    "The dump body did not lower after unloading.");

                yield return WaitUntil(() => board.ActiveContract == null, 20f,
                    "The delivery zone did not complete the contract after unloading.");
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                body.constraints = originalConstraints;
                dumpBody.MaterialDischarged -= onDischarged;
            }

            Assert.That(save.CompanyFunds - fundsBeforeDelivery, Is.EqualTo(contract.RewardFunds),
                "The contract reward was not credited to the company funds.");
            Assert.That(save.ActiveContractId, Is.Empty, "The delivered contract is still marked active.");

            Assert.That(garage.SaveCareerStateNow(out string saveError), Is.True,
                "Saving the career after delivery failed: " + saveError);
            Assert.That(CompanySaveFile.TryLoad(save.SavePath, out CompanyCareerSaveData reloaded,
                out string loadCareerError), Is.True, "Continue could not read the saved career: " + loadCareerError);
            Assert.That(reloaded.companyFunds, Is.EqualTo(save.CompanyFunds),
                "The saved career funds do not match the live career after delivery.");
            Assert.That(reloaded.activeContractId, Is.Empty,
                "The saved career still holds the delivered contract, so Continue would replay it.");
        }

        private static DeliveryContractDefinition PickShortestContract(CompanyContractBoard board)
        {
            DeliveryContractDefinition shortest = null;
            foreach (DeliveryContractDefinition candidate in board.AvailableContracts)
            {
                if (candidate == null)
                    continue;
                if (shortest == null || candidate.RequiredVolumeCubicMetres < shortest.RequiredVolumeCubicMetres)
                    shortest = candidate;
            }
            return shortest;
        }

        private static MaterialLoadingStation FindLoadingStation(PayloadMaterialType material)
        {
            foreach (MaterialLoadingStation station in
                     UnityEngine.Object.FindObjectsByType<MaterialLoadingStation>(FindObjectsInactive.Exclude))
                if (station.Material != null && station.Material.MaterialType == material)
                    return station;
            return null;
        }

        private static ContractDeliveryZone FindDeliveryZone(string siteId)
        {
            foreach (ContractDeliveryZone zone in
                     UnityEngine.Object.FindObjectsByType<ContractDeliveryZone>(FindObjectsInactive.Exclude))
                if (string.Equals(zone.DeliverySiteId, siteId, StringComparison.OrdinalIgnoreCase))
                    return zone;
            return null;
        }

        private static void PlaceTruck(Rigidbody body, Collider zone)
        {
            Bounds bounds = zone.bounds;
            body.position = new Vector3(bounds.center.x, bounds.center.y, bounds.center.z);
            body.rotation = Quaternion.identity;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

#if UNITY_EDITOR
        private static bool HasCompleted(CompanySaveSystem save, string contractId)
        {
            foreach (string completed in save.CompletedContractIds)
                if (string.Equals(completed, contractId, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
#endif

        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail(failure);
                yield return null;
            }
        }
    }
}
