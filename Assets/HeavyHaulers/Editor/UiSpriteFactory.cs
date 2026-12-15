using System.IO;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Creates the rounded-rectangle sprites the reference design asks for
    /// (panel radius 15 px, button radius 12 px, bar radius 9 px, circle for pins).
    /// Sprites are neutral white so Image.color controls the exact reference colour.
    /// </summary>
    public static class UiSpriteFactory
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI/Sprites";

        public static Sprite Panel => GetOrCreate(15);
        public static Sprite Button => GetOrCreate(12);
        public static Sprite Bar => GetOrCreate(9);
        public static Sprite Circle => GetOrCreate(32);

        private static Sprite GetOrCreate(int radius)
        {
            string path = Folder + "/Rounded" + radius + ".png";
            Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (loaded != null)
                return loaded;

            if (!AssetDatabase.IsValidFolder("Assets/HeavyHaulers/Generated"))
                AssetDatabase.CreateFolder("Assets/HeavyHaulers", "Generated");
            if (!AssetDatabase.IsValidFolder("Assets/HeavyHaulers/Generated/UI"))
                AssetDatabase.CreateFolder("Assets/HeavyHaulers/Generated", "UI");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/HeavyHaulers/Generated/UI", "Sprites");

            int size = radius * 2 + 2;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(radius, radius, radius, radius);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
