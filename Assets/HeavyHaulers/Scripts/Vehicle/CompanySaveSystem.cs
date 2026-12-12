using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class OwnedTruckSaveData
    {
        public string ownershipId;
        public string truckId;
        public long acquisitionCost;
        public long acquiredAtUnixSeconds;
        public string vehicleStateJson;
    }

    [Serializable]
    public sealed class MaterialStockpileSaveData
    {
        public string stockpileId;
        public PayloadMaterialType materialType;
        public float availableVolumeCubicMetres;
    }

    [Serializable]
    public sealed class TruckMaintenanceRecordSaveData
    {
        public string recordId;
        public string ownershipId;
        public string truckId;
        public long servicedAtUnixSeconds;
        public bool repairedEngine;
        public bool repairedClutch;
        public float engineWearBefore01;
        public float clutchWearBefore01;
        public long costFundUnits;
    }

    [Serializable]
    public sealed class WorkSiteMaterialDeliverySaveData
    {
        public string siteId;
        public PayloadMaterialType materialType;
        public float deliveredVolumeCubicMetres;
        public int completedDeliveryCount;
    }

    [Serializable]
    public sealed class CompanyCareerSaveData
    {
        public int schemaVersion = 7;
        public long companyFunds;
        public string activeTruckOwnershipId;
        public List<OwnedTruckSaveData> ownedTrucks = new List<OwnedTruckSaveData>();
        public string activeContractId;
        public long activeContractAcceptedAtUnixSeconds;
        public List<string> completedContractIds = new List<string>();
        public List<MaterialStockpileSaveData> materialStockpiles = new List<MaterialStockpileSaveData>();
        public List<TruckMaintenanceRecordSaveData> truckMaintenanceRecords = new List<TruckMaintenanceRecordSaveData>();
        public List<WorkSiteMaterialDeliverySaveData> workSiteMaterialDeliveries = new List<WorkSiteMaterialDeliverySaveData>();
        public List<string> completedSiteDeliveryContractIds = new List<string>();
        public float activeContractDeliveredVolumeCubicMetres;
        public PayloadMaterialType activeContractDeliveredMaterialType;
        public bool activeContractHasDeliveredMaterial;
    }

    public static class CompanySaveFile
    {
        public const int CurrentSchemaVersion = 7;
        private const string BackupSuffix = ".bak";

        public static bool TrySave(string path, CompanyCareerSaveData data, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Save path is empty.";
                return false;
            }

            if (!Validate(data, out error))
                return false;

            string directory = Path.GetDirectoryName(path);
            string temporaryPath = path + ".tmp";
            string backupPath = path + BackupSuffix;
            string displacedPath = path + ".previous";

            try
            {
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(data, true);
                byte[] jsonBytes = System.Text.Encoding.UTF8.GetBytes(json);
                using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(jsonBytes, 0, jsonBytes.Length);
                    stream.Flush(true);
                }

                // Only promote a primary save to backup after it passes the same validation as a load.
                if (File.Exists(path) && TryLoadSingle(path, out _, out _))
                {
                    string backupTemporaryPath = backupPath + ".tmp";
                    try
                    {
                        File.Copy(path, backupTemporaryPath, true);
                        using (var backupStream = new FileStream(
                            backupTemporaryPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                            backupStream.Flush(true);

                        if (!TryLoadSingle(backupTemporaryPath, out _, out string backupValidationError))
                            throw new IOException("Existing career save could not be validated for backup: " + backupValidationError);

                        if (File.Exists(backupPath))
                            File.Delete(backupPath);
                        File.Move(backupTemporaryPath, backupPath);
                    }
                    finally
                    {
                        if (File.Exists(backupTemporaryPath))
                            File.Delete(backupTemporaryPath);
                    }
                }

                if (File.Exists(displacedPath))
                    File.Delete(displacedPath);
                if (File.Exists(path))
                    File.Move(path, displacedPath);

                try
                {
                    File.Move(temporaryPath, path);
                }
                catch
                {
                    if (!File.Exists(path) && File.Exists(displacedPath))
                        File.Move(displacedPath, path);
                    throw;
                }

                if (!TryLoadSingle(path, out _, out string writtenSaveError))
                    throw new IOException("Written career save failed verification: " + writtenSaveError);

                if (File.Exists(displacedPath))
                    File.Delete(displacedPath);

                return true;
            }
            catch (Exception exception)
            {
                error = "Could not write career save: " + exception.Message;
                try
                {
                    if (File.Exists(displacedPath))
                    {
                        if (File.Exists(path))
                            File.Delete(path);
                        File.Move(displacedPath, path);
                    }
                    else if (File.Exists(path) && !TryLoadSingle(path, out _, out _) &&
                             File.Exists(backupPath) && TryLoadSingle(backupPath, out _, out _))
                    {
                        File.Delete(path);
                        File.Copy(backupPath, path, true);
                    }
                    else if (!File.Exists(path) && File.Exists(backupPath) &&
                             TryLoadSingle(backupPath, out _, out _))
                    {
                        File.Copy(backupPath, path, true);
                    }
                }
                catch (Exception recoveryException)
                {
                    error += " Backup recovery also failed: " + recoveryException.Message;
                }

                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
                catch (Exception)
                {
                    // A stale temporary file is ignored by the loader.
                }
            }
        }

        public static bool TryLoad(string path, out CompanyCareerSaveData data, out string error)
        {
            data = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Save path is empty.";
                return false;
            }

            string backupPath = path + BackupSuffix;
            string primaryError = string.Empty;

            if (TryLoadSingle(path, out data, out primaryError))
                return true;

            // A save from a newer game build must never be silently replaced by an older backup.
            if (primaryError.StartsWith("Unsupported career save schema version:", StringComparison.Ordinal))
            {
                error = primaryError;
                return false;
            }

            if (File.Exists(backupPath))
            {
                if (TryLoadSingle(backupPath, out data, out string backupError))
                {
                    error = "Primary save was unavailable; recovered the last backup. " + primaryError;
                    return true;
                }

                error = primaryError + " Backup is also unavailable: " + backupError;
                return false;
            }

            error = primaryError;
            return false;
        }

        public static bool Validate(CompanyCareerSaveData data, out string error)
        {
            error = string.Empty;
            if (data == null)
            {
                error = "Career save data is null.";
                return false;
            }

            if (data.schemaVersion != CurrentSchemaVersion)
            {
                error = "Unsupported career save schema version: " + data.schemaVersion;
                return false;
            }

            if (data.companyFunds < 0)
            {
                error = "Company funds cannot be negative.";
                return false;
            }

            if (data.ownedTrucks == null)
            {
                error = "Owned-truck collection is missing.";
                return false;
            }

            if (data.completedContractIds == null)
            {
                error = "Completed-contract collection is missing.";
                return false;
            }

            if (data.materialStockpiles == null)
            {
                error = "Material stockpile collection is missing.";
                return false;
            }

            if (data.truckMaintenanceRecords == null)
            {
                error = "Truck maintenance history collection is missing.";
                return false;
            }

            if (data.workSiteMaterialDeliveries == null || data.completedSiteDeliveryContractIds == null)
            {
                error = "Work-site material delivery collections are missing.";
                return false;
            }

            var stockpileIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.materialStockpiles.Count; i++)
            {
                MaterialStockpileSaveData stockpile = data.materialStockpiles[i];
                if (stockpile == null || string.IsNullOrWhiteSpace(stockpile.stockpileId) ||
                    stockpile.stockpileId != stockpile.stockpileId.Trim() ||
                    !stockpileIds.Add(stockpile.stockpileId) ||
                    !Enum.IsDefined(typeof(PayloadMaterialType), stockpile.materialType) ||
                    !PayloadMassModel.IsFinite(stockpile.availableVolumeCubicMetres) ||
                    stockpile.availableVolumeCubicMetres < 0f)
                {
                    error = "Material stockpile record " + i + " is invalid or duplicated.";
                    return false;
                }
            }

            var completedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.completedContractIds.Count; i++)
            {
                string completedId = data.completedContractIds[i];
                if (string.IsNullOrWhiteSpace(completedId) || !completedIds.Add(completedId))
                {
                    error = "Completed-contract IDs must be non-empty and unique.";
                    return false;
                }
            }

            bool hasActiveContract = !string.IsNullOrWhiteSpace(data.activeContractId);
            if (data.activeContractAcceptedAtUnixSeconds < 0 ||
                (!hasActiveContract && data.activeContractAcceptedAtUnixSeconds != 0))
            {
                error = "Active-contract acceptance timestamp is invalid.";
                return false;
            }

            if (!PayloadMassModel.IsFinite(data.activeContractDeliveredVolumeCubicMetres) ||
                data.activeContractDeliveredVolumeCubicMetres < 0f ||
                (data.activeContractHasDeliveredMaterial &&
                 !Enum.IsDefined(typeof(PayloadMaterialType), data.activeContractDeliveredMaterialType)) ||
                (data.activeContractDeliveredVolumeCubicMetres > 0f && !data.activeContractHasDeliveredMaterial) ||
                (!hasActiveContract && (data.activeContractDeliveredVolumeCubicMetres > 0f ||
                                        data.activeContractHasDeliveredMaterial)))
            {
                error = "Active-contract delivery progress is invalid.";
                return false;
            }

            if (hasActiveContract && completedIds.Contains(data.activeContractId))
            {
                error = "An active contract cannot already be marked completed.";
                return false;
            }

            var siteDeliveryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.completedSiteDeliveryContractIds.Count; i++)
            {
                string contractId = data.completedSiteDeliveryContractIds[i];
                if (string.IsNullOrWhiteSpace(contractId) || !siteDeliveryIds.Add(contractId) ||
                    !completedIds.Contains(contractId))
                {
                    error = "Completed work-site delivery contract IDs must be unique and refer to completed contracts.";
                    return false;
                }
            }

            var siteMaterialKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.workSiteMaterialDeliveries.Count; i++)
            {
                WorkSiteMaterialDeliverySaveData delivery = data.workSiteMaterialDeliveries[i];
                string key = delivery == null ? string.Empty : delivery.siteId + "|" + (int)delivery.materialType;
                if (delivery == null || string.IsNullOrWhiteSpace(delivery.siteId) ||
                    delivery.siteId != delivery.siteId.Trim() ||
                    !Enum.IsDefined(typeof(PayloadMaterialType), delivery.materialType) ||
                    !siteMaterialKeys.Add(key) ||
                    !PayloadMassModel.IsFinite(delivery.deliveredVolumeCubicMetres) ||
                    delivery.deliveredVolumeCubicMetres <= 0f || delivery.completedDeliveryCount <= 0)
                {
                    error = "Work-site material delivery record " + i + " is invalid or duplicated.";
                    return false;
                }
            }

            var ownershipIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool activeTruckFound = string.IsNullOrWhiteSpace(data.activeTruckOwnershipId);

            for (int i = 0; i < data.ownedTrucks.Count; i++)
            {
                OwnedTruckSaveData truck = data.ownedTrucks[i];
                if (truck == null || string.IsNullOrWhiteSpace(truck.ownershipId) ||
                    string.IsNullOrWhiteSpace(truck.truckId))
                {
                    error = "Owned-truck record " + i + " is incomplete.";
                    return false;
                }

                if (!ownershipIds.Add(truck.ownershipId))
                {
                    error = "Duplicate truck ownership ID: " + truck.ownershipId;
                    return false;
                }

                if (!TruckFleetSpecifications.TryGet(truck.truckId, out _))
                {
                    error = "Unknown fleet truck ID: " + truck.truckId;
                    return false;
                }

                if (truck.acquisitionCost < 0)
                {
                    error = "Truck acquisition cost cannot be negative.";
                    return false;
                }

                if (string.Equals(truck.ownershipId, data.activeTruckOwnershipId,
                    StringComparison.OrdinalIgnoreCase))
                    activeTruckFound = true;
            }

            if (!activeTruckFound)
            {
                error = "Active truck ID does not belong to the owned fleet.";
                return false;
            }

            var maintenanceRecordIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.truckMaintenanceRecords.Count; i++)
            {
                TruckMaintenanceRecordSaveData record = data.truckMaintenanceRecords[i];
                if (record == null || string.IsNullOrWhiteSpace(record.recordId) ||
                    !maintenanceRecordIds.Add(record.recordId) ||
                    string.IsNullOrWhiteSpace(record.ownershipId) ||
                    !TruckFleetSpecifications.TryGet(record.truckId, out _) ||
                    record.servicedAtUnixSeconds <= 0L ||
                    (!record.repairedEngine && !record.repairedClutch) ||
                    !PayloadMassModel.IsFinite(record.engineWearBefore01) ||
                    record.engineWearBefore01 < 0f || record.engineWearBefore01 > 1f ||
                    !PayloadMassModel.IsFinite(record.clutchWearBefore01) ||
                    record.clutchWearBefore01 < 0f || record.clutchWearBefore01 > 1f ||
                    record.costFundUnits <= 0L)
                {
                    error = "Truck maintenance history record " + i + " is invalid.";
                    return false;
                }
            }

            return true;
        }

        private static bool TryLoadSingle(
            string path, out CompanyCareerSaveData data, out string error)
        {
            data = null;
            error = string.Empty;
            if (!File.Exists(path))
            {
                error = "Save file does not exist: " + path;
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<CompanyCareerSaveData>(File.ReadAllText(path));
                if (data != null && data.schemaVersion == 1)
                {
                    // Version 1 saves had no contract state; preserve all existing career data.
                    data.schemaVersion = 2;
                    data.activeContractId = string.Empty;
                    data.activeContractAcceptedAtUnixSeconds = 0L;
                    data.completedContractIds = new List<string>();
                }

                if (data != null && data.schemaVersion == 2)
                {
                    // Version 2 saves had no persistent material stockpiles.
                    data.schemaVersion = 3;
                    data.materialStockpiles = new List<MaterialStockpileSaveData>();
                }

                if (data != null && data.schemaVersion == 3)
                {
                    // Version 3 saves had no active-contract delivery progress.
                    data.schemaVersion = 4;
                    data.activeContractDeliveredVolumeCubicMetres = 0f;
                    data.activeContractDeliveredMaterialType = default;
                    data.activeContractHasDeliveredMaterial = false;
                }

                if (data != null && data.schemaVersion == 4)
                {
                    // Version 4 saves stored vehicle state separately; migrate with an empty central state.
                    data.schemaVersion = 5;
                    if (data.ownedTrucks != null)
                    {
                        for (int i = 0; i < data.ownedTrucks.Count; i++)
                        {
                            if (data.ownedTrucks[i] != null)
                                data.ownedTrucks[i].vehicleStateJson = string.Empty;
                        }
                    }
                }

                if (data != null && data.schemaVersion == 5)
                {
                    // Version 5 saves did not retain per-truck maintenance history.
                    data.schemaVersion = 6;
                    data.truckMaintenanceRecords = new List<TruckMaintenanceRecordSaveData>();
                }

                if (data != null && data.schemaVersion == 6)
                {
                    // Version 6 saves did not retain cumulative material deliveries by work site.
                    data.schemaVersion = CurrentSchemaVersion;
                    data.workSiteMaterialDeliveries = new List<WorkSiteMaterialDeliverySaveData>();
                    data.completedSiteDeliveryContractIds = new List<string>();
                }

                if (!Validate(data, out error))
                {
                    data = null;
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                data = null;
                error = "Could not read career save: " + exception.Message;
                return false;
            }
        }
    }

    [DisallowMultipleComponent]
    public sealed class CompanySaveSystem : MonoBehaviour
    {
        public event Func<bool> BeforeSaveRequested;
        private bool dispatchingBeforeSave;

        [SerializeField] private string saveFileName = "heavy-haulers-career.json";
        [SerializeField, HideInInspector] private string saveDirectoryOverride;

        private CompanyCareerSaveData data;
        private float lastSuccessfulLifecycleSaveRealtime = -10f;

        public event Action<long, string, string> FundsTransactionCommitted;
        public event Action<string, PayloadMaterialType, float, int> WorkSiteMaterialDeliveryCommitted;

        public bool IsInitialized => data != null;
        public long CompanyFunds => data == null ? 0L : data.companyFunds;
        public string ActiveTruckOwnershipId => data == null ? string.Empty : data.activeTruckOwnershipId;
        public string ActiveContractId => data == null ? string.Empty : data.activeContractId;
        public long ActiveContractAcceptedAtUnixSeconds =>
            data == null ? 0L : data.activeContractAcceptedAtUnixSeconds;
        public IReadOnlyList<string> CompletedContractIds =>
            data == null ? Array.Empty<string>() : data.completedContractIds;
        public IReadOnlyList<MaterialStockpileSaveData> MaterialStockpiles =>
            data == null ? Array.Empty<MaterialStockpileSaveData>() : data.materialStockpiles;
        public IReadOnlyList<TruckMaintenanceRecordSaveData> TruckMaintenanceRecords =>
            data == null ? Array.Empty<TruckMaintenanceRecordSaveData>() : data.truckMaintenanceRecords;
        public IReadOnlyList<WorkSiteMaterialDeliverySaveData> WorkSiteMaterialDeliveries =>
            data == null ? Array.Empty<WorkSiteMaterialDeliverySaveData>() : data.workSiteMaterialDeliveries;
        public float ActiveContractDeliveredVolumeCubicMetres =>
            data == null ? 0f : data.activeContractDeliveredVolumeCubicMetres;
        public PayloadMaterialType ActiveContractDeliveredMaterialType =>
            data == null ? default : data.activeContractDeliveredMaterialType;
        public bool ActiveContractHasDeliveredMaterial =>
            data != null && data.activeContractHasDeliveredMaterial;
        public IReadOnlyList<OwnedTruckSaveData> OwnedTrucks =>
            data == null ? Array.Empty<OwnedTruckSaveData>() : data.ownedTrucks;

        public string SavePath => Path.Combine(
            string.IsNullOrWhiteSpace(saveDirectoryOverride) ? Application.persistentDataPath : saveDirectoryOverride,
            SanitizeFileName(saveFileName));

        public bool Load(out string error)
        {
            if (!CompanySaveFile.TryLoad(SavePath, out data, out error))
                return false;

            if (!string.IsNullOrEmpty(error))
                Debug.LogWarning("[CompanySave] " + error, this);
            return true;
        }

        public bool CreateNewCareerPreservingExisting(
            long startingFunds, string starterTruckId, out string archivePath, out string error)
        {
            archivePath = string.Empty;
            error = string.Empty;

            if (startingFunds < 0L)
            {
                error = "Starting funds cannot be negative.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(starterTruckId) &&
                !TruckFleetSpecifications.TryGet(starterTruckId, out _))
            {
                error = "Starter truck is not part of the approved launch fleet.";
                return false;
            }

            if (!PrepareForMutation(out error))
                return false;

            string primaryPath = SavePath;
            string backupPath = primaryPath + ".bak";
            bool hasPrimary = File.Exists(primaryPath);
            bool hasBackup = File.Exists(backupPath);
            if (!hasPrimary && !hasBackup)
                return CreateNewCareer(startingFunds, starterTruckId, out error);

            string archiveBasePath = primaryPath + ".archive-" + DateTime.UtcNow.Ticks;
            int suffix = 1;
            while (File.Exists(archiveBasePath) || File.Exists(archiveBasePath + ".bak"))
            {
                archiveBasePath = primaryPath + ".archive-" + DateTime.UtcNow.Ticks + "-" + suffix;
                suffix++;
            }

            bool movedPrimary = false;
            bool movedBackup = false;
            bool creationAttempted = false;
            try
            {
                if (hasPrimary)
                {
                    File.Move(primaryPath, archiveBasePath);
                    movedPrimary = true;
                }

                if (hasBackup)
                {
                    File.Move(backupPath, archiveBasePath + ".bak");
                    movedBackup = true;
                }

                data = null;
                creationAttempted = true;
                if (CreateNewCareer(startingFunds, starterTruckId, out error))
                {
                    archivePath = archiveBasePath;
                    return true;
                }

                string creationError = error;
                string restoreError = RestoreArchivedCareer(
                    archiveBasePath, movedPrimary, movedBackup, true);
                error = creationError;
                if (!string.IsNullOrEmpty(restoreError))
                    error += " Previous career remains archived at " + archiveBasePath +
                             ". Restore failed: " + restoreError;
                return false;
            }
            catch (Exception exception)
            {
                string restoreError = RestoreArchivedCareer(
                    archiveBasePath, movedPrimary, movedBackup, creationAttempted);
                error = "Could not create a new career safely: " + exception.Message;
                if (!string.IsNullOrEmpty(restoreError))
                    error += " Previous career remains archived at " + archiveBasePath +
                             ". Restore failed: " + restoreError;
                return false;
            }
        }

        private string RestoreArchivedCareer(
            string archiveBasePath, bool movedPrimary, bool movedBackup, bool removeNewSaveFiles)
        {
            try
            {
                if (removeNewSaveFiles)
                {
                    if (File.Exists(SavePath))
                        File.Delete(SavePath);
                    if (File.Exists(SavePath + ".bak"))
                        File.Delete(SavePath + ".bak");
                }

                if (movedPrimary && File.Exists(archiveBasePath))
                    File.Move(archiveBasePath, SavePath);
                if (movedBackup && File.Exists(archiveBasePath + ".bak"))
                    File.Move(archiveBasePath + ".bak", SavePath + ".bak");

                if (removeNewSaveFiles || movedPrimary || movedBackup)
                    data = null;
                return string.Empty;
            }
            catch (Exception exception)
            {
                return exception.Message;
            }
        }

        public bool CreateNewCareer(long startingFunds, string starterTruckId, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (File.Exists(SavePath) || File.Exists(SavePath + ".bak"))
            {
                error = "A career save already exists. Load it or explicitly remove it before creating a new career.";
                return false;
            }

            if (startingFunds < 0)
            {
                error = "Starting funds cannot be negative.";
                return false;
            }

            data = new CompanyCareerSaveData
            {
                schemaVersion = CompanySaveFile.CurrentSchemaVersion,
                companyFunds = startingFunds,
                activeTruckOwnershipId = string.Empty,
                ownedTrucks = new List<OwnedTruckSaveData>()
            };

            if (!string.IsNullOrWhiteSpace(starterTruckId))
            {
                if (!TryPurchaseTruck(starterTruckId, 0L, out _, out error))
                {
                    data = null;
                    return false;
                }
            }

            if (Save(out error))
                return true;

            data = null;
            return false;
        }

        public bool TryPurchaseTruck(
            string truckId, long purchasePrice, out string ownershipId, out string error)
        {
            ownershipId = string.Empty;
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null)
            {
                error = "Career save is not initialized.";
                return false;
            }

            if (!TruckFleetSpecifications.TryGet(truckId, out _))
            {
                error = "Truck is not part of the approved launch fleet.";
                return false;
            }

            if (purchasePrice < 0 || purchasePrice > data.companyFunds)
            {
                error = "Purchase price is invalid or company funds are insufficient.";
                return false;
            }

            ownershipId = TruckInstanceIdentity.CreateNewOwnershipId();
            data.ownedTrucks.Add(new OwnedTruckSaveData
            {
                ownershipId = ownershipId,
                truckId = truckId,
                acquisitionCost = purchasePrice,
                acquiredAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                vehicleStateJson = string.Empty
            });
            data.companyFunds -= purchasePrice;

            if (string.IsNullOrWhiteSpace(data.activeTruckOwnershipId))
                data.activeTruckOwnershipId = ownershipId;

            if (Save(out error))
            {
                NotifyFundsTransactionCommitted(-purchasePrice, "truck-purchase", "Purchased truck " + truckId);
                return true;
            }

            data.ownedTrucks.RemoveAt(data.ownedTrucks.Count - 1);
            data.companyFunds += purchasePrice;
            if (string.Equals(data.activeTruckOwnershipId, ownershipId, StringComparison.Ordinal))
                data.activeTruckOwnershipId = string.Empty;
            ownershipId = string.Empty;
            return false;
        }

        public bool TrySellTruck(string ownershipId, long saleValue, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null)
            {
                error = "Career save is not initialized.";
                return false;
            }

            if (saleValue < 0 || data.companyFunds > long.MaxValue - saleValue)
            {
                error = "Sale value is invalid or would overflow the company balance.";
                return false;
            }

            int index = FindOwnedTruckIndex(ownershipId);
            if (index < 0)
            {
                error = "Truck ownership record was not found.";
                return false;
            }

            OwnedTruckSaveData removed = data.ownedTrucks[index];
            string previousActiveId = data.activeTruckOwnershipId;
            data.ownedTrucks.RemoveAt(index);
            data.companyFunds += saleValue;

            if (string.Equals(previousActiveId, ownershipId, StringComparison.OrdinalIgnoreCase))
                data.activeTruckOwnershipId = data.ownedTrucks.Count > 0
                    ? data.ownedTrucks[0].ownershipId
                    : string.Empty;

            if (Save(out error))
            {
                NotifyFundsTransactionCommitted(saleValue, "truck-sale", "Sold truck " + removed.truckId);
                return true;
            }

            data.ownedTrucks.Insert(index, removed);
            data.companyFunds = data.companyFunds >= saleValue ? data.companyFunds - saleValue : 0L;
            data.activeTruckOwnershipId = previousActiveId;
            return false;
        }

        public bool TryAdjustFunds(long delta, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null)
            {
                error = "Career save is not initialized.";
                return false;
            }

            if (delta < 0 && (delta == long.MinValue || -delta > data.companyFunds))
            {
                error = "Company funds are insufficient for this transaction.";
                return false;
            }

            if (delta > 0 && data.companyFunds > long.MaxValue - delta)
            {
                error = "This transaction would overflow the company balance.";
                return false;
            }

            data.companyFunds += delta;
            if (Save(out error))
            {
                if (delta != 0L) NotifyFundsTransactionCommitted(delta, "company-cash", "Company funds adjustment");
                return true;
            }

            data.companyFunds -= delta;
            return false;
        }

        public bool TryGetMaterialStockpile(
            string stockpileId, out MaterialStockpileSaveData stockpile)
        {
            stockpile = null;
            if (data == null || string.IsNullOrWhiteSpace(stockpileId) ||
                data.materialStockpiles == null)
                return false;

            stockpileId = stockpileId.Trim();
            for (int i = 0; i < data.materialStockpiles.Count; i++)
            {
                if (string.Equals(data.materialStockpiles[i].stockpileId, stockpileId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    MaterialStockpileSaveData stored = data.materialStockpiles[i];
                    stockpile = new MaterialStockpileSaveData
                    {
                        stockpileId = stored.stockpileId,
                        materialType = stored.materialType,
                        availableVolumeCubicMetres = stored.availableVolumeCubicMetres
                    };
                    return true;
                }
            }

            return false;
        }

        public bool TryAdjustMaterialStockpile(
            string stockpileId, PayloadMaterialType materialType, float volumeDelta, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null || data.materialStockpiles == null)
            {
                error = "Career save or material stockpile collection is not initialized.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(stockpileId) ||
                !Enum.IsDefined(typeof(PayloadMaterialType), materialType) ||
                !PayloadMassModel.IsFinite(volumeDelta))
            {
                error = "Stockpile ID, material category or volume adjustment is invalid.";
                return false;
            }

            stockpileId = stockpileId.Trim();
            int index = -1;
            for (int i = 0; i < data.materialStockpiles.Count; i++)
            {
                if (string.Equals(data.materialStockpiles[i].stockpileId, stockpileId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0)
            {
                MaterialStockpileSaveData existing = data.materialStockpiles[index];
                if (existing.materialType != materialType)
                {
                    error = "The stockpile ID is already assigned to a different material.";
                    return false;
                }

                float updatedVolume = existing.availableVolumeCubicMetres + volumeDelta;
                if (!PayloadMassModel.IsFinite(updatedVolume) || updatedVolume < -0.0001f)
                {
                    error = "The stockpile does not contain enough material for this adjustment.";
                    return false;
                }

                float previousVolume = existing.availableVolumeCubicMetres;
                existing.availableVolumeCubicMetres = Mathf.Max(0f, updatedVolume);
                if (Save(out error))
                    return true;

                existing.availableVolumeCubicMetres = previousVolume;
                return false;
            }

            if (volumeDelta < 0f)
            {
                error = "A stockpile must be initialized before material can be withdrawn.";
                return false;
            }

            var created = new MaterialStockpileSaveData
            {
                stockpileId = stockpileId.Trim(),
                materialType = materialType,
                availableVolumeCubicMetres = volumeDelta
            };
            data.materialStockpiles.Add(created);
            if (Save(out error))
                return true;

            data.materialStockpiles.RemoveAt(data.materialStockpiles.Count - 1);
            return false;
        }

        public bool TryPurchaseMaterialStockpile(
            string stockpileId,
            PayloadMaterialType materialType,
            float volumeCubicMetres,
            long pricePerCubicMetre,
            out long totalCost,
            out string error)
        {
            totalCost = 0L;
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null || data.materialStockpiles == null)
            {
                error = "Career save or material stockpile collection is not initialized.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(stockpileId) ||
                !Enum.IsDefined(typeof(PayloadMaterialType), materialType) ||
                !PayloadMassModel.IsFinite(volumeCubicMetres) || volumeCubicMetres <= 0f ||
                pricePerCubicMetre <= 0L)
            {
                error = "Stockpile ID, material, purchase volume or configured non-zero unit price is invalid.";
                return false;
            }

            double calculatedCost = Math.Ceiling((double)volumeCubicMetres * pricePerCubicMetre);
            if (double.IsNaN(calculatedCost) || double.IsInfinity(calculatedCost) ||
                calculatedCost > long.MaxValue)
            {
                error = "Material purchase cost exceeds the supported company currency range.";
                return false;
            }

            long cost = (long)calculatedCost;
            if (cost > data.companyFunds)
            {
                error = "Company funds are insufficient for this material purchase.";
                return false;
            }

            string normalizedId = stockpileId.Trim();
            int index = -1;
            for (int i = 0; i < data.materialStockpiles.Count; i++)
            {
                if (string.Equals(data.materialStockpiles[i].stockpileId, normalizedId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }

            MaterialStockpileSaveData existing = index >= 0 ? data.materialStockpiles[index] : null;
            if (existing != null && existing.materialType != materialType)
            {
                error = "The stockpile ID is already assigned to a different material.";
                return false;
            }

            float previousVolume = existing == null ? 0f : existing.availableVolumeCubicMetres;
            float updatedVolume = previousVolume + volumeCubicMetres;
            if (!PayloadMassModel.IsFinite(updatedVolume))
            {
                error = "The purchased stock volume exceeds the supported inventory range.";
                return false;
            }

            long previousFunds = data.companyFunds;
            if (existing == null)
            {
                existing = new MaterialStockpileSaveData
                {
                    stockpileId = normalizedId,
                    materialType = materialType,
                    availableVolumeCubicMetres = updatedVolume
                };
                data.materialStockpiles.Add(existing);
            }
            else
            {
                existing.availableVolumeCubicMetres = updatedVolume;
            }

            data.companyFunds -= cost;
            if (Save(out error))
            {
                totalCost = cost;
                NotifyFundsTransactionCommitted(-cost, "material-restock", "Restocked material " + materialType + " at " + normalizedId);
                return true;
            }

            data.companyFunds = previousFunds;
            if (index < 0)
                data.materialStockpiles.Remove(existing);
            else
                existing.availableVolumeCubicMetres = previousVolume;
            return false;
        }

        public bool TryRecordTruckMaintenance(
            string ownershipId,
            bool repairedEngine,
            bool repairedClutch,
            float engineWearBefore01,
            float clutchWearBefore01,
            long costFundUnits,
            out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null || data.truckMaintenanceRecords == null)
            {
                error = "Career save or truck maintenance history is not initialized.";
                return false;
            }

            int truckIndex = FindOwnedTruckIndex(ownershipId);
            if (truckIndex < 0 || (!repairedEngine && !repairedClutch) || costFundUnits <= 0L ||
                !PayloadMassModel.IsFinite(engineWearBefore01) || engineWearBefore01 < 0f || engineWearBefore01 > 1f ||
                !PayloadMassModel.IsFinite(clutchWearBefore01) || clutchWearBefore01 < 0f || clutchWearBefore01 > 1f)
            {
                error = "Maintenance history details are invalid or the truck is not owned by this company.";
                return false;
            }

            var record = new TruckMaintenanceRecordSaveData
            {
                recordId = Guid.NewGuid().ToString("N"),
                ownershipId = data.ownedTrucks[truckIndex].ownershipId,
                truckId = data.ownedTrucks[truckIndex].truckId,
                servicedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                repairedEngine = repairedEngine,
                repairedClutch = repairedClutch,
                engineWearBefore01 = engineWearBefore01,
                clutchWearBefore01 = clutchWearBefore01,
                costFundUnits = costFundUnits
            };

            data.truckMaintenanceRecords.Add(record);
            TruckMaintenanceRecordSaveData trimmedRecord = null;
            if (data.truckMaintenanceRecords.Count > 500)
            {
                trimmedRecord = data.truckMaintenanceRecords[0];
                data.truckMaintenanceRecords.RemoveAt(0);
            }

            if (Save(out error))
                return true;

            data.truckMaintenanceRecords.Remove(record);
            if (trimmedRecord != null)
                data.truckMaintenanceRecords.Insert(0, trimmedRecord);
            return false;
        }

        public bool TryGetWorkSiteMaterialDelivery(
            string siteId, PayloadMaterialType materialType, out WorkSiteMaterialDeliverySaveData delivery)
        {
            delivery = null;
            if (data == null || data.workSiteMaterialDeliveries == null || string.IsNullOrWhiteSpace(siteId) ||
                !Enum.IsDefined(typeof(PayloadMaterialType), materialType))
                return false;

            for (int i = 0; i < data.workSiteMaterialDeliveries.Count; i++)
            {
                WorkSiteMaterialDeliverySaveData stored = data.workSiteMaterialDeliveries[i];
                if (stored != null && stored.materialType == materialType &&
                    string.Equals(stored.siteId, siteId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    delivery = new WorkSiteMaterialDeliverySaveData
                    {
                        siteId = stored.siteId,
                        materialType = stored.materialType,
                        deliveredVolumeCubicMetres = stored.deliveredVolumeCubicMetres,
                        completedDeliveryCount = stored.completedDeliveryCount
                    };
                    return true;
                }
            }

            return false;
        }

        public bool TryGetOwnedTruckVehicleStateJson(string ownershipId, out string vehicleStateJson)
        {
            vehicleStateJson = string.Empty;
            int index = FindOwnedTruckIndex(ownershipId);
            if (index < 0)
                return false;

            vehicleStateJson = data.ownedTrucks[index].vehicleStateJson ?? string.Empty;
            return true;
        }

        public bool TrySetOwnedTruckVehicleStateJson(
            string ownershipId, string vehicleStateJson, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (!TryValidateVehicleStateUpdate(ownershipId, vehicleStateJson, out int index, out error))
                return false;

            OwnedTruckSaveData truck = data.ownedTrucks[index];
            string previousJson = truck.vehicleStateJson;
            truck.vehicleStateJson = vehicleStateJson ?? string.Empty;
            if (Save(out error))
                return true;

            truck.vehicleStateJson = previousJson;
            return false;
        }

        public bool TryAdjustFundsAndSetOwnedTruckVehicleState(
            string ownershipId, long fundsDelta, string vehicleStateJson, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (!TryValidateVehicleStateUpdate(ownershipId, vehicleStateJson, out int index, out error))
                return false;

            if (!TryCalculateAdjustedFunds(data.companyFunds, fundsDelta, out long updatedFunds))
            {
                error = "Company funds adjustment is invalid or would overdraw/overflow the balance.";
                return false;
            }

            OwnedTruckSaveData truck = data.ownedTrucks[index];
            long previousFunds = data.companyFunds;
            string previousJson = truck.vehicleStateJson;
            data.companyFunds = updatedFunds;
            truck.vehicleStateJson = vehicleStateJson ?? string.Empty;
            if (Save(out error))
            {
                if (fundsDelta != 0L) NotifyFundsTransactionCommitted(fundsDelta, "vehicle-workshop", "Vehicle service or workshop transaction");
                return true;
            }

            data.companyFunds = previousFunds;
            truck.vehicleStateJson = previousJson;
            return false;
        }

        public bool TryAdjustMaterialStockpileAndSetOwnedTruckVehicleState(
            string stockpileId,
            PayloadMaterialType materialType,
            float volumeDelta,
            string ownershipId,
            string vehicleStateJson,
            out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (!TryValidateVehicleStateUpdate(ownershipId, vehicleStateJson, out int truckIndex, out error))
                return false;

            if (string.IsNullOrWhiteSpace(stockpileId) ||
                !Enum.IsDefined(typeof(PayloadMaterialType), materialType) ||
                !PayloadMassModel.IsFinite(volumeDelta))
            {
                error = "Stockpile ID, material category or volume adjustment is invalid.";
                return false;
            }

            stockpileId = stockpileId.Trim();
            int stockpileIndex = -1;
            for (int i = 0; i < data.materialStockpiles.Count; i++)
            {
                if (string.Equals(data.materialStockpiles[i].stockpileId, stockpileId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    stockpileIndex = i;
                    break;
                }
            }

            MaterialStockpileSaveData stockpile;
            bool createdStockpile = stockpileIndex < 0;
            float previousVolume = 0f;
            if (createdStockpile)
            {
                if (volumeDelta < 0f)
                {
                    error = "A stockpile must be initialized before material can be withdrawn.";
                    return false;
                }

                stockpile = new MaterialStockpileSaveData
                {
                    stockpileId = stockpileId,
                    materialType = materialType,
                    availableVolumeCubicMetres = volumeDelta
                };
                data.materialStockpiles.Add(stockpile);
                stockpileIndex = data.materialStockpiles.Count - 1;
            }
            else
            {
                stockpile = data.materialStockpiles[stockpileIndex];
                if (stockpile.materialType != materialType)
                {
                    error = "The stockpile ID is already assigned to a different material.";
                    return false;
                }

                previousVolume = stockpile.availableVolumeCubicMetres;
                float updatedVolume = previousVolume + volumeDelta;
                if (!PayloadMassModel.IsFinite(updatedVolume) || updatedVolume < -0.0001f)
                {
                    error = "The stockpile does not contain enough material for this adjustment.";
                    return false;
                }

                stockpile.availableVolumeCubicMetres = Mathf.Max(0f, updatedVolume);
            }

            OwnedTruckSaveData truck = data.ownedTrucks[truckIndex];
            string previousJson = truck.vehicleStateJson;
            truck.vehicleStateJson = vehicleStateJson ?? string.Empty;
            if (Save(out error))
                return true;

            truck.vehicleStateJson = previousJson;
            if (createdStockpile)
                data.materialStockpiles.RemoveAt(stockpileIndex);
            else
                stockpile.availableVolumeCubicMetres = previousVolume;
            return false;
        }

        public bool TryRecordActiveContractDeliveryAndSetOwnedTruckVehicleState(
            PayloadMaterialType materialType,
            float deliveredVolumeCubicMetres,
            string ownershipId,
            string vehicleStateJson,
            out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (!TryValidateVehicleStateUpdate(ownershipId, vehicleStateJson, out int truckIndex, out error))
                return false;

            if (string.IsNullOrWhiteSpace(data.activeContractId) ||
                !Enum.IsDefined(typeof(PayloadMaterialType), materialType) ||
                !PayloadMassModel.IsFinite(deliveredVolumeCubicMetres) ||
                deliveredVolumeCubicMetres <= 0f)
            {
                error = "An active contract and a valid discharged material volume are required.";
                return false;
            }

            if (data.activeContractHasDeliveredMaterial &&
                data.activeContractDeliveredMaterialType != materialType)
            {
                error = "A contract delivery cannot mix material categories.";
                return false;
            }

            float previousVolume = data.activeContractDeliveredVolumeCubicMetres;
            PayloadMaterialType previousMaterial = data.activeContractDeliveredMaterialType;
            bool previousHasMaterial = data.activeContractHasDeliveredMaterial;
            string previousJson = data.ownedTrucks[truckIndex].vehicleStateJson;
            float updatedVolume = previousVolume + deliveredVolumeCubicMetres;
            if (!PayloadMassModel.IsFinite(updatedVolume))
            {
                error = "Accumulated delivery volume is outside the supported range.";
                return false;
            }

            data.activeContractDeliveredVolumeCubicMetres = updatedVolume;
            data.activeContractDeliveredMaterialType = materialType;
            data.activeContractHasDeliveredMaterial = true;
            data.ownedTrucks[truckIndex].vehicleStateJson = vehicleStateJson ?? string.Empty;
            if (Save(out error))
                return true;

            data.activeContractDeliveredVolumeCubicMetres = previousVolume;
            data.activeContractDeliveredMaterialType = previousMaterial;
            data.activeContractHasDeliveredMaterial = previousHasMaterial;
            data.ownedTrucks[truckIndex].vehicleStateJson = previousJson;
            return false;
        }

        public bool TryCompleteActiveContractAndSetOwnedTruckVehicleState(
            long rewardFunds,
            string ownershipId,
            string vehicleStateJson,
            out string error)
        {
            return TryCompleteActiveContractAndSetOwnedTruckVehicleState(
                rewardFunds, ownershipId, vehicleStateJson, string.Empty, default, 0f, out error);
        }

        public bool TryCompleteActiveContractAndSetOwnedTruckVehicleState(
            long rewardFunds,
            string ownershipId,
            string vehicleStateJson,
            string deliverySiteId,
            PayloadMaterialType materialType,
            float deliveredVolumeCubicMetres,
            out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (!TryValidateVehicleStateUpdate(ownershipId, vehicleStateJson, out int truckIndex, out error))
                return false;

            if (string.IsNullOrWhiteSpace(data.activeContractId))
            {
                error = "There is no active contract to complete.";
                return false;
            }

            bool recordSiteDelivery = !string.IsNullOrWhiteSpace(deliverySiteId);
            if (rewardFunds < 0L || data.companyFunds > long.MaxValue - rewardFunds ||
                (recordSiteDelivery && (deliverySiteId != deliverySiteId.Trim() ||
                    !Enum.IsDefined(typeof(PayloadMaterialType), materialType) ||
                    !PayloadMassModel.IsFinite(deliveredVolumeCubicMetres) || deliveredVolumeCubicMetres <= 0f ||
                    !data.activeContractHasDeliveredMaterial || data.activeContractDeliveredMaterialType != materialType ||
                    Mathf.Abs(data.activeContractDeliveredVolumeCubicMetres - deliveredVolumeCubicMetres) > 0.0001f)) ||
                (!recordSiteDelivery && deliveredVolumeCubicMetres != 0f))
            {
                error = "Contract reward or work-site delivery details are invalid.";
                return false;
            }

            if (data.workSiteMaterialDeliveries == null || data.completedSiteDeliveryContractIds == null)
            {
                error = "Work-site material delivery history is not initialized.";
                return false;
            }

            string completedId = data.activeContractId;
            if (recordSiteDelivery && data.completedSiteDeliveryContractIds.Contains(completedId))
            {
                error = "This completed contract has already been recorded at its work site.";
                return false;
            }

            int deliveryIndex = -1;
            WorkSiteMaterialDeliverySaveData existingDelivery = null;
            float previousSiteVolume = 0f;
            int previousSiteCount = 0;
            if (recordSiteDelivery)
            {
                for (int i = 0; i < data.workSiteMaterialDeliveries.Count; i++)
                {
                    WorkSiteMaterialDeliverySaveData candidate = data.workSiteMaterialDeliveries[i];
                    if (candidate != null && candidate.materialType == materialType &&
                        string.Equals(candidate.siteId, deliverySiteId, StringComparison.OrdinalIgnoreCase))
                    {
                        deliveryIndex = i;
                        existingDelivery = candidate;
                        break;
                    }
                }

                if (existingDelivery != null)
                {
                    previousSiteVolume = existingDelivery.deliveredVolumeCubicMetres;
                    previousSiteCount = existingDelivery.completedDeliveryCount;
                    if (!PayloadMassModel.IsFinite(previousSiteVolume + deliveredVolumeCubicMetres) ||
                        previousSiteCount == int.MaxValue)
                    {
                        error = "Accumulated work-site delivery totals exceed the supported range.";
                        return false;
                    }
                    existingDelivery.deliveredVolumeCubicMetres += deliveredVolumeCubicMetres;
                    existingDelivery.completedDeliveryCount++;
                }
                else
                {
                    existingDelivery = new WorkSiteMaterialDeliverySaveData
                    {
                        siteId = deliverySiteId,
                        materialType = materialType,
                        deliveredVolumeCubicMetres = deliveredVolumeCubicMetres,
                        completedDeliveryCount = 1
                    };
                    data.workSiteMaterialDeliveries.Add(existingDelivery);
                }
                data.completedSiteDeliveryContractIds.Add(completedId);
            }

            long previousFunds = data.companyFunds;
            long previousTimestamp = data.activeContractAcceptedAtUnixSeconds;
            float previousDeliveredVolume = data.activeContractDeliveredVolumeCubicMetres;
            PayloadMaterialType previousDeliveredMaterial = data.activeContractDeliveredMaterialType;
            bool previousHasDeliveredMaterial = data.activeContractHasDeliveredMaterial;
            string previousJson = data.ownedTrucks[truckIndex].vehicleStateJson;

            data.companyFunds += rewardFunds;
            data.completedContractIds.Add(completedId);
            data.activeContractId = string.Empty;
            data.activeContractAcceptedAtUnixSeconds = 0L;
            data.activeContractDeliveredVolumeCubicMetres = 0f;
            data.activeContractDeliveredMaterialType = default;
            data.activeContractHasDeliveredMaterial = false;
            data.ownedTrucks[truckIndex].vehicleStateJson = vehicleStateJson ?? string.Empty;

            if (Save(out error))
            {
                if (rewardFunds != 0L) NotifyFundsTransactionCommitted(rewardFunds, "contract-reward", "Completed contract " + completedId);
                if (recordSiteDelivery)
                    NotifyWorkSiteMaterialDeliveryCommitted(deliverySiteId, materialType,
                        existingDelivery.deliveredVolumeCubicMetres, existingDelivery.completedDeliveryCount);
                return true;
            }

            data.companyFunds = previousFunds;
            data.completedContractIds.RemoveAt(data.completedContractIds.Count - 1);
            data.activeContractId = completedId;
            data.activeContractAcceptedAtUnixSeconds = previousTimestamp;
            data.activeContractDeliveredVolumeCubicMetres = previousDeliveredVolume;
            data.activeContractDeliveredMaterialType = previousDeliveredMaterial;
            data.activeContractHasDeliveredMaterial = previousHasDeliveredMaterial;
            data.ownedTrucks[truckIndex].vehicleStateJson = previousJson;
            if (recordSiteDelivery)
            {
                data.completedSiteDeliveryContractIds.RemoveAt(data.completedSiteDeliveryContractIds.Count - 1);
                if (deliveryIndex >= 0)
                {
                    existingDelivery.deliveredVolumeCubicMetres = previousSiteVolume;
                    existingDelivery.completedDeliveryCount = previousSiteCount;
                }
                else
                {
                    data.workSiteMaterialDeliveries.Remove(existingDelivery);
                }
            }
            return false;
        }

        private void NotifyWorkSiteMaterialDeliveryCommitted(
            string siteId, PayloadMaterialType materialType, float totalVolume, int deliveryCount)
        {
            Action<string, PayloadMaterialType, float, int> handlers = WorkSiteMaterialDeliveryCommitted;
            if (handlers == null) return;
            foreach (Action<string, PayloadMaterialType, float, int> handler in handlers.GetInvocationList())
            {
                try { handler(siteId, materialType, totalVolume, deliveryCount); }
                catch (Exception exception)
                {
                    Debug.LogError("[CompanySave] Work-site progress listener failed after a committed delivery: " + exception);
                }
            }
        }

        [Serializable]
        private sealed class VehicleStateSaveValidation
        {
            public int version;
            public string[] partIds;
            public bool hasVehicleState;
            public float fuelLitres;
            public float engineTemperatureC;
            public float intakeAirTemperatureC;
            public float clutchTemperatureC;
            public float clutchWear01;
            public float engineWear01;
            public bool hasPayload;
            public float payloadVolumeCubicMetres;
            public float payloadDensityKgPerCubicMetre;
            public int payloadMaterialType;
            public bool payloadHasMaterialType;
            public float payloadLongitudinalCenterMetres;
            public float payloadVerticalCenterMetres;
        }

        private static bool IsValidVehicleStateJson(string json)
        {
            try
            {
                VehicleStateSaveValidation state = JsonUtility.FromJson<VehicleStateSaveValidation>(json);
                if (state == null || state.partIds == null ||
                    state.version < 0 || state.version > TruckWorkshopSystem.VehicleStateSchemaVersion)
                    return false;

                if (!PayloadMassModel.IsFinite(state.fuelLitres) || state.fuelLitres < 0f ||
                    !PayloadMassModel.IsFinite(state.engineTemperatureC) ||
                    !PayloadMassModel.IsFinite(state.intakeAirTemperatureC) ||
                    !PayloadMassModel.IsFinite(state.clutchTemperatureC) ||
                    !PayloadMassModel.IsFinite(state.clutchWear01) ||
                    state.clutchWear01 < 0f || state.clutchWear01 > 1f ||
                    !PayloadMassModel.IsFinite(state.engineWear01) ||
                    state.engineWear01 < 0f || state.engineWear01 > 1f)
                    return false;

                if (state.hasPayload &&
                    (!PayloadMassModel.IsFinite(state.payloadVolumeCubicMetres) ||
                     state.payloadVolumeCubicMetres <= 0f ||
                     !PayloadMassModel.IsFinite(state.payloadDensityKgPerCubicMetre) ||
                     state.payloadDensityKgPerCubicMetre <= 0f ||
                     !PayloadMassModel.IsFinite(state.payloadLongitudinalCenterMetres) ||
                     !PayloadMassModel.IsFinite(state.payloadVerticalCenterMetres) ||
                     (state.payloadHasMaterialType &&
                      !Enum.IsDefined(typeof(PayloadMaterialType), state.payloadMaterialType))))
                    return false;

                for (int i = 0; i < state.partIds.Length; i++)
                    if (string.IsNullOrWhiteSpace(state.partIds[i]))
                        return false;

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool TryValidateVehicleStateUpdate(
            string ownershipId, string vehicleStateJson, out int truckIndex, out string error)
        {
            truckIndex = -1;
            error = string.Empty;
            if (data == null || !IsInitialized)
            {
                error = "Company career save is not initialized.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(vehicleStateJson) || vehicleStateJson.Length > 1000000 ||
                !IsValidVehicleStateJson(vehicleStateJson))
            {
                error = "Serialized vehicle state is empty, malformed, unsupported or exceeds the supported size.";
                return false;
            }

            truckIndex = FindOwnedTruckIndex(ownershipId);
            if (truckIndex < 0)
            {
                error = "The supplied ownership ID is not present in this company career.";
                return false;
            }

            return true;
        }

        private static bool TryCalculateAdjustedFunds(long currentFunds, long delta, out long updatedFunds)
        {
            updatedFunds = currentFunds;
            if (delta < 0L)
            {
                if (delta == long.MinValue || currentFunds < -delta)
                    return false;
            }
            else if (currentFunds > long.MaxValue - delta)
            {
                return false;
            }

            updatedFunds = currentFunds + delta;
            return updatedFunds >= 0L;
        }

        public bool TryAcceptContract(string contractId, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null)
            {
                error = "Career save is not initialized.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(contractId) || !string.IsNullOrWhiteSpace(data.activeContractId))
            {
                error = "A valid contract ID is required and no other contract may be active.";
                return false;
            }

            if (data.completedContractIds == null ||
                new HashSet<string>(data.completedContractIds, StringComparer.OrdinalIgnoreCase)
                    .Contains(contractId.Trim()))
            {
                error = "This contract has already been completed or the career save is invalid.";
                return false;
            }

            data.activeContractId = contractId.Trim();
            data.activeContractAcceptedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            data.activeContractDeliveredVolumeCubicMetres = 0f;
            data.activeContractDeliveredMaterialType = default;
            data.activeContractHasDeliveredMaterial = false;
            if (Save(out error))
                return true;

            data.activeContractId = string.Empty;
            data.activeContractAcceptedAtUnixSeconds = 0L;
            return false;
        }

        public bool TryCancelActiveContract(out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null || string.IsNullOrWhiteSpace(data.activeContractId))
            {
                error = "There is no active contract to cancel.";
                return false;
            }

            string previousId = data.activeContractId;
            long previousTimestamp = data.activeContractAcceptedAtUnixSeconds;
            float previousDeliveredVolume = data.activeContractDeliveredVolumeCubicMetres;
            PayloadMaterialType previousDeliveredMaterial = data.activeContractDeliveredMaterialType;
            bool previousHasDeliveredMaterial = data.activeContractHasDeliveredMaterial;
            data.activeContractId = string.Empty;
            data.activeContractAcceptedAtUnixSeconds = 0L;
            data.activeContractDeliveredVolumeCubicMetres = 0f;
            data.activeContractDeliveredMaterialType = default;
            data.activeContractHasDeliveredMaterial = false;
            if (Save(out error))
                return true;

            data.activeContractId = previousId;
            data.activeContractAcceptedAtUnixSeconds = previousTimestamp;
            data.activeContractDeliveredVolumeCubicMetres = previousDeliveredVolume;
            data.activeContractDeliveredMaterialType = previousDeliveredMaterial;
            data.activeContractHasDeliveredMaterial = previousHasDeliveredMaterial;
            return false;
        }

        public bool TryRecordActiveContractDelivery(
            PayloadMaterialType materialType, float deliveredVolumeCubicMetres, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null || string.IsNullOrWhiteSpace(data.activeContractId))
            {
                error = "There is no active contract to record a delivery against.";
                return false;
            }

            if (!Enum.IsDefined(typeof(PayloadMaterialType), materialType) ||
                !PayloadMassModel.IsFinite(deliveredVolumeCubicMetres) ||
                deliveredVolumeCubicMetres <= 0f)
            {
                error = "Delivered material category or volume is invalid.";
                return false;
            }

            if (data.activeContractHasDeliveredMaterial &&
                data.activeContractDeliveredMaterialType != materialType)
            {
                error = "A contract delivery cannot mix material categories.";
                return false;
            }

            float previousVolume = data.activeContractDeliveredVolumeCubicMetres;
            PayloadMaterialType previousMaterial = data.activeContractDeliveredMaterialType;
            bool previousHasMaterial = data.activeContractHasDeliveredMaterial;
            float updatedVolume = previousVolume + deliveredVolumeCubicMetres;
            if (!PayloadMassModel.IsFinite(updatedVolume))
            {
                error = "Accumulated delivery volume is outside the supported range.";
                return false;
            }

            data.activeContractDeliveredVolumeCubicMetres = updatedVolume;
            data.activeContractDeliveredMaterialType = materialType;
            data.activeContractHasDeliveredMaterial = true;
            if (Save(out error))
                return true;

            data.activeContractDeliveredVolumeCubicMetres = previousVolume;
            data.activeContractDeliveredMaterialType = previousMaterial;
            data.activeContractHasDeliveredMaterial = previousHasMaterial;
            return false;
        }

        public bool TryCompleteActiveContract(long rewardFunds, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null || string.IsNullOrWhiteSpace(data.activeContractId))
            {
                error = "There is no active contract to complete.";
                return false;
            }

            if (rewardFunds < 0L || data.companyFunds > long.MaxValue - rewardFunds)
            {
                error = "Contract reward is invalid or would overflow company funds.";
                return false;
            }

            if (data.completedContractIds == null)
            {
                error = "Completed-contract collection is missing.";
                return false;
            }

            string completedId = data.activeContractId;
            long previousFunds = data.companyFunds;
            long previousTimestamp = data.activeContractAcceptedAtUnixSeconds;
            float previousDeliveredVolume = data.activeContractDeliveredVolumeCubicMetres;
            PayloadMaterialType previousDeliveredMaterial = data.activeContractDeliveredMaterialType;
            bool previousHasDeliveredMaterial = data.activeContractHasDeliveredMaterial;
            data.companyFunds += rewardFunds;
            data.completedContractIds.Add(completedId);
            data.activeContractId = string.Empty;
            data.activeContractAcceptedAtUnixSeconds = 0L;
            data.activeContractDeliveredVolumeCubicMetres = 0f;
            data.activeContractDeliveredMaterialType = default;
            data.activeContractHasDeliveredMaterial = false;

            if (Save(out error))
            {
                if (rewardFunds != 0L) NotifyFundsTransactionCommitted(rewardFunds, "contract-reward", "Completed contract " + completedId);
                return true;
            }

            data.companyFunds = previousFunds;
            data.completedContractIds.RemoveAt(data.completedContractIds.Count - 1);
            data.activeContractId = completedId;
            data.activeContractAcceptedAtUnixSeconds = previousTimestamp;
            data.activeContractDeliveredVolumeCubicMetres = previousDeliveredVolume;
            data.activeContractDeliveredMaterialType = previousDeliveredMaterial;
            data.activeContractHasDeliveredMaterial = previousHasDeliveredMaterial;
            return false;
        }

        private void NotifyFundsTransactionCommitted(long amount, string category, string description)
        {
            Action<long, string, string> handlers = FundsTransactionCommitted;
            if (handlers == null) return;
            foreach (Action<long, string, string> handler in handlers.GetInvocationList())
            {
                try { handler(amount, category, description); }
                catch (Exception exception)
                {
                    Debug.LogError("[CompanySave] Accounting listener failed after a committed funds transaction: " + exception);
                }
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveForLifecycle("pausing");
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                SaveForLifecycle("losing application focus");
        }

        private void OnApplicationLowMemory()
        {
            SaveForLifecycle("low-memory notification");
        }

        private void OnApplicationQuit()
        {
            SaveForLifecycle("application quit");
        }

        private void SaveForLifecycle(string reason)
        {
            if (data == null)
                return;

            float now = Time.realtimeSinceStartup;
            if (now - lastSuccessfulLifecycleSaveRealtime < 1f)
                return;

            if (!Save(out string error))
            {
                Debug.LogError("[CompanySave] Could not save while " + reason + ": " + error, this);
                return;
            }

            lastSuccessfulLifecycleSaveRealtime = now;
        }

        public bool TrySetActiveTruck(string ownershipId, out string error)
        {
            error = string.Empty;
            if (!PrepareForMutation(out error))
                return false;
            if (data == null)
            {
                error = "Career save is not initialized.";
                return false;
            }

            if (FindOwnedTruckIndex(ownershipId) < 0)
            {
                error = "Only an owned truck can be selected.";
                return false;
            }

            string previousId = data.activeTruckOwnershipId;
            data.activeTruckOwnershipId = ownershipId;
            if (Save(out error))
                return true;

            data.activeTruckOwnershipId = previousId;
            return false;
        }

        private bool PrepareForMutation(out string error)
        {
            error = string.Empty;
            if (dispatchingBeforeSave || BeforeSaveRequested == null)
                return true;

            dispatchingBeforeSave = true;
            try
            {
                foreach (Delegate callback in BeforeSaveRequested.GetInvocationList())
                {
                    Func<bool> beforeSave = callback as Func<bool>;
                    if (beforeSave != null && !beforeSave())
                    {
                        error = "A pending gameplay transaction could not be committed; the career save was not written.";
                        return false;
                    }
                }
            }
            catch (Exception exception)
            {
                error = "A pre-save gameplay transaction failed: " + exception.Message;
                return false;
            }
            finally
            {
                dispatchingBeforeSave = false;
            }

            return true;
        }

        public bool Save(out string error)
        {
            if (data == null)
            {
                error = "Career save is not initialized.";
                return false;
            }

            if (!PrepareForMutation(out error))
                return false;

            return CompanySaveFile.TrySave(SavePath, data, out error);
        }

        public bool TryGetOwnedTruck(string ownershipId, out OwnedTruckSaveData truck)
        {
            truck = null;
            int index = FindOwnedTruckIndex(ownershipId);
            if (index < 0)
                return false;

            OwnedTruckSaveData stored = data.ownedTrucks[index];
            truck = new OwnedTruckSaveData
            {
                ownershipId = stored.ownershipId,
                truckId = stored.truckId,
                acquisitionCost = stored.acquisitionCost,
                acquiredAtUnixSeconds = stored.acquiredAtUnixSeconds,
                vehicleStateJson = stored.vehicleStateJson
            };
            return true;
        }

        private int FindOwnedTruckIndex(string ownershipId)
        {
            if (data == null || string.IsNullOrWhiteSpace(ownershipId))
                return -1;

            for (int i = 0; i < data.ownedTrucks.Count; i++)
            {
                if (string.Equals(data.ownedTrucks[i].ownershipId, ownershipId,
                    StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        private static string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return "heavy-haulers-career.json";

            string safeName = Path.GetFileName(fileName.Trim());
            return string.IsNullOrWhiteSpace(safeName)
                ? "heavy-haulers-career.json"
                : safeName;
        }
    }
}
