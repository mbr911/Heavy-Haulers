using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    public sealed class WorldChunkStreamer : MonoBehaviour
    {
        [SerializeField] private WorldChunkCatalog catalog;
        [SerializeField] private WorldRegionCatalog regionCatalog;
        [SerializeField] private Transform focus;
        [SerializeField] private Transform chunkParent;
        [SerializeField] private Vector3 worldOrigin;
        [SerializeField, Min(0)] private int loadRadiusChunks = 2;
        [SerializeField, Min(1)] private int unloadRadiusChunks = 3;
        [SerializeField, Min(0.05f)] private float refreshIntervalSeconds = 0.25f;
        [SerializeField, Min(1)] private int maximumChunkOperationsPerFrame = 1;

        private readonly Dictionary<Vector2Int, GameObject> chunkPrefabs =
            new Dictionary<Vector2Int, GameObject>();
        private readonly Dictionary<Vector2Int, GameObject> loadedChunks =
            new Dictionary<Vector2Int, GameObject>();
        private Coroutine refreshRoutine;
        private float refreshTimer;
        private Vector2Int lastFocusCoordinate;
        private bool hasFocusCoordinate;

        public int LoadedChunkCount => loadedChunks.Count;
        public string CurrentRegionId { get; private set; }
        public event Action<string, string> RegionChanged;

        private void OnEnable()
        {
            BuildCatalogLookup();
            refreshTimer = 0f;
            hasFocusCoordinate = false;
        }

        private void BuildCatalogLookup()
        {
            chunkPrefabs.Clear();
            if (catalog == null || catalog.chunks == null)
                return;

            for (int i = 0; i < catalog.chunks.Length; i++)
            {
                WorldChunkEntry entry = catalog.chunks[i];
                if (entry == null || entry.prefab == null)
                    continue;

                if (chunkPrefabs.ContainsKey(entry.coordinate))
                {
                    Debug.LogWarning(
                        $"[WorldStreaming] Duplicate chunk coordinate {entry.coordinate} in {catalog.name}; later entry ignored.",
                        this);
                    continue;
                }

                chunkPrefabs.Add(entry.coordinate, entry.prefab);
            }
        }

        private void Update()
        {
            if (catalog == null || focus == null)
                return;

            refreshTimer -= Time.deltaTime;
            Vector2Int focusCoordinate = GetFocusCoordinate();
            bool movedToAnotherChunk = !hasFocusCoordinate || focusCoordinate != lastFocusCoordinate;
            if (!movedToAnotherChunk && refreshTimer > 0f)
                return;

            lastFocusCoordinate = focusCoordinate;
            hasFocusCoordinate = true;
            refreshTimer = Mathf.Max(0.05f, refreshIntervalSeconds);
            UpdateCurrentRegion(focusCoordinate);

            if (refreshRoutine == null)
                refreshRoutine = StartCoroutine(RefreshChunks(focusCoordinate));
        }

        private IEnumerator RefreshChunks(Vector2Int focusCoordinate)
        {
            yield return null;

            int operations = 0;
            int unloadRadius = Mathf.Max(loadRadiusChunks, unloadRadiusChunks);
            List<Vector2Int> unloadCoordinates = new List<Vector2Int>();

            foreach (KeyValuePair<Vector2Int, GameObject> loaded in loadedChunks)
            {
                if (!WorldChunkCoordinates.IsWithinRadius(loaded.Key, focusCoordinate, unloadRadius))
                    unloadCoordinates.Add(loaded.Key);
            }

            for (int i = 0; i < unloadCoordinates.Count; i++)
            {
                UnloadChunk(unloadCoordinates[i]);
                operations++;
                if (operations >= Mathf.Max(1, maximumChunkOperationsPerFrame))
                {
                    operations = 0;
                    yield return null;
                }
            }

            int loadRadius = Mathf.Max(0, loadRadiusChunks);
            int loadRadiusSquared = loadRadius * loadRadius;
            List<Vector2Int> loadCoordinates = new List<Vector2Int>();

            for (int x = -loadRadius; x <= loadRadius; x++)
            {
                for (int z = -loadRadius; z <= loadRadius; z++)
                {
                    if (x * x + z * z > loadRadiusSquared)
                        continue;

                    loadCoordinates.Add(focusCoordinate + new Vector2Int(x, z));
                }
            }

            loadCoordinates.Sort((a, b) =>
            {
                int distanceA = (a - focusCoordinate).sqrMagnitude;
                int distanceB = (b - focusCoordinate).sqrMagnitude;
                return distanceA.CompareTo(distanceB);
            });

            for (int i = 0; i < loadCoordinates.Count; i++)
            {
                Vector2Int coordinate = loadCoordinates[i];
                if (!chunkPrefabs.TryGetValue(coordinate, out GameObject prefab) ||
                    loadedChunks.ContainsKey(coordinate))
                    continue;

                Vector3 position = WorldChunkCoordinates.GetWorldOrigin(
                    coordinate, worldOrigin, catalog.chunkSizeMetres);
                GameObject instance = Instantiate(prefab, position, Quaternion.identity, chunkParent);
                instance.name = prefab.name + " [" + coordinate.x + "," + coordinate.y + "]";
                loadedChunks.Add(coordinate, instance);

                operations++;
                if (operations >= Mathf.Max(1, maximumChunkOperationsPerFrame))
                {
                    operations = 0;
                    yield return null;
                }
            }

            refreshRoutine = null;
        }

        private void UpdateCurrentRegion(Vector2Int focusCoordinate)
        {
            WorldRegionEntry region = regionCatalog != null
                ? regionCatalog.FindRegionForChunk(focusCoordinate)
                : null;
            string nextRegionId = region != null ? region.RegionId : null;
            if (string.Equals(CurrentRegionId, nextRegionId, StringComparison.Ordinal))
                return;

            string previousRegionId = CurrentRegionId;
            CurrentRegionId = nextRegionId;
            RegionChanged?.Invoke(previousRegionId, nextRegionId);
        }

        private Vector2Int GetFocusCoordinate()
        {
            return WorldChunkCoordinates.FromWorldPosition(
                focus.position, worldOrigin, catalog.chunkSizeMetres);
        }

        private void UnloadChunk(Vector2Int coordinate)
        {
            if (!loadedChunks.TryGetValue(coordinate, out GameObject instance))
                return;

            loadedChunks.Remove(coordinate);
            if (instance != null)
                Destroy(instance);
        }

        private void OnDisable()
        {
            if (refreshRoutine != null)
            {
                StopCoroutine(refreshRoutine);
                refreshRoutine = null;
            }

            ClearLoadedChunks();
        }

        private void ClearLoadedChunks()
        {
            foreach (GameObject instance in loadedChunks.Values)
            {
                if (instance != null)
                    Destroy(instance);
            }

            loadedChunks.Clear();
        }

        private void OnValidate()
        {
            loadRadiusChunks = Mathf.Clamp(loadRadiusChunks, 0, 64);
            unloadRadiusChunks = Mathf.Clamp(unloadRadiusChunks, loadRadiusChunks, 96);
            refreshIntervalSeconds = Mathf.Max(0.05f, refreshIntervalSeconds);
            maximumChunkOperationsPerFrame = Mathf.Max(1, maximumChunkOperationsPerFrame);
        }
    }
}
