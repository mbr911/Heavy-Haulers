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
            string[] guids = AssetDatabase.FindAssets("t:WorldContentValidationProfile");
            if (guids.Length == 0)
            {
                Debug.LogError("[Heavy Haulers] No WorldContentValidationProfile asset exists. Create one from Assets > Create > Heavy Haulers > World > Content Validation Profile and assign the Atbara catalogs.");
                return;
            }

            int errorCount = 0;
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

            if (errorCount == 0)
                Debug.Log("[Heavy Haulers] World content validation completed with no reported issues.");
            else
                Debug.LogError("[Heavy Haulers] World content validation reported " + errorCount + " issue(s). No assets were modified.");
        }
    }
}
