#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeavyHaulers.Editor
{
    public static class VehicleModelAssetAnalyzer
    {
        [MenuItem("Heavy Haulers/Assets/Analyze Selected Model")]
        private static void AnalyzeSelectedModel()
        {
            UnityEngine.Object selected = Selection.activeObject;
            string sourcePath = selected == null ? null : AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrEmpty(sourcePath) ||
                (!sourcePath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) &&
                 !sourcePath.EndsWith(".obj", StringComparison.OrdinalIgnoreCase) &&
                 !sourcePath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)))
            {
                EditorUtility.DisplayDialog("Select a model", "Select an FBX, OBJ or prefab in the Project window first.", "OK");
                return;
            }

            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (root == null)
            {
                EditorUtility.DisplayDialog("Model unavailable", "Unity could not load a GameObject from the selected asset.", "OK");
                return;
            }

            string report = BuildReport(root, sourcePath);
            string folder = "Assets/HeavyHaulers/Docs/Asset_Reports";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/HeavyHaulers/Docs"))
                    AssetDatabase.CreateFolder("Assets/HeavyHaulers", "Docs");
                AssetDatabase.CreateFolder("Assets/HeavyHaulers/Docs", "Asset_Reports");
            }

            string safeName = Path.GetFileNameWithoutExtension(sourcePath);
            string reportPath = folder + "/" + safeName + "_MODEL_AUDIT.md";
            File.WriteAllText(reportPath, report, new UTF8Encoding(false));
            AssetDatabase.Refresh();
            UnityEngine.Object reportAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(reportPath);
            Selection.activeObject = reportAsset;
            EditorGUIUtility.PingObject(reportAsset);
            Debug.Log("[Heavy Haulers] Model audit written to " + reportPath);
        }

        private static string BuildReport(GameObject root, string sourcePath)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            SkinnedMeshRenderer[] skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            LODGroup[] lodGroups = root.GetComponentsInChildren<LODGroup>(true);
            HashSet<Material> materials = new HashSet<Material>();
            HashSet<Texture> textures = new HashSet<Texture>();
            long triangles = 0;
            int meshCount = 0;
            Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
            bool hasBounds = false;

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == null) continue;
                meshCount++;
                triangles += CountTriangles(filter.sharedMesh);
                foreach (Material material in filter.GetComponent<Renderer>()?.sharedMaterials ?? Array.Empty<Material>())
                    AddMaterial(material, materials, textures);
                Encapsulate(filter.sharedMesh.bounds, filter.transform, ref bounds, ref hasBounds);
            }
            foreach (SkinnedMeshRenderer renderer in skinned)
            {
                if (renderer.sharedMesh == null) continue;
                meshCount++;
                triangles += CountTriangles(renderer.sharedMesh);
                foreach (Material material in renderer.sharedMaterials)
                    AddMaterial(material, materials, textures);
                Encapsulate(renderer.sharedMesh.bounds, renderer.transform, ref bounds, ref hasBounds);
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Model Asset Audit");
            sb.AppendLine();
            sb.AppendLine("- Source: `" + sourcePath + "`");
            sb.AppendLine("- Root: " + root.name);
            sb.AppendLine("- Meshes: " + meshCount);
            sb.AppendLine("- Renderers: " + renderers.Length);
            sb.AppendLine("- Total triangles: " + triangles.ToString("N0"));
            sb.AppendLine("- Unique materials: " + materials.Count);
            sb.AppendLine("- Referenced textures: " + textures.Count);
            sb.AppendLine("- LOD Groups: " + lodGroups.Length);
            if (hasBounds)
                sb.AppendLine("- Combined world bounds (approx.): " + bounds.size.x.ToString("F3") + " × " +
                              bounds.size.y.ToString("F3") + " × " + bounds.size.z.ToString("F3") + " Unity units");
            sb.AppendLine();
            sb.AppendLine("## Hierarchy and mesh breakdown");
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                Mesh mesh = item.GetComponent<MeshFilter>()?.sharedMesh ??
                            item.GetComponent<SkinnedMeshRenderer>()?.sharedMesh;
                if (mesh == null) continue;
                sb.AppendLine("- " + GetPath(item, root.transform) + ": " + mesh.name + ", " +
                              CountTriangles(mesh).ToString("N0") + " triangles, " +
                              mesh.subMeshCount + " submeshes");
            }
            sb.AppendLine();
            sb.AppendLine("## Material and texture references");
            foreach (Material material in materials)
            {
                sb.AppendLine("- Material: " + material.name);
                foreach (Texture texture in GetTextures(material))
                    sb.AppendLine("  - Texture: " + texture.name + " (" + AssetDatabase.GetAssetPath(texture) + ")");
            }
            sb.AppendLine();
            sb.AppendLine("## Review flags");
            if (triangles > 150000) sb.AppendLine("- [ ] High triangle count: split/detail-reduce or author LODs before Android integration.");
            if (materials.Count > 12) sb.AppendLine("- [ ] High material count: inspect opportunities for shared materials/atlases.");
            if (textures.Count == 0) sb.AppendLine("- [ ] No referenced textures detected; verify whether materials are intentionally untextured.");
            if (lodGroups.Length == 0) sb.AppendLine("- [ ] No LODGroup detected; author LOD0/1/2 before production prefab approval.");
            if (!hasBounds || bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f)
                sb.AppendLine("- [ ] Invalid or empty bounds; check import scale and mesh data.");
            sb.AppendLine();
            sb.AppendLine("This report is an automated structural audit only. It does not prove real-world dimensions, fitment, visual accuracy, collider quality, or runtime performance.");
            return sb.ToString();
        }

        private static void AddMaterial(Material material, HashSet<Material> materials, HashSet<Texture> textures)
        {
            if (material == null || !materials.Add(material)) return;
            foreach (Texture texture in GetTextures(material)) textures.Add(texture);
        }

        private static IEnumerable<Texture> GetTextures(Material material)
        {
            if (material == null || material.shader == null) yield break;
            int count = material.shader.GetPropertyCount();
            for (int i = 0; i < count; i++)
            {
                if (material.shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
                Texture texture = material.GetTexture(material.shader.GetPropertyName(i));
                if (texture != null) yield return texture;
            }
        }

        private static long CountTriangles(Mesh mesh)
        {
            long count = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
                if (mesh.GetTopology(i) == MeshTopology.Triangles)
                    count += (long)mesh.GetIndexCount(i) / 3L;
            return count;
        }

        private static void Encapsulate(Bounds localBounds, Transform transform, ref Bounds combined, ref bool hasBounds)
        {
            Vector3 center = transform.TransformPoint(localBounds.center);
            Vector3 extents = Vector3.Scale(localBounds.extents, transform.lossyScale);
            Bounds world = new Bounds(center, extents * 2f);
            if (!hasBounds) { combined = world; hasBounds = true; }
            else combined.Encapsulate(world);
        }

        private static string GetPath(Transform item, Transform root)
        {
            string path = item.name;
            while (item.parent != null && item.parent != root)
            {
                item = item.parent;
                path = item.name + "/" + path;
            }
            return root.name + "/" + path;
        }
    }
}
#endif
