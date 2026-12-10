using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    [Serializable]
    public sealed class WorldChunkEntry
    {
        public Vector2Int coordinate;
        public GameObject prefab;
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/World/Chunk Catalog", fileName = "WorldChunkCatalog")]
    public sealed class WorldChunkCatalog : ScriptableObject
    {
        [Min(1f)] public float chunkSizeMetres = 256f;
        public WorldChunkEntry[] chunks = Array.Empty<WorldChunkEntry>();

        public bool TryGetPrefab(Vector2Int coordinate, out GameObject prefab)
        {
            if (chunks != null)
            {
                for (int i = 0; i < chunks.Length; i++)
                {
                    WorldChunkEntry entry = chunks[i];
                    if (entry == null || entry.prefab == null || entry.coordinate != coordinate)
                        continue;

                    prefab = entry.prefab;
                    return true;
                }
            }

            prefab = null;
            return false;
        }

        public bool HasUniqueCoordinates()
        {
            if (chunks == null)
                return true;

            for (int i = 0; i < chunks.Length; i++)
            {
                WorldChunkEntry entry = chunks[i];
                if (entry == null)
                    continue;

                for (int j = i + 1; j < chunks.Length; j++)
                {
                    WorldChunkEntry other = chunks[j];
                    if (other != null && entry.coordinate == other.coordinate)
                        return false;
                }
            }

            return true;
        }


        public bool Validate(out List<string> errors)
        {
            errors = new List<string>();
            if (float.IsNaN(chunkSizeMetres) || float.IsInfinity(chunkSizeMetres) || chunkSizeMetres <= 0f)
                errors.Add("Chunk size must be finite and greater than zero.");

            if (chunks == null || chunks.Length == 0)
            {
                errors.Add("The world chunk catalog contains no chunks.");
                return false;
            }

            var coordinates = new HashSet<Vector2Int>();
            for (int i = 0; i < chunks.Length; i++)
            {
                WorldChunkEntry entry = chunks[i];
                if (entry == null)
                {
                    errors.Add("Chunk entry at index " + i + " is null.");
                    continue;
                }

                if (!coordinates.Add(entry.coordinate))
                    errors.Add("Duplicate chunk coordinate: " + entry.coordinate + ".");
                if (entry.prefab == null)
                    errors.Add("Chunk " + entry.coordinate + " has no prefab assigned.");
            }

            return errors.Count == 0;
        }

        private void OnValidate()
        {
            chunkSizeMetres = Mathf.Max(1f, chunkSizeMetres);
            if (chunks == null)
                return;

            for (int i = 0; i < chunks.Length; i++)
            {
                if (chunks[i] == null)
                    chunks[i] = new WorldChunkEntry();
            }
        }
    }
}
