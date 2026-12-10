// Builds a DAF 1600 F218 prefab from separately imported OBJ parts and assigns an LODGroup.
// Semantic part roles and pivots are deliberately not guessed.
using UnityEditor;
using UnityEngine;
using System;

public class DAF1600F218Setup : EditorWindow
{
    private const int ExpectedPartCount = 24;

    string lod0Folder = "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD0_Parts";
    string lod1Folder = "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD1_Parts";
    string lod2Folder = "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD2_Parts";
    float measuredLengthMeters;
    string prefabFolder = "Assets/HeavyHaulers/Vehicles/DAF1600F218/Prefabs";

    [MenuItem("Heavy Haulers/Vehicle Tools/Build DAF 1600 F218 Prefab")]
    static void Open() => GetWindow<DAF1600F218Setup>("DAF 1600 F218");

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Import all OBJ part files first. Each LOD folder must contain 24 model_partN.obj files. " +
            "The measured overall vehicle length is required; no assumed default is provided.",
            MessageType.Info);

        lod0Folder = EditorGUILayout.TextField("LOD0 parts folder", lod0Folder);
        lod1Folder = EditorGUILayout.TextField("LOD1 parts folder", lod1Folder);
        lod2Folder = EditorGUILayout.TextField("LOD2 parts folder", lod2Folder);
        measuredLengthMeters = EditorGUILayout.FloatField("Measured overall length (m)", measuredLengthMeters);
        prefabFolder = EditorGUILayout.TextField("Prefab folder", prefabFolder);

        EditorGUILayout.HelpBox(
            "The wizard keeps all 24 mesh parts separate and derives uniform scale from LOD0 bounds. " +
            "It does not invent UVs, textures, semantic part roles, pivots, colliders or animation. " +
            "Inspect model orientation before accepting the generated prefab.",
            MessageType.Warning);

        bool validLength = IsValidMeasuredLength(measuredLengthMeters);
        if (!validLength)
            EditorGUILayout.HelpBox("Enter a measured length greater than 0.1 m to enable prefab creation.", MessageType.Warning);

        using (new EditorGUI.DisabledScope(!validLength || string.IsNullOrWhiteSpace(prefabFolder)))
        {
            if (GUILayout.Button("Create DAF prefab with LODGroup"))
                Build();
        }
    }

    static bool IsValidMeasuredLength(float value) =>
        !float.IsNaN(value) && !float.IsInfinity(value) && value > 0.1f;

    GameObject[] LoadParts(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new Exception("An LOD folder path is empty.");

        var result = new GameObject[ExpectedPartCount];
        for (int i = 0; i < ExpectedPartCount; i++)
        {
            string path = folder.TrimEnd('/') + "/model_part" + i + ".obj";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                throw new Exception("Missing imported OBJ: " + path);

            if (asset.GetComponentsInChildren<Renderer>(true).Length == 0)
                throw new Exception("Imported OBJ has no renderable mesh: " + path);

            result[i] = asset;
        }

        return result;
    }

    void Build()
    {
        if (!IsValidMeasuredLength(measuredLengthMeters))
        {
            EditorUtility.DisplayDialog(
                "DAF setup",
                "Enter a measured overall vehicle length greater than 0.1 m. An assumed value is not accepted.",
                "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(prefabFolder))
        {
            EditorUtility.DisplayDialog("DAF setup", "Choose a valid prefab output folder.", "OK");
            return;
        }

        GameObject[] lod0Parts;
        GameObject[] lod1Parts;
        GameObject[] lod2Parts;
        try
        {
            lod0Parts = LoadParts(lod0Folder);
            lod1Parts = LoadParts(lod1Folder);
            lod2Parts = LoadParts(lod2Folder);
        }
        catch (Exception exception)
        {
            EditorUtility.DisplayDialog("DAF setup", exception.Message, "OK");
            return;
        }

        GameObject root = new GameObject("DAF_1600_F218");
        try
        {
            Transform[] lodRoots = new Transform[3];
            GameObject[][] partSets = { lod0Parts, lod1Parts, lod2Parts };
            string[] labels = { "LOD0", "LOD1", "LOD2" };

            for (int level = 0; level < partSets.Length; level++)
            {
                GameObject group = new GameObject(labels[level]);
                group.transform.SetParent(root.transform, false);
                lodRoots[level] = group.transform;

                for (int i = 0; i < ExpectedPartCount; i++)
                {
                    GameObject part = (GameObject)PrefabUtility.InstantiatePrefab(partSets[level][i]);
                    if (part == null)
                        part = Instantiate(partSets[level][i]);

                    part.name = "model_part" + i;
                    part.transform.SetParent(group.transform, false);
                    part.transform.localPosition = Vector3.zero;
                    part.transform.localRotation = Quaternion.identity;
                    part.transform.localScale = Vector3.one;
                }
            }

            // Use LOD0 bounds only so simplification cannot change the measured vehicle size.
            Bounds sourceBounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            foreach (Renderer renderer in lodRoots[0].GetComponentsInChildren<Renderer>(true))
            {
                if (!hasBounds)
                {
                    sourceBounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    sourceBounds.Encapsulate(renderer.bounds);
                }
            }

            if (!hasBounds || sourceBounds.size.magnitude < 0.0001f)
                throw new Exception("No valid LOD0 renderer bounds were found.");

            float longestAxis = Mathf.Max(sourceBounds.size.x, Mathf.Max(sourceBounds.size.y, sourceBounds.size.z));
            if (longestAxis < 0.0001f)
                throw new Exception("The LOD0 model bounds are too small to calculate a safe scale.");

            float uniformScale = measuredLengthMeters / longestAxis;
            root.transform.localScale = Vector3.one * uniformScale;
            root.transform.position = -sourceBounds.center * uniformScale;

            LODGroup lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.60f, lodRoots[0].GetComponentsInChildren<Renderer>(true)),
                new LOD(0.25f, lodRoots[1].GetComponentsInChildren<Renderer>(true)),
                new LOD(0.08f, lodRoots[2].GetComponentsInChildren<Renderer>(true))
            });
            lodGroup.fadeMode = LODFadeMode.CrossFade;
            lodGroup.animateCrossFading = true;
            lodGroup.RecalculateBounds();

            EnsureFolder(prefabFolder);
            string prefabPath = prefabFolder.TrimEnd('/') + "/DAF_1600_F218.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (savedPrefab == null)
                throw new Exception("Unity did not return a saved prefab asset at: " + prefabPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = savedPrefab;

            EditorUtility.DisplayDialog(
                "DAF setup",
                "Prefab and LODGroup created. Verify orientation, measured scale and LOD transitions. " +
                "Materials, semantic part roles, pivots, rigging, colliders, vehicle physics and Android testing remain separate tasks.",
                "OK");
        }
        catch (Exception exception)
        {
            EditorUtility.DisplayDialog("DAF setup failed", exception.Message, "OK");
        }
        finally
        {
            DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        if (parts.Length == 0 || parts[0] != "Assets")
            throw new Exception("Prefab output must be inside the Assets folder.");

        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                if (AssetDatabase.CreateFolder(current, parts[i]) == string.Empty)
                    throw new Exception("Could not create Unity folder: " + next);
            }
            current = next;
        }
    }
}