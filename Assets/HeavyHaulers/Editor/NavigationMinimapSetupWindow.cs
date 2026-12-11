using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    public sealed class NavigationMinimapSetupWindow : EditorWindow
    {
        private RoadNavigationTracker tracker;
        private RoadNetworkCatalog catalog;
        private Transform truck;
        private Canvas targetCanvas;

        [MenuItem("Heavy Haulers/Navigation/Minimap Setup")]
        private static void Open()
        {
            GetWindow<NavigationMinimapSetupWindow>("Minimap Setup");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Borderless Navigation Minimap", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Creates a screen-space minimap under a Canvas. The map has no panel border and fades into the gameplay view.",
                MessageType.Info);

            targetCanvas = (Canvas)EditorGUILayout.ObjectField("Target Canvas", targetCanvas,
                typeof(Canvas), true);
            tracker = (RoadNavigationTracker)EditorGUILayout.ObjectField("Navigation Tracker", tracker,
                typeof(RoadNavigationTracker), true);
            catalog = (RoadNetworkCatalog)EditorGUILayout.ObjectField("Road Catalog", catalog,
                typeof(RoadNetworkCatalog), false);
            truck = (Transform)EditorGUILayout.ObjectField("Active Truck", truck, typeof(Transform), true);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!Application.isEditor))
            {
                if (GUILayout.Button("Create Minimap HUD"))
                    CreateMinimap();
            }

            EditorGUILayout.HelpBox(
                "Assign the tracker, catalog and truck now, or leave them empty and connect them later through NavigationMinimapHUD.Configure().",
                MessageType.None);
        }

        private void CreateMinimap()
        {
            Canvas canvas = targetCanvas;
            if (canvas == null)
                canvas = FindCanvasOnSelection();

            if (canvas == null)
                canvas = CreateCanvas();

            GameObject root = new GameObject("Navigation Minimap", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(root, "Create Navigation Minimap");
            root.transform.SetParent(canvas.transform, false);

            NavigationMinimapHUD hud = Undo.AddComponent<NavigationMinimapHUD>(root);
            hud.Configure(tracker, catalog, truck);

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            targetCanvas = canvas;

            string[] warnings = hud.GetSetupWarnings();
            if (warnings.Length == 0)
                Debug.Log("Navigation minimap created and all required references are assigned.", root);
            else
                Debug.LogWarning("Navigation minimap created with setup items remaining:\n- " +
                    string.Join("\n- ", warnings), root);
        }

        private static Canvas FindCanvasOnSelection()
        {
            GameObject selected = Selection.activeGameObject;
            return selected != null ? selected.GetComponentInParent<Canvas>() : null;
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasObject = new GameObject("Gameplay HUD Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create Gameplay HUD Canvas");

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }
    }

    [CustomEditor(typeof(NavigationMinimapHUD))]
    public sealed class NavigationMinimapHUDEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Setup Diagnostics", EditorStyles.boldLabel);

            NavigationMinimapHUD hud = (NavigationMinimapHUD)target;
            string[] warnings = hud.GetSetupWarnings();
            if (warnings.Length == 0)
                EditorGUILayout.HelpBox("All required minimap references are assigned.", MessageType.Info);
            else
                for (int i = 0; i < warnings.Length; i++)
                    EditorGUILayout.HelpBox(warnings[i], MessageType.Warning);

            if (GUILayout.Button("Open Minimap Setup Wizard"))
                EditorWindow.GetWindow<NavigationMinimapSetupWindow>("Minimap Setup");
        }
    }
}
