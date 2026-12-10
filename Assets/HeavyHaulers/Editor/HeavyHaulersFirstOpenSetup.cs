#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    [InitializeOnLoad]
    public static class HeavyHaulersFirstOpenSetup
    {
        private const string Root = "Assets/HeavyHaulers";
        private const string ReportPath = Root + "/Generated/Setup/UNITY_FIRST_OPEN_REPORT.md";
        private const string SessionKey = "HeavyHaulers.FirstOpenSetup.Completed";

        private static readonly string[] RequiredFolders =
        {
            "Assets/HeavyHaulers/AssetIntake/OriginalModels",
            "Assets/HeavyHaulers/AssetIntake/WorkingModels",
            "Assets/HeavyHaulers/AssetIntake/ReferenceImages",
            "Assets/HeavyHaulers/AssetIntake/SourceDocuments",
            "Assets/HeavyHaulers/Vehicles/Shared/Materials",
            "Assets/HeavyHaulers/Vehicles/Shared/Textures",
            "Assets/HeavyHaulers/Vehicles/Shared/Prefabs",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/References",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Models",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/References",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Models",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/References",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Models",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/References",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Models",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/References",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Models",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/References",
            "Assets/HeavyHaulers/WorkshopParts/Definitions",
            "Assets/HeavyHaulers/Generated/Setup",
            "Assets/HeavyHaulers/Generated/AssetReports",
            "Assets/HeavyHaulers/Generated/Prototypes",
            "Assets/HeavyHaulers/Generated/LODs",
            "Assets/HeavyHaulers/Generated/Prefabs"
        };

        static HeavyHaulersFirstOpenSetup()
        {
            EditorApplication.delayCall += RunFirstOpenSetup;
        }

        [MenuItem("Heavy Haulers/Project/Prepare First Unity Session")]
        public static void PrepareFromMenu()
        {
            EnsureProjectLayout();
            WriteReadinessReport();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SessionState.SetBool(SessionKey, true);
            Debug.Log("[Heavy Haulers] Unity workspace folders and first-open report are ready.");
            EditorUtility.DisplayDialog("Heavy Haulers Setup",
                "Workspace folders and the readiness report are ready. No source models were modified and no external assets were downloaded.",
                "OK");
            UnityEngine.Object report = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ReportPath);
            if (report != null) Selection.activeObject = report;
        }

        [MenuItem("Heavy Haulers/Project/Generate Approved Prototype World")]
        private static void GeneratePrototypeWorld()
        {
            EnsureProjectLayout();
            WorldTerrainPrototypeGenerator.Generate();
        }

        [MenuItem("Heavy Haulers/Project/Run Project Readiness Check")]
        private static void RunReadinessCheck()
        {
            EnsureProjectLayout();
            WriteReadinessReport();
            AssetDatabase.Refresh();
            UnityEngine.Object report = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ReportPath);
            if (report != null)
            {
                Selection.activeObject = report;
                EditorGUIUtility.PingObject(report);
            }
            Debug.Log("[Heavy Haulers] Readiness report refreshed: " + ReportPath);
        }

        private static void RunFirstOpenSetup()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)\n            {\n                EditorApplication.delayCall += RunFirstOpenSetup;\n                return;\n            }
            EnsureProjectLayout();
            if (!SessionState.GetBool(SessionKey, false))
            {
                if (AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>("Assets/HeavyHaulers/GeneratedWorld/WorldChunkCatalog.asset") == null)
                {
                    WorldTerrainPrototypeGenerator.GenerateForFirstOpen();
                }
                WriteReadinessReport();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                SessionState.SetBool(SessionKey, true);
                Debug.Log("[Heavy Haulers] First-open preparation completed. Use Heavy Haulers > Project for the next setup actions.");
            }
        }

        private static void EnsureProjectLayout()
        {
            foreach (string folder in RequiredFolders) EnsureFolder(folder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            if (separator <= 0) return;
            string parent = path.Substring(0, separator);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (AssetDatabase.IsValidFolder(parent))
                AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
        }

        private static void WriteReadinessReport()
        {
            StringBuilder report = new StringBuilder();
            report.AppendLine("# Heavy Haulers — First Unity Open Readiness");
            report.AppendLine();
            report.AppendLine("- Generated: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC");
            report.AppendLine("- Unity editor: " + Application.unityVersion);
            report.AppendLine("- Target baseline: Unity 6000.6.0f1");
            report.AppendLine();
            report.AppendLine("## Workspace");
            foreach (string folder in RequiredFolders)
                report.AppendLine("- " + (AssetDatabase.IsValidFolder(folder) ? "[x] " : "[ ] ") + folder);
            report.AppendLine();
            report.AppendLine("## Imported model inventory");
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/HeavyHaulers" });
            if (modelGuids.Length == 0) report.AppendLine("- No imported model assets found yet.");
            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                report.AppendLine("- " + path);
            }
            report.AppendLine();
            report.AppendLine("## Existing project integration gates");
            report.AppendLine("- [ ] Open and resolve all Unity Console compile errors.");
            report.AppendLine("- [ ] Run Heavy Haulers Editor tests once compilation is clean.");
            report.AppendLine("- [ ] Import the original DAF FBX into AssetIntake/OriginalModels; keep the source unchanged.");
            report.AppendLine("- [ ] Run Heavy Haulers > Assets > Analyze Selected Model on the imported DAF model.");
            report.AppendLine("- [ ] Create a cleaned working copy and author LODs only after inspecting the audit.");
            report.AppendLine("- [ ] Generate the 5x5 prototype world from Heavy Haulers > Project > Generate Approved Prototype World.");
            report.AppendLine("- [ ] Validate terrain seams, surfaces, colliders and chunk loading in the Editor.");
            report.AppendLine("- [ ] Create the first playable test scene only after a validated truck prefab and input bindings exist.");
            report.AppendLine();
            report.AppendLine("## Safety and provenance");
            report.AppendLine("- First-open setup creates folders and this report only; it never overwrites source assets.");
            report.AppendLine("- It does not download models, textures, packages or manufacturer documents automatically.");
            report.AppendLine("- External assets must have a known source, licence/usage permission and truck identity before import.");
            report.AppendLine("- Prototype generation is a separate explicit action because it creates/updates terrain assets.");
            report.AppendLine("- Missing production models, measurements and manufacturer references remain visible blockers; no geometry or fitment is fabricated.");
            report.AppendLine();
            report.AppendLine("This report is an editor-side preparation checklist, not proof that the project compiles or runs.");
            File.WriteAllText(ReportPath, report.ToString(), new UTF8Encoding(false));
        }
    }
}
#endif
