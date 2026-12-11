using System.Text;
using UnityEditor;
using UnityEngine;

public static class DAFVisualAssetInspector
{
    private const string PartsFolder = "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD0_Parts";
    private const int ExpectedPartCount = 24;

    [MenuItem("Heavy Haulers/Vehicle Tools/Inspect DAF Visual Assets")]
    private static void Inspect()
    {
        StringBuilder report = new StringBuilder();
        int totalVertices = 0;
        int totalTriangles = 0;
        int partsWithUv = 0;
        int partsWithNormals = 0;
        int namedGlassRenderers = 0;

        report.AppendLine("[DAF visual asset inspection]");
        for (int partId = 0; partId < ExpectedPartCount; partId++)
        {
            string path = PartsFolder + "/model_part" + partId + ".obj";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                report.AppendLine("MISSING: " + path);
                continue;
            }

            MeshFilter[] filters = asset.GetComponentsInChildren<MeshFilter>(true);
            int vertices = 0;
            int triangles = 0;
            bool hasUv = false;
            bool hasNormals = false;
            foreach (MeshFilter filter in filters)
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null) continue;
                vertices += mesh.vertexCount;
                triangles += (int)mesh.GetIndexCount(0) / 3;
                hasUv |= mesh.uv != null && mesh.uv.Length == mesh.vertexCount;
                hasNormals |= mesh.normals != null && mesh.normals.Length == mesh.vertexCount;
            }

            Renderer[] renderers = asset.GetComponentsInChildren<Renderer>(true);
            int materialSlots = 0;
            bool hasNamedGlass = false;
            foreach (Renderer renderer in renderers)
            {
                materialSlots += renderer.sharedMaterials.Length;
                hasNamedGlass |= IsGlassName(renderer.name) || IsGlassName(renderer.gameObject.name);
                foreach (Material material in renderer.sharedMaterials)
                    hasNamedGlass |= material != null && IsGlassName(material.name);
            }

            if (hasNamedGlass) namedGlassRenderers++;
            if (hasUv) partsWithUv++;
            if (hasNormals) partsWithNormals++;
            totalVertices += vertices;
            totalTriangles += triangles;

            report.AppendLine(
                "Part " + partId +
                ": meshes=" + filters.Length +
                ", renderers=" + renderers.Length +
                ", slots=" + materialSlots +
                ", vertices=" + vertices +
                ", triangles=" + triangles +
                ", UV=" + (hasUv ? "yes" : "no") +
                ", normals=" + (hasNormals ? "yes" : "no") +
                ", namedGlass=" + (hasNamedGlass ? "yes" : "no"));
        }

        report.AppendLine("Totals: vertices=" + totalVertices +
            ", triangles=" + totalTriangles +
            ", partsWithUV=" + partsWithUv + "/" + ExpectedPartCount +
            ", partsWithNormals=" + partsWithNormals + "/" + ExpectedPartCount +
            ", namedGlassParts=" + namedGlassRenderers);

        if (namedGlassRenderers == 0)
            report.AppendLine("ACTION: glazing geometry/material slots are not separately named; supply a cab mesh with isolated window surfaces before assigning transparent glass.");

        Debug.Log(report.ToString());
        EditorUtility.DisplayDialog("DAF visual asset inspection",
            "Inspection finished. See the Unity Console for per-part UV, normal, material-slot and glass details.",
            "OK");
    }

    private static bool IsGlassName(string value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        string normalized = value.ToLowerInvariant();
        return normalized.Contains("glass") ||
               normalized.Contains("window") ||
               normalized.Contains("windshield") ||
               normalized.Contains("windscreen") ||
               normalized.Contains("wind_screen") ||
               normalized.Contains("quarterlight");
    }
}
