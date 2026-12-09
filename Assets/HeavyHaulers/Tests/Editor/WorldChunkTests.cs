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
