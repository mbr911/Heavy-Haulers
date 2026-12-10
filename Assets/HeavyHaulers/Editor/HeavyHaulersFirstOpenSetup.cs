#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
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
            "Assets/HeavyHaulers/World/WorkSites",
            "Assets/HeavyHaulers/World/Regions",
            "Assets/HeavyHaulers/World/Roads",
            "Assets/HeavyHaulers/World/Contracts",
            "Assets/HeavyHaulers/Vehicles/Shared/Materials",
            "Assets/HeavyHaulers/Vehicles/Shared/Textures",
            "Assets/HeavyHaulers/Vehicles/Shared/Meshes",
            "Assets/HeavyHaulers/Vehicles/Shared/Prefabs",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD0_Parts",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD1_Parts",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD2_Parts",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/References",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Materials",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Textures",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/Prefabs",
            "Assets/HeavyHaulers/Vehicles/DAF1600F218/WorkshopParts",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Models",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Models/LOD0_Parts",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Models/LOD1_Parts",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Models/LOD2_Parts",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/References",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Materials",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Textures",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/Prefabs",
            "Assets/HeavyHaulers/Vehicles/ToyotaDA116/WorkshopParts",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Models",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Models/LOD0_Parts",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Models/LOD1_Parts",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Models/LOD2_Parts",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/References",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Materials",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Textures",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/Prefabs",
            "Assets/HeavyHaulers/Vehicles/ShacmanF3000/WorkshopParts",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Models",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Models/LOD0_Parts",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Models/LOD1_Parts",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Models/LOD2_Parts",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/References",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Materials",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Textures",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/Prefabs",
            "Assets/HeavyHaulers/Vehicles/RenaultKerax38034/WorkshopParts",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Models",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Models/LOD0_Parts",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Models/LOD1_Parts",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Models/LOD2_Parts",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/References",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Materials",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Textures",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/Prefabs",
            "Assets/HeavyHaulers/Vehicles/Hino700ZS4041/WorkshopParts",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Models",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Models/LOD0_Parts",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Models/LOD1_Parts",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Models/LOD2_Parts",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/References",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Materials",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Textures",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/Prefabs",
            "Assets/HeavyHaulers/Vehicles/UralNEXT55571/WorkshopParts",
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
            if (AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>("Assets/HeavyHaulers/GeneratedWorld/WorldChunkCatalog.asset") == null)
                WorldTerrainPrototypeGenerator.GenerateForFirstOpen();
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
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunFirstOpenSetup;
                return;
            }

            EnsureProjectLayout();
            if (!SessionState.GetBool(SessionKey, false))
            {
                if (AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>("Assets/HeavyHaulers/GeneratedWorld/WorldChunkCatalog.asset") == null)
                    WorldTerrainPrototypeGenerator.GenerateForFirstOpen();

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


        private static void AppendGeneratedWorldReadiness(StringBuilder report)
        {
            report.AppendLine("## Generated world and integration assets");

            const string chunkCatalogPath = "Assets/HeavyHaulers/GeneratedWorld/WorldChunkCatalog.asset";
            WorldChunkCatalog chunkCatalog = AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>(chunkCatalogPath);
            if (chunkCatalog == null)
            {
                report.AppendLine("- [ ] World chunk catalog is missing: " + chunkCatalogPath);
            }
            else
            {
                bool valid = chunkCatalog.Validate(out List<string> issues);
                int chunkCount = chunkCatalog.chunks == null ? 0 : chunkCatalog.chunks.Length;
                bool expectedPrototypeSize = chunkCount == 25;
                bool expectedPrototypeCoordinates = expectedPrototypeSize;
                if (expectedPrototypeCoordinates)
                {
                    for (int x = -2; x <= 2; x++)
                    for (int z = -2; z <= 2; z++)
                        if (!chunkCatalog.TryGetPrefab(new Vector2Int(x, z), out _))
                            expectedPrototypeCoordinates = false;
                }
                report.AppendLine("- " + (valid && expectedPrototypeSize && expectedPrototypeCoordinates ? "[x] " : "[!] ") +
                    "World chunk catalog: " + chunkCount + " entries, " +
                    chunkCatalog.chunkSizeMetres.ToString("0.##") + " m chunks.");
                if (!expectedPrototypeSize || !expectedPrototypeCoordinates)
                    report.AppendLine("  - The first-open prototype must contain each coordinate from (-2,-2) through (2,2), exactly once.");
                for (int i = 0; i < issues.Count; i++)
                    report.AppendLine("  - " + issues[i]);

                int terrainPrefabs = 0;
                int missingTerrainComponents = 0;
                if (chunkCatalog.chunks != null)
                {
                    foreach (WorldChunkEntry entry in chunkCatalog.chunks)
                    {
                        if (entry == null || entry.prefab == null) continue;
                        terrainPrefabs++;
                        if (entry.prefab.GetComponent<Terrain>() == null ||
                            entry.prefab.GetComponent<TerrainCollider>() == null ||
                            entry.prefab.GetComponent<SurfaceGripSurface>() == null)
                            missingTerrainComponents++;
                    }
                }
                report.AppendLine("- " + (terrainPrefabs > 0 && missingTerrainComponents == 0 ? "[x] " : "[!] ") +
                    "Terrain prefab component audit: " + terrainPrefabs +
                    " assigned prefabs; " + missingTerrainComponents + " missing Terrain/TerrainCollider/SurfaceGripSurface.");
            }

            string[] regionGuids = AssetDatabase.FindAssets("t:WorldRegionCatalog", new[] { Root });
            report.AppendLine("- " + (regionGuids.Length > 0 ? "[x] " : "[ ] ") +
                "World region catalogs: " + regionGuids.Length +
                (regionGuids.Length == 0 ? " (region authoring still pending)." : "."));
            foreach (string guid in regionGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                WorldRegionCatalog regions = AssetDatabase.LoadAssetAtPath<WorldRegionCatalog>(path);
                if (regions != null && !regions.Validate(out List<string> regionIssues))
                {
                    report.AppendLine("  - [!] " + path);
                    foreach (string issue in regionIssues) report.AppendLine("    - " + issue);
                }
                else report.AppendLine("  - [x] " + path + " validates.");
            }

            string[] roadGuids = AssetDatabase.FindAssets("t:RoadNetworkCatalog", new[] { Root });
            report.AppendLine("- " + (roadGuids.Length > 0 ? "[x] " : "[ ] ") +
                "Road network catalogs: " + roadGuids.Length +
                (roadGuids.Length == 0 ? " (connected road authoring still pending)." : "."));
            foreach (string guid in roadGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                RoadNetworkCatalog roads = AssetDatabase.LoadAssetAtPath<RoadNetworkCatalog>(path);
                if (roads == null) continue;
                List<string> roadIssues = roads.Validate();
                report.AppendLine("- " + (roadIssues.Count == 0 ? "[x] " : "[!] ") + path);
                foreach (string issue in roadIssues) report.AppendLine("  - " + issue);
            }

            const string testScenePath = "Assets/HeavyHaulers/Scenes/VehiclePhysicsTest.unity";
            report.AppendLine("- " + (AssetDatabase.LoadAssetAtPath<SceneAsset>(testScenePath) != null ? "[x] " : "[ ] ") +
                "Vehicle physics test scene asset: " + testScenePath);
            report.AppendLine("- This audit checks authored assets and references only; it does not run Unity Play Mode or prove runtime behaviour.");
            report.AppendLine();
            WorldGameplayIntegrationAudit.AppendTo(report);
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
            AppendGeneratedWorldReadiness(report);
            report.AppendLine();
            report.AppendLine("## Existing project integration gates");
            report.AppendLine("- [ ] Open and resolve all Unity Console compile errors.");
            report.AppendLine("- [ ] Run Heavy Haulers Editor tests once compilation is clean.");
            report.AppendLine("- [ ] Import the original DAF FBX into AssetIntake/OriginalModels; keep the source unchanged.");
            report.AppendLine("- [ ] Run Heavy Haulers > Assets > Analyze Selected Model on the imported DAF model.");
            report.AppendLine("- [ ] Create a cleaned working copy and author LODs only after inspecting the audit.");
            report.AppendLine("- [ ] Confirm the automatically generated 5x5 prototype world and inspect seams, surfaces, colliders and chunk loading.");
            report.AppendLine("- [ ] Validate terrain seams, surfaces, colliders and chunk loading in the Editor.");
            report.AppendLine("- [ ] Create the first playable test scene only after a validated truck prefab and input bindings exist.");
            report.AppendLine();
            report.AppendLine("## Safety and provenance");
            report.AppendLine("- First-open setup creates workspace folders, a readiness report, and a 5x5 terrain prototype only when its catalog is absent; it never modifies source models.");
            report.AppendLine("- It does not download models, textures, packages or manufacturer documents automatically.");
            report.AppendLine("- External assets must have a known source, licence/usage permission and truck identity before import.");
            report.AppendLine("- The first-open terrain generator is idempotent while the catalog exists; deliberate regeneration remains confirmation-gated in the Unity menu.");
            report.AppendLine("- Missing production models, measurements and manufacturer references remain visible blockers; no geometry or fitment is fabricated.");
            report.AppendLine();
            report.AppendLine("This report is an editor-side preparation checklist, not proof that the project compiles or runs.");
            File.WriteAllText(ReportPath, report.ToString(), new UTF8Encoding(false));
        }
    }
}
#endif
