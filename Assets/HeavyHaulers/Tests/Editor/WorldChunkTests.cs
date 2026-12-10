using System.Reflection;
using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.World.Tests
{
    public sealed class WorldChunkTests
    {
        [Test]
        public void WorldPositionMapsToChunkUsingFloorForNegativeCoordinates()
        {
            Vector2Int coordinate = WorldChunkCoordinates.FromWorldPosition(
                new Vector3(-0.1f, 0f, -256.1f), Vector3.zero, 256f);

            Assert.That(coordinate, Is.EqualTo(new Vector2Int(-1, -2)));
        }

        [Test]
        public void WorldOriginUsesChunkCoordinateAndConfiguredOrigin()
        {
            Vector3 origin = WorldChunkCoordinates.GetWorldOrigin(
                new Vector2Int(2, -1), new Vector3(100f, 7f, 50f), 256f);

            Assert.That(origin, Is.EqualTo(new Vector3(612f, 7f, -206f)));
        }

        [Test]
        public void RadiusUsesCircularChunkDistanceAndIncludesBoundary()
        {
            Assert.That(WorldChunkCoordinates.IsWithinRadius(Vector2Int.zero, new Vector2Int(3, 4), 5), Is.True);
            Assert.That(WorldChunkCoordinates.IsWithinRadius(Vector2Int.zero, new Vector2Int(4, 4), 5), Is.False);
        }

        [Test]
        public void InvalidChunkSizeIsClampedToOneMetre()
        {
            Vector2Int coordinate = WorldChunkCoordinates.FromWorldPosition(
                new Vector3(2.1f, 0f, -2.1f), Vector3.zero, 0f);

            Assert.That(coordinate, Is.EqualTo(new Vector2Int(2, -3)));
        }

        [Test]
        public void RouteCorridorRequestsAreBoundedAndWaitForChunkLoads()
        {
            WorldChunkCatalog catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            GameObject firstPrefab = new GameObject("FirstRouteChunk");
            GameObject middlePrefab = new GameObject("MiddleRouteChunk");
            GameObject lastPrefab = new GameObject("LastRouteChunk");
            GameObject focusObject = new GameObject("RouteFocus");
            GameObject streamerObject = new GameObject("RouteStreamer");
            WorldChunkStreamer streamer = streamerObject.AddComponent<WorldChunkStreamer>();
            catalog.chunks = new[]
            {
                new WorldChunkEntry { coordinate = new Vector2Int(0, 0), prefab = firstPrefab },
                new WorldChunkEntry { coordinate = new Vector2Int(1, 0), prefab = middlePrefab },
                new WorldChunkEntry { coordinate = new Vector2Int(2, 0), prefab = lastPrefab }
            };
            SetPrivateField(streamer, "catalog", catalog);
            SetPrivateField(streamer, "focus", focusObject.transform);
            SetPrivateField(streamer, "maximumRouteCorridorChunks", 2);
            typeof(WorldChunkStreamer).GetMethod("BuildCatalogLookup",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(streamer, null);

            try
            {
                Assert.That(streamer.RequestRouteCorridor(
                    new Vector3(1f, 0f, 1f), new Vector3(513f, 0f, 1f)), Is.False);

                SetPrivateField(streamer, "maximumRouteCorridorChunks", 3);
                Assert.That(streamer.RequestRouteCorridor(
                    new Vector3(1f, 0f, 1f), new Vector3(513f, 0f, 1f)), Is.True);
                Assert.That(streamer.IsRouteCorridorLoaded, Is.False,
                    "The planner must wait until the requested chunks are instantiated.");
            }
            finally
            {
                Object.DestroyImmediate(streamerObject);
                Object.DestroyImmediate(focusObject);
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(firstPrefab);
                Object.DestroyImmediate(middlePrefab);
                Object.DestroyImmediate(lastPrefab);
            }
        }

        [Test]
        public void RouteCorridorRejectsMissingCenterlineChunks()
        {
            WorldChunkCatalog catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            GameObject firstPrefab = new GameObject("FirstRouteChunk");
            GameObject lastPrefab = new GameObject("LastRouteChunk");
            GameObject focusObject = new GameObject("RouteFocus");
            GameObject streamerObject = new GameObject("RouteStreamer");
            WorldChunkStreamer streamer = streamerObject.AddComponent<WorldChunkStreamer>();
            catalog.chunks = new[]
            {
                new WorldChunkEntry { coordinate = new Vector2Int(0, 0), prefab = firstPrefab },
                new WorldChunkEntry { coordinate = new Vector2Int(2, 0), prefab = lastPrefab }
            };
            SetPrivateField(streamer, "catalog", catalog);
            SetPrivateField(streamer, "focus", focusObject.transform);
            typeof(WorldChunkStreamer).GetMethod("BuildCatalogLookup",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(streamer, null);

            try
            {
                Assert.That(streamer.RequestRouteCorridor(
                    new Vector3(1f, 0f, 1f), new Vector3(513f, 0f, 1f)), Is.False);
                Assert.That(streamer.IsRouteCorridorLoaded, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(streamerObject);
                Object.DestroyImmediate(focusObject);
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(firstPrefab);
                Object.DestroyImmediate(lastPrefab);
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing field " + fieldName);
            field.SetValue(target, value);
        }

        [Test]
        public void CatalogFindsOnlyMatchingCoordinateWithValidPrefab()
        {
            WorldChunkCatalog catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            GameObject prefab = new GameObject("ChunkPrefab");
            catalog.chunks = new[]
            {
                new WorldChunkEntry { coordinate = new Vector2Int(1, 2), prefab = prefab }
            };

            Assert.That(catalog.TryGetPrefab(new Vector2Int(1, 2), out GameObject found), Is.True);
            Assert.That(found, Is.SameAs(prefab));
            Assert.That(catalog.TryGetPrefab(Vector2Int.zero, out _), Is.False);

            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(catalog);
        }


        [Test]
        public void CatalogValidationRejectsMissingPrefabsAndDuplicateCoordinates()
        {
            WorldChunkCatalog catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            catalog.chunks = new[]
            {
                new WorldChunkEntry { coordinate = Vector2Int.zero },
                new WorldChunkEntry { coordinate = Vector2Int.zero, prefab = new GameObject("Duplicate") }
            };

            Assert.That(catalog.Validate(out var errors), Is.False);
            Assert.That(errors.Exists(error => error.Contains("Duplicate chunk coordinate")), Is.True);
            Assert.That(errors.Exists(error => error.Contains("has no prefab")), Is.True);

            Object.DestroyImmediate(catalog.chunks[1].prefab);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void CatalogValidationAcceptsCompleteUniqueChunkEntries()
        {
            WorldChunkCatalog catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            GameObject first = new GameObject("FirstChunk");
            GameObject second = new GameObject("SecondChunk");
            catalog.chunkSizeMetres = 256f;
            catalog.chunks = new[]
            {
                new WorldChunkEntry { coordinate = new Vector2Int(-1, 0), prefab = first },
                new WorldChunkEntry { coordinate = new Vector2Int(0, 0), prefab = second }
            };

            Assert.That(catalog.Validate(out var errors), Is.True, string.Join("\\n", errors));

            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
            Object.DestroyImmediate(catalog);
        }


        [Test]
        public void CatalogValidationRejectsEmptyOrMissingChunkCollections()
        {
            WorldChunkCatalog catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();

            Assert.That(catalog.Validate(out var emptyErrors), Is.False);
            Assert.That(emptyErrors.Exists(error => error.Contains("contains no chunks")), Is.True);

            catalog.chunks = null;
            Assert.That(catalog.Validate(out var missingErrors), Is.False);
            Assert.That(missingErrors.Exists(error => error.Contains("contains no chunks")), Is.True);

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void CatalogRejectsDuplicateChunkCoordinates()
        {
            WorldChunkCatalog catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            catalog.chunks = new[]
            {
                new WorldChunkEntry { coordinate = Vector2Int.zero },
                new WorldChunkEntry { coordinate = Vector2Int.zero }
            };

            Assert.That(catalog.HasUniqueCoordinates(), Is.False);

            Object.DestroyImmediate(catalog);
        }
    }
}
