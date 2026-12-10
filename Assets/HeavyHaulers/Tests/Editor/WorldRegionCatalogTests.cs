using System.Reflection;
using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class WorldRegionCatalogTests
    {

        [Test]
        public void ValidationRejectsAnEmptyRegionCatalog()
        {
            WorldRegionCatalog catalog = ScriptableObject.CreateInstance<WorldRegionCatalog>();

            Assert.That(catalog.Validate(out var errors), Is.False);
            Assert.That(errors.Exists(error => error.Contains("contains no regions")), Is.True);

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void FindsRegionByExplicitChunkMembership()
        {
            WorldRegionCatalog catalog = ScriptableObject.CreateInstance<WorldRegionCatalog>();
            WorldRegionEntry region = CreateRegion("north", new[] { new Vector2Int(-2, 3) }, new string[0]);
            SetPrivateField(catalog, "regions", new[] { region });

            Assert.That(catalog.FindRegionForChunk(new Vector2Int(-2, 3)), Is.SameAs(region));
            Assert.That(catalog.FindRegionForChunk(Vector2Int.zero), Is.Null);

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void ValidationRejectsDuplicateChunkOwnership()
        {
            WorldRegionCatalog catalog = ScriptableObject.CreateInstance<WorldRegionCatalog>();
            Vector2Int shared = new Vector2Int(1, -1);
            SetPrivateField(catalog, "regions", new[]
            {
                CreateRegion("east", new[] { shared }, new string[0]),
                CreateRegion("west", new[] { shared }, new string[0])
            });

            Assert.That(catalog.Validate(out var errors), Is.False);
            Assert.That(errors.Exists(error => error.Contains("belongs to both")), Is.True);

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void ValidationRejectsMissingAndSelfConnections()
        {
            WorldRegionCatalog catalog = ScriptableObject.CreateInstance<WorldRegionCatalog>();
            SetPrivateField(catalog, "regions", new[]
            {
                CreateRegion("central", new[] { Vector2Int.zero }, new[] { "central", "missing" })
            });

            Assert.That(catalog.Validate(out var errors), Is.False);
            Assert.That(errors.Exists(error => error.Contains("cannot connect to itself")), Is.True);
            Assert.That(errors.Exists(error => error.Contains("references missing region")), Is.True);

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void ValidationAcceptsUniqueConnectedRegions()
        {
            WorldRegionCatalog catalog = ScriptableObject.CreateInstance<WorldRegionCatalog>();
            SetPrivateField(catalog, "regions", new[]
            {
                CreateRegion("north", new[] { new Vector2Int(0, 1) }, new[] { "south" }),
                CreateRegion("south", new[] { new Vector2Int(0, -1) }, new[] { "north" })
            });

            Assert.That(catalog.Validate(out var errors), Is.True, string.Join("\n", errors));

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void ChunkStreamerPublishesRegionEntryAndExit()
        {
            WorldRegionCatalog catalog = ScriptableObject.CreateInstance<WorldRegionCatalog>();
            SetPrivateField(catalog, "regions", new[]
            {
                CreateRegion("yard", new[] { Vector2Int.zero }, new string[0])
            });

            GameObject streamerObject = new GameObject("WorldChunkStreamer");
            WorldChunkStreamer streamer = streamerObject.AddComponent<WorldChunkStreamer>();
            SetPrivateField(streamer, "regionCatalog", catalog);

            string previous = null;
            string current = null;
            int eventCount = 0;
            streamer.RegionChanged += (from, to) =>
            {
                previous = from;
                current = to;
                eventCount++;
            };

            MethodInfo updateRegion = typeof(WorldChunkStreamer).GetMethod(
                "UpdateCurrentRegion", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(updateRegion, Is.Not.Null);
            updateRegion.Invoke(streamer, new object[] { Vector2Int.zero });
            Assert.That(streamer.CurrentRegionId, Is.EqualTo("yard"));
            Assert.That(previous, Is.Null);
            Assert.That(current, Is.EqualTo("yard"));

            updateRegion.Invoke(streamer, new object[] { new Vector2Int(4, 4) });
            Assert.That(streamer.CurrentRegionId, Is.Null);
            Assert.That(previous, Is.EqualTo("yard"));
            Assert.That(current, Is.Null);
            Assert.That(eventCount, Is.EqualTo(2));

            Object.DestroyImmediate(streamerObject);
            Object.DestroyImmediate(catalog);
        }

        private static WorldRegionEntry CreateRegion(string id, Vector2Int[] chunks, string[] connections)
        {
            WorldRegionEntry region = new WorldRegionEntry();
            SetPrivateField(region, "regionId", id);
            SetPrivateField(region, "displayName", id);
            SetPrivateField(region, "chunkCoordinates", chunks);
            SetPrivateField(region, "connectedRegionIds", connections);
            return region;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing serialized field " + fieldName);
            field.SetValue(target, value);
        }
    }
}
