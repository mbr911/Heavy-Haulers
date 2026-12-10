#if UNITY_EDITOR
using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    public static class WorldGameplayIntegrationAudit
    {
        public static void AppendTo(System.Text.StringBuilder report)
        {
            report.AppendLine("## Cross-system world and gameplay links");

            WorldChunkCatalog chunks = LoadSingleAsset<WorldChunkCatalog>("t:WorldChunkCatalog", report);
            WorldRegionCatalog regions = LoadSingleAsset<WorldRegionCatalog>("t:WorldRegionCatalog", report);
            RoadNetworkCatalog roads = LoadSingleAsset<RoadNetworkCatalog>("t:RoadNetworkCatalog", report);

            var prefabSites = new List<WorldWorkSiteIdentity>();
            var sceneSites = new List<WorldWorkSiteIdentity>();
            var contracts = new List<DeliveryContractDefinition>();
            var prefabSiteIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            int prefabCount = 0;
            int missingDeliveryIdentity = 0;
            int missingSupplierIdentity = 0;

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/HeavyHaulers" });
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

                    ContractDeliveryZone[] deliveryZones = root.GetComponentsInChildren<ContractDeliveryZone>(true);
                    for (int j = 0; j < deliveryZones.Length; j++)
                        if (deliveryZones[j].WorkSiteIdentity == null)
                            missingDeliveryIdentity++;

                    MaterialLoadingStation[] loadingStations = root.GetComponentsInChildren<MaterialLoadingStation>(true);
                    for (int j = 0; j < loadingStations.Length; j++)
                    {
                        MaterialLoadingStation station = loadingStations[j];
                        if (station.WorkSiteIdentity == null)
                            missingSupplierIdentity++;
                        else if (station.WorkSiteIdentity.Kind != WorldWorkSiteKind.Supplier &&
                                 station.WorkSiteIdentity.Kind != WorldWorkSiteKind.Quarry)
                            report.AppendLine("- [!] Loading station '" + station.name +
                                "' is attached to non-supplier work-site kind " + station.WorkSiteIdentity.Kind + ".");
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

            string[] contractGuids = AssetDatabase.FindAssets("t:DeliveryContractDefinition", new[] { "Assets/HeavyHaulers" });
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
                        sceneSites.Add(identities[i]);
                        sceneSiteCount++;
                    }
                }
            }

            IReadOnlyList<WorldWorkSiteIdentity> sitesForValidation = sceneSiteCount > 0 ? sceneSites : prefabSites;
            List<string> issues = WorldGameplayLinkValidator.Validate(chunks, regions, roads, sitesForValidation, contracts);
            report.AppendLine("- " + (prefabCount > 0 ? "[x] " : "[ ] ") + "Inspected " + prefabCount + " Heavy Haulers prefabs.");
            report.AppendLine("- " + (missingDeliveryIdentity == 0 ? "[x] " : "[!] ") +
                "Delivery zones missing shared work-site identity: " + missingDeliveryIdentity + ".");
            report.AppendLine("- " + (missingSupplierIdentity == 0 ? "[x] " : "[!] ") +
                "Material loading stations missing shared supplier identity: " + missingSupplierIdentity + ".");
            report.AppendLine("- " + (sceneSiteCount > 0 ? "[x] " : "[ ] ") +
                "Work-site identities in the currently open scene: " + sceneSiteCount + ".");
            report.AppendLine("- " + (contracts.Count > 0 ? "[x] " : "[ ] ") +
                "Delivery contract definitions found: " + contracts.Count + ".");

            if (issues.Count == 0)
                report.AppendLine("- [x] Cross-system catalog and site links passed validation.");
            else
                for (int i = 0; i < issues.Count; i++)
                    report.AppendLine("- [!] " + issues[i]);

            report.AppendLine("- Prefab inspection does not prove scene placement, trigger behaviour, route traversal or runtime persistence; those require Unity integration tests.");
        }

        private static T LoadSingleAsset<T>(string filter, System.Text.StringBuilder report)
            where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets/HeavyHaulers" });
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
