#if UNITY_EDITOR
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public sealed class WorkSitePrefabAuthoringWindow : EditorWindow
    {
        private string siteId = "supplier-new";
        private string regionId = "prototype-central";
        private string routeId = "prototype-main-route";
        private WorldWorkSiteKind kind = WorldWorkSiteKind.Supplier;
        private bool acceptsDeliveries;
        private float maximumRoadAccessDistance = 12f;

        [MenuItem("Heavy Haulers/World/Create Work-Site Prefab")]
        private static void Open()
        {
            GetWindow<WorkSitePrefabAuthoringWindow>("Work-Site Authoring");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Work-site identity", EditorStyles.boldLabel);
            siteId = EditorGUILayout.TextField("Stable Site ID", siteId);
            regionId = EditorGUILayout.TextField("Region ID", regionId);
            kind = (WorldWorkSiteKind)EditorGUILayout.EnumPopup("Site Kind", kind);
            acceptsDeliveries = EditorGUILayout.Toggle("Accepts Contract Deliveries", acceptsDeliveries);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Road access", EditorStyles.boldLabel);
            routeId = EditorGUILayout.TextField("Road Route ID", routeId);
            maximumRoadAccessDistance = EditorGUILayout.FloatField(
                "Access Envelope (m)", maximumRoadAccessDistance);

            EditorGUILayout.HelpBox(
                "Creates an editable prefab shell with shared identity, road-access point and the required trigger component. " +
                "Material, stockpile, contract, visual, and physical entrance data remain intentionally unconfigured.",
                MessageType.Info);

            using (new EditorGUI.DisabledScope(
                string.IsNullOrWhiteSpace(siteId) ||
                string.IsNullOrWhiteSpace(regionId) ||
                string.IsNullOrWhiteSpace(routeId) ||
                maximumRoadAccessDistance < 0f ||
                float.IsNaN(maximumRoadAccessDistance) ||
                float.IsInfinity(maximumRoadAccessDistance)))
            {
                if (GUILayout.Button("Create Work-Site Prefab"))
                    CreatePrefab();
            }
        }

        private void CreatePrefab()
        {
            string safeId = MakeSafeAssetName(siteId.Trim());
            string folder = "Assets/HeavyHaulers/World/WorkSites";
            EnsureFolder(folder);
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + safeId + ".prefab");

            GameObject root = CreateAuthoringRoot(
                siteId.Trim(), regionId.Trim(), kind, acceptsDeliveries,
                routeId.Trim(), maximumRoadAccessDistance);
            root.name = safeId;
            try
            {
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (prefab == null)
                    throw new System.InvalidOperationException("Unity did not create the work-site prefab.");
                AssetDatabase.SaveAssets();
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                EditorUtility.DisplayDialog(
                    "Work-site prefab created",
                    "Created an authoring shell at:\n" + path +
                    "\n\nComplete its material/contract references, visuals and physical entrance before using it in gameplay.",
                    "OK");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        public static GameObject CreateAuthoringRoot(
            string siteId,
            string regionId,
            WorldWorkSiteKind kind,
            bool acceptsDeliveries,
            string routeId,
            float maximumRoadAccessDistance)
        {
            if (string.IsNullOrWhiteSpace(siteId) || siteId != siteId.Trim())
                throw new System.ArgumentException("A stable site ID is required.", nameof(siteId));
            if (string.IsNullOrWhiteSpace(regionId) || regionId != regionId.Trim())
                throw new System.ArgumentException("A region ID is required.", nameof(regionId));
            if (string.IsNullOrWhiteSpace(routeId) || routeId != routeId.Trim())
                throw new System.ArgumentException("A road route ID is required.", nameof(routeId));
            if (!System.Enum.IsDefined(typeof(WorldWorkSiteKind), kind))
                throw new System.ArgumentOutOfRangeException(nameof(kind));
            if (float.IsNaN(maximumRoadAccessDistance) ||
                float.IsInfinity(maximumRoadAccessDistance) || maximumRoadAccessDistance < 0f)
                throw new System.ArgumentOutOfRangeException(nameof(maximumRoadAccessDistance));

            var root = new GameObject(siteId);
            WorldWorkSiteIdentity identity = root.AddComponent<WorldWorkSiteIdentity>();
            SetSerializedValue(identity, "siteId", siteId);
            SetSerializedValue(identity, "regionId", regionId);
            SetSerializedValue(identity, "kind", kind);
            SetSerializedValue(identity, "acceptsContractDeliveries", acceptsDeliveries);

            var entrance = new GameObject("RoadAccessPoint");
            entrance.transform.SetParent(root.transform, false);
            WorldWorkSiteRoadAccess access = root.AddComponent<WorldWorkSiteRoadAccess>();
            SetSerializedValue(access, "routeId", routeId);
            SetSerializedValue(access, "accessPoint", entrance.transform);
            SetSerializedValue(access, "maximumAccessDistanceMetres", maximumRoadAccessDistance);

            bool hasSupplierStation =
                kind == WorldWorkSiteKind.Supplier || kind == WorldWorkSiteKind.Quarry;
            if (hasSupplierStation || acceptsDeliveries)
            {
                BoxCollider trigger = root.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(12f, 3f, 12f);
                trigger.center = new Vector3(0f, 1.5f, 0f);
            }

            if (hasSupplierStation)
            {
                MaterialLoadingStation station = root.AddComponent<MaterialLoadingStation>();
                SetSerializedValue(station, "stockpileId", siteId + ".stockpile");
                SetSerializedValue(station, "workSiteIdentity", identity);
            }

            if (acceptsDeliveries)
            {
                root.AddComponent<WorkSiteConstructionProgress>();
                ContractDeliveryZone zone = root.AddComponent<ContractDeliveryZone>();
                SetSerializedValue(zone, "deliverySiteId", siteId);
                SetSerializedValue(zone, "workSiteIdentity", identity);
            }

            return root;
        }

        private static void SetSerializedValue(Object target, string propertyName, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new System.InvalidOperationException(
                    "Serialized property not found: " + target.GetType().Name + "." + propertyName);
            if (value is string text) property.stringValue = text;
            else if (value is bool flag) property.boolValue = flag;
            else if (value is float number) property.floatValue = number;
            else if (value is WorldWorkSiteKind siteKind) property.enumValueIndex = (int)siteKind;
            else if (value is Object reference) property.objectReferenceValue = reference;
            else throw new System.ArgumentException("Unsupported serialized value type.", nameof(value));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string MakeSafeAssetName(string value)
        {
            foreach (char invalid in System.IO.Path.GetInvalidFileNameChars())
                value = value.Replace(invalid, '-');
            return value.Replace('/', '-').Replace('\\', '-');
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
    }
}
#endif
