using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    public sealed class WorldChunkStreamer : MonoBehaviour
    {
        [SerializeField] private WorldChunkCatalog catalog;
        [SerializeField] private Transform focus;
        [SerializeField] private Transform chunkParent;
        [SerializeField] private Vector3 worldOrigin;
        [SerializeField, Min(0)] private int loadRadiusChunks = 2;
        [SerializeField, Min(1)] private int unloadRadiusChunks = 3;
        [SerializeField, Min(0.05f)] private float refreshIntervalSeconds = 0.25f;
        [SerializeField, Min(1)] private int maximumChunkOperationsPerFrame = 1;

        private readonly Dictionary<Vector2Int, GameObject> loadedChunks =
            new Dictionary<Vector2Int, GameObject>();
        private Coroutine refreshRoutine;
        private float refreshTimer;
        private Vector2Int lastFocusCoordinate;
        private bool hasFocusCoordinate;

        public int LoadedChunkCount => loadedChunks.Count;

        private void OnEnable()
        {
            refreshTimer = 0f;
            hasFocusCoordinate = false;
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

            WorldChunkEntry[] entries = catalog.chunks;
            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    WorldChunkEntry entry = entries[i];
                    if (entry == null || entry.prefab == null ||
                        !WorldChunkCoordinates.IsWithinRadius(entry.coordinate, focusCoordinate, loadRadiusChunks) ||
                        loadedChunks.ContainsKey(entry.coordinate))
                        continue;

                    Vector3 position = WorldChunkCoordinates.GetWorldOrigin(
                        entry.coordinate, worldOrigin, catalog.chunkSizeMetres);
                    GameObject instance = Instantiate(entry.prefab, position, Quaternion.identity, chunkParent);
                    instance.name = entry.prefab.name + " [" + entry.coordinate.x + "," + entry.coordinate.y + "]";
                    loadedChunks.Add(entry.coordinate, instance);

                    operations++;
                    if (operations >= Mathf.Max(1, maximumChunkOperationsPerFrame))
                    {
                        operations = 0;
                        yield return null;
                    }
                }
            }

            refreshRoutine = null;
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
            loadRadiusChunks = Mathf.Max(0, loadRadiusChunks);
            unloadRadiusChunks = Mathf.Max(loadRadiusChunks, unloadRadiusChunks);
            refreshIntervalSeconds = Mathf.Max(0.05f, refreshIntervalSeconds);
            maximumChunkOperationsPerFrame = Mathf.Max(1, maximumChunkOperationsPerFrame);
        }
    }
}
