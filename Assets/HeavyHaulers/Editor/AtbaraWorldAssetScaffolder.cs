using System;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public static class AtbaraWorldAssetScaffolder
    {
        private const string Folder = "Assets/HeavyHaulers/World/Atbara";

        [MenuItem("Heavy Haulers/World/Create Atbara Asset Shells")]
        public static void CreateAtbaraAssetShells()
        {
            string[] paths =
            {
                Folder + "/Atbara_GeographicReference.asset",
                Folder + "/Atbara_ChunkCatalog.asset",
                Folder + "/Atbara_RegionCatalog.asset",
                Folder + "/Atbara_FeatureCatalog.asset",
                Folder + "/Atbara_RoadNetwork.asset",
                Folder + "/Atbara_ContentProfile.asset",
                Folder + "/Atbara_MapDefinition.asset",
                Folder + "/WorldMapCatalog.asset"
            };

            for (int i = 0; i < paths.Length; i++)
            {
                if (AssetDatabase.LoadMainAssetAtPath(paths[i]) != null)
                {
                    EditorUtility.DisplayDialog(
                        "Atbara assets already exist",
                        "At least one Atbara world asset already exists. Nothing was changed. Review the existing assets instead of overwriting them.",
                        "OK");
                    return;
                }
            }

            EnsureFolder("Assets/HeavyHaulers/World");
            EnsureFolder(Folder);

            WorldGeographicReference geographic = Create<WorldGeographicReference>(paths[0]);
            WorldChunkCatalog chunks = Create<WorldChunkCatalog>(paths[1]);
            WorldRegionCatalog regions = Create<WorldRegionCatalog>(paths[2]);
            WorldMapFeatureCatalog features = Create<WorldMapFeatureCatalog>(paths[3]);
            RoadNetworkCatalog roads = Create<RoadNetworkCatalog>(paths[4]);
            WorldContentValidationProfile profile = Create<WorldContentValidationProfile>(paths[5]);
            WorldMapDefinition map = Create<WorldMapDefinition>(paths[6]);
            WorldMapCatalog mapCatalog = Create<WorldMapCatalog>(paths[7]);

            chunks.chunkSizeMetres = 256f;
            chunks.chunks = Array.Empty<WorldChunkEntry>();
            EditorUtility.SetDirty(chunks);

            SetInt(geographic, "utmZone", 36);
            SetBool(geographic, "northernHemisphere", true);
            SetDouble(geographic, "originLatitude", 17.735d);
            SetDouble(geographic, "originLongitude", 33.9d);
            SetString(geographic, "horizontalCrs", "EPSG:32636");
            SetString(geographic, "verticalDatum", "EGM2008 (EPSG:3855)");
            SetBool(geographic, "originElevationConfirmedFromSource", false);

            SetReference(profile, "geographicReference", geographic);
            SetReference(profile, "chunkCatalog", chunks);
            SetReference(profile, "regionCatalog", regions);
            SetReference(profile, "featureCatalog", features);
            SetReference(profile, "roadNetworkCatalog", roads);

            SetString(map, "mapId", "atbara-core");
            SetString(map, "displayNameArabic", "عطبرة");
            SetString(map, "displayNameEnglish", "Atbara");
            SetString(map, "description", "The first offline launch world for Heavy Haulers, covering the approved connected Atbara region.");
            SetBool(map, "launchMap", true);
            SetBool(map, "playableOffline", true);
            SetVector3(map, "chunkWorldOrigin", Vector3.zero);
            SetReference(map, "contentProfile", profile);
            SetString(map, "requiredAttribution",
                "Map data © OpenStreetMap contributors, ODbL 1.0. Elevation: FABDEM V1-2, University of Bristol, CC BY-NC-SA 4.0. Preserve the full source attribution and licence terms in the shipped credits.");

            SerializedObject catalogObject = new SerializedObject(mapCatalog);
            SerializedProperty maps = catalogObject.FindProperty("maps");
            if (maps == null)
                throw new InvalidOperationException("WorldMapCatalog.maps serialized field was not found.");
            maps.arraySize = 1;
            maps.GetArrayElementAtIndex(0).objectReferenceValue = map;
            catalogObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mapCatalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = mapCatalog;

            EditorUtility.DisplayDialog(
                "Atbara asset shells created",
                "Created the Atbara geographic, chunk, region, feature, road, validation-profile and map-catalog assets. They are intentionally empty and will fail world validation until real GIS-derived data is imported. The origin elevation remains unconfirmed; sample it from FABDEM before enabling the production map.",
                "OK");
        }

        private static T Create<T>(string path) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            string folderName = path.Substring(separator + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static SerializedProperty RequiredProperty(UnityEngine.Object target, string name,
            out SerializedObject serializedObject)
        {
            serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(name);
            if (property == null)
                throw new InvalidOperationException(target.GetType().Name + "." + name + " was not found.");
            return property;
        }

        private static void SetString(UnityEngine.Object target, string name, string value)
        {
            SerializedProperty property = RequiredProperty(target, name, out SerializedObject so);
            property.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetBool(UnityEngine.Object target, string name, bool value)
        {
            SerializedProperty property = RequiredProperty(target, name, out SerializedObject so);
            property.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetInt(UnityEngine.Object target, string name, int value)
        {
            SerializedProperty property = RequiredProperty(target, name, out SerializedObject so);
            property.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetDouble(UnityEngine.Object target, string name, double value)
        {
            SerializedProperty property = RequiredProperty(target, name, out SerializedObject so);
            property.doubleValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetVector3(UnityEngine.Object target, string name, Vector3 value)
        {
            SerializedProperty property = RequiredProperty(target, name, out SerializedObject so);
            property.vector3Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetReference(UnityEngine.Object target, string name, UnityEngine.Object value)
        {
            SerializedProperty property = RequiredProperty(target, name, out SerializedObject so);
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
