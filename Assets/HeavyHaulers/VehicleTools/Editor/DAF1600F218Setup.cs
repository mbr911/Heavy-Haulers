// Builds a DAF 1600 F218 prefab from separately imported OBJ parts and assigns an LODGroup.
// Semantic part roles and pivots are deliberately not guessed.
using UnityEditor;
using UnityEngine;
using System;

public class DAF1600F218Setup : EditorWindow
{
    string lod0Folder = "Assets/HeavyHaulers/Vehicles/DAF1600F218_Source/LOD0_Parts";
    string lod1Folder = "Assets/HeavyHaulers/Vehicles/DAF1600F218_Source/LOD1_Parts";
    string lod2Folder = "Assets/HeavyHaulers/Vehicles/DAF1600F218_Source/LOD2_Parts";
    float measuredLengthMeters = 6.5f; // Placeholder only; replace with a measured specification.
    string prefabFolder = "Assets/HeavyHaulers/Vehicles/DAF1600F218";

    [MenuItem("Heavy Haulers/Vehicle Tools/Build DAF 1600 F218 Prefab")]
    static void Open() => GetWindow<DAF1600F218Setup>("DAF 1600 F218");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Import all OBJ part files first. Each LOD folder must contain 24 model_partN.obj files. Confirm the real overall truck length before building.", MessageType.Info);
        lod0Folder = EditorGUILayout.TextField("LOD0 parts folder", lod0Folder);
        lod1Folder = EditorGUILayout.TextField("LOD1 parts folder", lod1Folder);
        lod2Folder = EditorGUILayout.TextField("LOD2 parts folder", lod2Folder);
        measuredLengthMeters = EditorGUILayout.FloatField("Measured overall length (m)", measuredLengthMeters);
        prefabFolder = EditorGUILayout.TextField("Prefab folder", prefabFolder);
        EditorGUILayout.HelpBox("The wizard keeps all 24 mesh parts separate. It does not invent UVs, textures, semantic part roles, pivots, colliders or animation.", MessageType.Warning);
        using (new EditorGUI.DisabledScope(measuredLengthMeters <= 0.1f))
            if (GUILayout.Button("Create DAF prefab with LODGroup")) Build();
    }

    GameObject[] LoadParts(string folder)
    {
        var result = new GameObject[24];
        for (int i = 0; i < 24; i++)
        {
            string path = folder.TrimEnd('/') + "/model_part" + i + ".obj";
            result[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!result[i]) throw new Exception("Missing imported OBJ: " + path);
        }
        return result;
    }

    void Build()
    {
        GameObject[] a, b, c;
        try { a = LoadParts(lod0Folder); b = LoadParts(lod1Folder); c = LoadParts(lod2Folder); }
        catch (Exception e) { EditorUtility.DisplayDialog("DAF setup", e.Message, "OK"); return; }

        GameObject root = new GameObject("DAF_1600_F218");
        Transform[] lodRoots = new Transform[3];
        GameObject[][] sets = { a, b, c };
        string[] labels = { "LOD0", "LOD1", "LOD2" };

        try
        {
            for (int level = 0; level < 3; level++)
            {
                GameObject group = new GameObject(labels[level]);
                group.transform.SetParent(root.transform, false);
                lodRoots[level] = group.transform;
                for (int i = 0; i < 24; i++)
                {
                    GameObject part = (GameObject)PrefabUtility.InstantiatePrefab(sets[level][i]);
                    if (!part) part = Instantiate(sets[level][i]);
                    part.name = "model_part" + i;
                    part.transform.SetParent(group.transform, false);
                    part.transform.localPosition = Vector3.zero;
                    part.transform.localRotation = Quaternion.identity;
                    part.transform.localScale = Vector3.one;
                }
            }

            // Derive scale only from LOD0 so simplified LOD bounds cannot change vehicle dimensions.
            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (var renderer in lodRoots[0].GetComponentsInChildren<Renderer>(true))
            {
                if (first) { bounds = renderer.bounds; first = false; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (first || bounds.size.magnitude < 0.0001f)
                throw new Exception("No LOD0 renderers found in imported OBJ parts.");

            float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            float uniformScale = measuredLengthMeters / longest;
            root.transform.localScale = Vector3.one * uniformScale;
            root.transform.position = -bounds.center * uniformScale;

            var lodGroup = root.AddComponent<LODGroup>();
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
            string prefabPath = prefabFolder + "/DAF_1600_F218.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            EditorUtility.DisplayDialog("DAF setup", "Prefab and LODGroup created. Inspect orientation, scale and transitions. Materials, pivots, rigging, colliders and Android testing remain separate tasks.", "OK");
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog("DAF setup failed", e.Message, "OK");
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
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}