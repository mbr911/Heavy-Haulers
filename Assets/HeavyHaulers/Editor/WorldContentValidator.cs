using System.Collections.Generic;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public static class WorldContentValidator
    {
        [MenuItem("Heavy Haulers/World/Validate Assigned World Content")]
        public static void ValidateAssignedWorldContent()
        {
            int errorCount = 0;
            string[] guids = AssetDatabase.FindAssets("t:WorldContentValidationProfile");
            if (guids.Length == 0)
            {
                errorCount++;
                Debug.LogError("[Heavy Haulers] No WorldContentValidationProfile asset exists. Create one from Assets > Create > Heavy Haulers > World > Content Validation Profile and assign the Atbara catalogs.");
            }

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                WorldContentValidationProfile profile =
                    AssetDatabase.LoadAssetAtPath<WorldContentValidationProfile>(path);
                if (profile == null)
                    continue;

                List<string> issues = profile.Validate();
                if (issues.Count == 0)
                {
                    Debug.Log("[Heavy Haulers] World content profile is internally consistent: " + path, profile);
                    continue;
                }

                errorCount += issues.Count;
                for (int issueIndex = 0; issueIndex < issues.Count; issueIndex++)
                    Debug.LogError("[Heavy Haulers] " + path + ": " + issues[issueIndex], profile);
            }

            string[] mapCatalogGuids = AssetDatabase.FindAssets("t:WorldMapCatalog");
            if (mapCatalogGuids.Length == 0)
            {
                errorCount++;
                Debug.LogError("[Heavy Haulers] No WorldMapCatalog asset exists. Create one and register the offline Atbara launch map.");
            }
            for (int i = 0; i < mapCatalogGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(mapCatalogGuids[i]);
                WorldMapCatalog catalog = AssetDatabase.LoadAssetAtPath<WorldMapCatalog>(path);
                if (catalog == null)
                    continue;

                List<string> mapIssues = catalog.Validate();
                if (mapIssues.Count == 0)
                {
                    Debug.Log("[Heavy Haulers] Map catalog is internally consistent: " + path, catalog);
                    continue;
                }

                errorCount += mapIssues.Count;
                for (int issueIndex = 0; issueIndex < mapIssues.Count; issueIndex++)
                    Debug.LogError("[Heavy Haulers] " + path + ": " + mapIssues[issueIndex], catalog);
            }

            if (errorCount == 0)
                Debug.Log("[Heavy Haulers] World content validation completed with no reported issues.");
            else
                Debug.LogError("[Heavy Haulers] World content validation reported " + errorCount + " issue(s). No assets were modified.");
        }
    }
}
