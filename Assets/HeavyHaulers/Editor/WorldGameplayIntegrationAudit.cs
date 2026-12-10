#if UNITY_EDITOR
using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    public static class WorldGameplayIntegrationAudit
    {
        public static void AppendTo(System.Text.StringBuilder report)
        {
            report.AppendLine("## Cross-system world and gameplay links");

            WorldChunkCatalog chunks = LoadSingleAsset<WorldChunkCatalog>(
                "t:WorldChunkCatalog", "Assets/HeavyHaulers/GeneratedWorld", report);
            WorldRegionCatalog regions = LoadSingleAsset<WorldRegionCatalog>(
                "t:WorldRegionCatalog", "Assets/HeavyHaulers/World/Regions", report);
            RoadNetworkCatalog roads = LoadSingleAsset<RoadNetworkCatalog>(
                "t:RoadNetworkCatalog", "Assets/HeavyHaulers/World/Roads", report);

            var prefabSites = new List<WorldWorkSiteIdentity>();
            var sceneSites = new List<WorldWorkSiteIdentity>();
            var contracts = new List<DeliveryContractDefinition>();
            var configuredContractIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            int contractBoardCount = 0;
            int sceneContractBoardCount = 0;
            int deliveryZonesWithoutDirectBoard = 0;
            var prefabSiteIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var sceneSiteIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var deliveryZoneSiteIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var suppliedMaterialTypes = new HashSet<PayloadMaterialType>();
            var prefabStockpileIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var sceneStockpileIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            int prefabCount = 0;
            int missingDeliveryIdentity = 0;
            int missingSupplierIdentity = 0;

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/HeavyHaulers/World/WorkSites" });
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    if (root == null) continue;
                    prefabCount++;

                    WorldWorkSiteIdentity[] identities = root.GetComponentsInChildren<WorldWorkSiteIdentity>(true);
                    for (int j = 0; j < identities.Length; j++)
                    {
                        WorldWorkSiteIdentity identity = identities[j];
                        if (identity == null) continue;
                        if (!prefabSiteIds.Add(identity.SiteId))
                            report.AppendLine("- [!] Duplicate work-site identity in prefab assets: " + identity.SiteId + ".");
                        prefabSites.Add(identity);
                    }

                    CompanyContractBoard[] prefabBoards = root.GetComponentsInChildren<CompanyContractBoard>(true);
                    for (int j = 0; j < prefabBoards.Length; j++)
                    {
                        contractBoardCount++;
                        if (!prefabBoards[j].ValidateCatalog(out string boardError))
                            report.AppendLine("- [!] Contract board '" + prefabBoards[j].name + "': " + boardError);
                        IReadOnlyList<DeliveryContractDefinition> prefabDefinitions = prefabBoards[j].AvailableContracts;
                        if (prefabDefinitions != null)
                            foreach (DeliveryContractDefinition definition in prefabDefinitions)
                                if (definition != null) configuredContractIds.Add(definition.ContractId);
                    }

                    ContractDeliveryZone[] deliveryZones = root.GetComponentsInChildren<ContractDeliveryZone>(true);
                    for (int j = 0; j < deliveryZones.Length; j++)
                    {
                        ContractDeliveryZone zone = deliveryZones[j];
                        WorldWorkSiteIdentity identity = zone.WorkSiteIdentity;
                        if (identity == null)
                            missingDeliveryIdentity++;
                        else if (identity.AcceptsContractDeliveries)
                            deliveryZoneSiteIds.Add(identity.SiteId);
                        if (zone.ContractBoard == null)
                            deliveryZonesWithoutDirectBoard++;
                    }

                    MaterialLoadingStation[] loadingStations = root.GetComponentsInChildren<MaterialLoadingStation>(true);
                    for (int j = 0; j < loadingStations.Length; j++)
                    {
                        MaterialLoadingStation station = loadingStations[j];
                        if (station.WorkSiteIdentity == null)
                            missingSupplierIdentity++;
                        else
                        {
                            if (station.WorkSiteIdentity.Kind != WorldWorkSiteKind.Supplier &&
                                station.WorkSiteIdentity.Kind != WorldWorkSiteKind.Quarry)
                                report.AppendLine("- [!] Loading station '" + station.name +
                                    "' is attached to non-supplier work-site kind " + station.WorkSiteIdentity.Kind + ".");
                            if (station.Material != null)
                                suppliedMaterialTypes.Add(station.Material.MaterialType);
                            if (string.IsNullOrWhiteSpace(station.StockpileId) || !prefabStockpileIds.Add(station.StockpileId))
                                report.AppendLine("- [!] Loading station '" + station.name +
                                    "' has an empty or duplicate stockpile ID: " + station.StockpileId + ".");
                        }
                    }
                }
                catch (System.Exception exception)
                {
                    report.AppendLine("- [!] Could not inspect prefab '" + path + "': " + exception.Message);
                }
                finally
                {
                    if (root != null) PrefabUtility.UnloadPrefabContents(root);
                }
            }

            string[] contractGuids = AssetDatabase.FindAssets("t:DeliveryContractDefinition", new[] { "Assets/HeavyHaulers/World/Contracts" });
            for (int i = 0; i < contractGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(contractGuids[i]);
                DeliveryContractDefinition contract = AssetDatabase.LoadAssetAtPath<DeliveryContractDefinition>(path);
                if (contract != null) contracts.Add(contract);
            }

            int sceneSiteCount = 0;
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid() && activeScene.isLoaded)
            {
                foreach (GameObject root in activeScene.GetRootGameObjects())
                {
                    WorldWorkSiteIdentity[] identities = root.GetComponentsInChildren<WorldWorkSiteIdentity>(true);
                    for (int i = 0; i < identities.Length; i++)
                    {
                        if (identities[i] == null) continue;
                        if (!string.IsNullOrWhiteSpace(identities[i].SiteId) &&
                            !sceneSiteIds.Add(identities[i].SiteId))
                            report.AppendLine("- [!] Duplicate placed work-site ID in the active scene: " + identities[i].SiteId + ".");
                        sceneSites.Add(identities[i]);
                        sceneSiteCount++;
                    }

                    CompanyContractBoard[] sceneBoards = root.GetComponentsInChildren<CompanyContractBoard>(true);
                    for (int i = 0; i < sceneBoards.Length; i++)
                    {
                        contractBoardCount++;
                        sceneContractBoardCount++;
                        if (!sceneBoards[i].ValidateCatalog(out string boardError))
                            report.AppendLine("- [!] Scene contract board '" + sceneBoards[i].name + "': " + boardError);
                        IReadOnlyList<DeliveryContractDefinition> sceneDefinitions = sceneBoards[i].AvailableContracts;
                        if (sceneDefinitions != null)
                            foreach (DeliveryContractDefinition definition in sceneDefinitions)
                                if (definition != null) configuredContractIds.Add(definition.ContractId);
                    }

                    ContractDeliveryZone[] sceneDeliveryZones = root.GetComponentsInChildren<ContractDeliveryZone>(true);
                    foreach (ContractDeliveryZone zone in sceneDeliveryZones)
                    {
                        WorldWorkSiteIdentity identity = zone.WorkSiteIdentity;
                        if (identity == null)
                            missingDeliveryIdentity++;
                        else if (identity.AcceptsContractDeliveries)
                            deliveryZoneSiteIds.Add(identity.SiteId);
                        if (zone.ContractBoard == null)
                            deliveryZonesWithoutDirectBoard++;
                    }

                    MaterialLoadingStation[] sceneLoadingStations = root.GetComponentsInChildren<MaterialLoadingStation>(true);
                    foreach (MaterialLoadingStation station in sceneLoadingStations)
                    {
                        if (station.WorkSiteIdentity == null)
                        {
                            missingSupplierIdentity++;
                            continue;
                        }
                        if (station.WorkSiteIdentity.Kind != WorldWorkSiteKind.Supplier &&
                            station.WorkSiteIdentity.Kind != WorldWorkSiteKind.Quarry)
                            report.AppendLine("- [!] Scene loading station '" + station.name +
                                "' is attached to non-supplier work-site kind " + station.WorkSiteIdentity.Kind + ".");
                        if (station.Material != null)
                            suppliedMaterialTypes.Add(station.Material.MaterialType);
                        if (string.IsNullOrWhiteSpace(station.StockpileId) || !sceneStockpileIds.Add(station.StockpileId))
                            report.AppendLine("- [!] Scene loading station '" + station.name +
                                "' has an empty or duplicate stockpile ID: " + station.StockpileId + ".");
                    }
                }
            }

            var mergedSitesById = new System.Collections.Generic.Dictionary<string, WorldWorkSiteIdentity>(
                System.StringComparer.OrdinalIgnoreCase);
            var sitesForValidation = new List<WorldWorkSiteIdentity>();
            foreach (WorldWorkSiteIdentity site in prefabSites)
            {
                if (site == null || string.IsNullOrWhiteSpace(site.SiteId))
                {
                    sitesForValidation.Add(site);
                    continue;
                }
                if (!mergedSitesById.ContainsKey(site.SiteId))
                    mergedSitesById.Add(site.SiteId, site);
            }
            foreach (WorldWorkSiteIdentity site in sceneSites)
            {
                if (site == null || string.IsNullOrWhiteSpace(site.SiteId))
                {
                    sitesForValidation.Add(site);
                    continue;
                }
                // A placed prefab instance replaces its template entry; repeated placed IDs are reported above.
                mergedSitesById[site.SiteId] = site;
            }
            sitesForValidation.AddRange(mergedSitesById.Values);

            List<string> issues = WorldGameplayLinkValidator.Validate(
                chunks, regions, roads, sitesForValidation, contracts, deliveryZoneSiteIds, suppliedMaterialTypes);
            report.AppendLine("- " + (prefabCount > 0 ? "[x] " : "[ ] ") + "Inspected " + prefabCount + " Heavy Haulers prefabs.");
            report.AppendLine("- " + (missingDeliveryIdentity == 0 ? "[x] " : "[!] ") +
                "Delivery zones missing shared work-site identity: " + missingDeliveryIdentity + ".");
            report.AppendLine("- " + (missingSupplierIdentity == 0 ? "[x] " : "[!] ") +
                "Material loading stations missing shared supplier identity: " + missingSupplierIdentity + ".");
            report.AppendLine("- " + (sceneSiteCount > 0 ? "[x] " : "[ ] ") +
                "Work-site identities in the currently open scene: " + sceneSiteCount + ".");
            report.AppendLine("- " + (contracts.Count > 0 ? "[x] " : "[ ] ") +
                "Delivery contract definitions found: " + contracts.Count + ".");
            report.AppendLine("- " + (contractBoardCount > 0 ? "[x] " : "[ ] ") +
                "Company contract boards inspected: " + contractBoardCount + ".");
            if (sceneContractBoardCount > 1)
                report.AppendLine("- [!] Multiple company contract boards are present in the active scene; career startup will reject this split authority.");
            if (deliveryZonesWithoutDirectBoard > 0)
            {
                if (sceneContractBoardCount == 1)
                    report.AppendLine("- [x] " + deliveryZonesWithoutDirectBoard +
                        " delivery zones will be connected to the single scene contract board by career bootstrap.");
                else
                    report.AppendLine("- [!] " + deliveryZonesWithoutDirectBoard +
                        " delivery zones have no local board reference and no single scene board is available for automatic wiring.");
            }
            foreach (DeliveryContractDefinition contract in contracts)
                if (!configuredContractIds.Contains(contract.ContractId))
                    report.AppendLine("- [!] Contract '" + contract.ContractId + "' is not assigned to any inspected company contract board.");
            report.AppendLine("- Linked delivery destination zones: " + deliveryZoneSiteIds.Count + ".");
            report.AppendLine("- Linked supplier material categories: " + suppliedMaterialTypes.Count + ".");
            report.AppendLine("- Unique supplier stockpile IDs inspected: " +
                (prefabStockpileIds.Count + sceneStockpileIds.Count) +
                " (prefab templates and placed scene instances are audited separately).");

            if (issues.Count == 0)
                report.AppendLine("- [x] Cross-system catalog and site links passed validation.");
            else
                for (int i = 0; i < issues.Count; i++)
                    report.AppendLine("- [!] " + issues[i]);

            report.AppendLine("- Prefab inspection does not prove scene placement, trigger behaviour, route traversal or runtime persistence; those require Unity integration tests.");
        }

        private static T LoadSingleAsset<T>(string filter, string searchFolder, System.Text.StringBuilder report)
            where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets(filter, new[] { searchFolder });
            if (guids.Length == 0)
            {
                report.AppendLine("- [ ] Missing asset: " + filter + ".");
                return null;
            }

            if (guids.Length > 1)
                report.AppendLine("- [!] Multiple assets found for " + filter + "; the first one is used for this audit.");

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }
    }
}
#endif
