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
        [SerializeField, Min(1)] private int maximumRouteCorridorChunks = 128;

        private readonly HashSet<Vector2Int> routeCorridorChunks = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, GameObject> chunkPrefabs =
            new Dictionary<Vector2Int, GameObject>();
        private readonly Dictionary<Vector2Int, GameObject> loadedChunks =
            new Dictionary<Vector2Int, GameObject>();
        private Coroutine refreshRoutine;
        private float refreshTimer;
        private Vector2Int lastFocusCoordinate;
        private bool hasFocusCoordinate;

        public bool Configure(WorldContentValidationProfile profile, Transform focusTransform,
            Transform parentTransform, Vector3 origin, out string error)
        {
            error = string.Empty;
            if (profile == null)
            {
                error = "A world content validation profile is required.";
                return false;
            }
            if (profile.ChunkCatalog == null || profile.RegionCatalog == null)
            {
                error = "The selected map profile must contain chunk and region catalogs.";
                return false;
            }
            if (!IsFinite(origin))
            {
                error = "The selected map world origin contains a non-finite value.";
                return false;
            }

            if (refreshRoutine != null)
            {
                StopCoroutine(refreshRoutine);
                refreshRoutine = null;
            }
            ClearLoadedChunks();
            routeCorridorChunks.Clear();
            catalog = profile.ChunkCatalog;
            regionCatalog = profile.RegionCatalog;
            focus = focusTransform;
            chunkParent = parentTransform;
            worldOrigin = origin;
            CurrentRegionId = null;
            hasFocusCoordinate = false;
            refreshTimer = 0f;
            BuildCatalogLookup();
            return true;
        }

        public int LoadedChunkCount => loadedChunks.Count;
        public bool IsRouteCorridorLoaded
        {
            get
            {
                if (routeCorridorChunks.Count == 0)
                    return false;
                foreach (Vector2Int coordinate in routeCorridorChunks)
                    if (!loadedChunks.ContainsKey(coordinate))
                        return false;
                return true;
            }
        }
        public string CurrentRegionId { get; private set; }

        public bool IsWorldPositionLoaded(Vector3 worldPosition)
        {
            if (catalog == null || !IsFinite(worldPosition))
                return false;
            Vector2Int coordinate = WorldChunkCoordinates.FromWorldPosition(
                worldPosition, worldOrigin, catalog.chunkSizeMetres);
            return loadedChunks.TryGetValue(coordinate, out GameObject instance) && instance != null;
        }

        public bool RequestRouteCorridor(Vector3 start, Vector3 destination)
        {
            routeCorridorChunks.Clear();
            refreshTimer = 0f;
            if (catalog == null || focus == null || !isActiveAndEnabled ||
                !IsFinite(start) || !IsFinite(destination))
                return false;

            Vector2Int first = WorldChunkCoordinates.FromWorldPosition(start, worldOrigin, catalog.chunkSizeMetres);
            Vector2Int last = WorldChunkCoordinates.FromWorldPosition(destination, worldOrigin, catalog.chunkSizeMetres);
            int dx = Mathf.Abs(last.x - first.x);
            int dz = Mathf.Abs(last.y - first.y);
            int stepX = first.x < last.x ? 1 : -1;
            int stepZ = first.y < last.y ? 1 : -1;
            int error = dx - dz;
            int x = first.x;
            int z = first.y;
            var requested = new HashSet<Vector2Int>();

            while (true)
            {
                Vector2Int center = new Vector2Int(x, z);
                if (!chunkPrefabs.ContainsKey(center))
                    return false;

                for (int ox = -1; ox <= 1; ox++)
                for (int oz = -1; oz <= 1; oz++)
                {
                    Vector2Int candidate = center + new Vector2Int(ox, oz);
                    if (chunkPrefabs.ContainsKey(candidate))
                        requested.Add(candidate);
                    if (requested.Count > Mathf.Max(1, maximumRouteCorridorChunks))
                        return false;
                }

                if (x == last.x && z == last.y)
                    break;

                int twiceError = 2 * error;
                if (twiceError > -dz) { error -= dz; x += stepX; }
                if (twiceError < dx) { error += dx; z += stepZ; }
            }

            foreach (Vector2Int coordinate in requested)
                routeCorridorChunks.Add(coordinate);
            return routeCorridorChunks.Count > 0;
        }

        public void ClearRouteCorridor()
        {
            if (routeCorridorChunks.Count == 0)
                return;
            routeCorridorChunks.Clear();
            refreshTimer = 0f;
        }

        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) &&
            !float.IsInfinity(value.x) && !float.IsInfinity(value.y) && !float.IsInfinity(value.z);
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
                if (!WorldChunkCoordinates.IsWithinRadius(loaded.Key, focusCoordinate, unloadRadius) &&
                    !routeCorridorChunks.Contains(loaded.Key))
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

            // Snapshot route pins because navigation may replace the corridor while this coroutine yields.
            var routeSnapshot = new List<Vector2Int>(routeCorridorChunks);
            for (int i = 0; i < routeSnapshot.Count; i++)
            {
                Vector2Int routeCoordinate = routeSnapshot[i];
                if (!loadCoordinates.Contains(routeCoordinate))
                    loadCoordinates.Add(routeCoordinate);
            }

            loadCoordinates.Sort((a, b) =>
            {
                bool routeA = routeCorridorChunks.Contains(a);
                bool routeB = routeCorridorChunks.Contains(b);
                if (routeA != routeB)
                    return routeA ? -1 : 1;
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
            routeCorridorChunks.Clear();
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
            maximumRouteCorridorChunks = Mathf.Clamp(maximumRouteCorridorChunks, 1, 256);
            refreshIntervalSeconds = Mathf.Max(0.05f, refreshIntervalSeconds);
            maximumChunkOperationsPerFrame = Mathf.Max(1, maximumChunkOperationsPerFrame);
        }
    }
}
