#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    public static class TruckCandidateInspectionSceneBuilder
    {
        private const string ScenePath = "Assets/HeavyHaulers/Scenes/TruckCandidates_Inspection.unity";
        private static readonly string[] PrefabPaths =
        {
            "Assets/HeavyHaulers/Vehicles/ExternalCandidates/Tevy/Prefabs/Tevy_Visual.prefab",
            "Assets/HeavyHaulers/Vehicles/ExternalCandidates/Vinish/Prefabs/Vinish_Visual.prefab"
        };
        private static readonly string[] Labels = { "TEVY — 6 WHEEL / 3 AXLE", "VINISH — 8 WHEEL / 4 AXLE" };

        [MenuItem("Heavy Haulers/Assets/Generate Candidate Inspection Scene")]
        public static void Generate()
        {
            GameObject tevy = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPaths[0]);
            GameObject vinish = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPaths[1]);
            if (tevy == null || vinish == null)
            {
                EditorUtility.DisplayDialog("Candidate prefabs missing",
                    "Run Heavy Haulers > Assets > Install Tevy and Vinish Candidates first.", "OK");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Inspection_Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(8f, 1f, 8f);

            PlaceCandidate(tevy, "Tevy_Inspection_Instance", -5f, Labels[0]);
            PlaceCandidate(vinish, "Vinish_Inspection_Instance", 5f, Labels[1]);

            GameObject lightObject = new GameObject("Inspection_Directional_Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject cameraObject = new GameObject("Inspection_Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 150f;
            cameraObject.transform.position = new Vector3(0f, 6.5f, -17f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.8f, 0f));
            camera.tag = "MainCamera";

            GameObject noteObject = new GameObject("Inspection_Instructions");
            TextMesh note = noteObject.AddComponent<TextMesh>();
            note.text = "HEAVY HAULERS — CANDIDATE MODEL REVIEW\nVisual scale, orientation, materials and rig references only. Not a drivable test scene.";
            note.fontSize = 36;
            note.characterSize = 0.12f;
            note.anchor = TextAnchor.MiddleCenter;
            note.alignment = TextAlignment.Center;
            noteObject.transform.position = new Vector3(0f, 5.2f, 4.5f);
            noteObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Inspection scene generated",
                "Saved " + ScenePath + ". Open it to inspect both candidate prefabs side by side.", "OK");
            Debug.Log("[Heavy Haulers] Candidate inspection scene generated: " + ScenePath);
        }

        private static void PlaceCandidate(GameObject prefab, string instanceName, float xOffset, string label)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = instanceName;
            LODGroup lodGroup = instance.GetComponent<LODGroup>();
            if (lodGroup != null)
                lodGroup.ForceLOD(0);
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException("Candidate prefab has no renderers: " + prefab.name);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            instance.transform.position = new Vector3(
                xOffset - bounds.center.x,
                -bounds.min.y,
                -bounds.center.z);

            GameObject labelObject = new GameObject(instanceName + "_Label");
            TextMesh text = labelObject.AddComponent<TextMesh>();
            text.text = label;
            text.fontSize = 48;
            text.characterSize = 0.1f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            labelObject.transform.position = new Vector3(xOffset, 4.3f, 4.8f);
            labelObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }
}
#endif
