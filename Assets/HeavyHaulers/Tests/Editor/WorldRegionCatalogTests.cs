using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;
namespace HeavyHaulers.World.Tests
{
 public sealed class WorldRegionCatalogTests
 {
  [Test] public void FindsRegionByChunkCoordinate()
  {
   WorldRegionCatalog c=ScriptableObject.CreateInstance<WorldRegionCatalog>();
   WorldRegionEntry r=new WorldRegionEntry{id="river-valley",displayName="River Valley",kind=WorldRegionKind.Rural,chunkCoordinates=new[]{new Vector2Int(-1,0),Vector2Int.zero}};
   c.regions=new[]{r};
   Assert.That(c.TryGetRegionAtChunk(new Vector2Int(-1,0),out WorldRegionEntry found),Is.True);
   Assert.That(found,Is.SameAs(r)); Assert.That(c.TryGetRegionAtChunk(new Vector2Int(1,0),out _),Is.False);
   Object.DestroyImmediate(c);
  }
  [Test] public void RejectsDuplicateIdsAndChunkOwnership()
  {
   WorldRegionCatalog c=ScriptableObject.CreateInstance<WorldRegionCatalog>();
   c.regions=new[]{new WorldRegionEntry{id="north",chunkCoordinates=new[]{Vector2Int.zero}},new WorldRegionEntry{id="north",chunkCoordinates=new[]{Vector2Int.zero}}};
   Assert.That(c.HasUniqueRegionIds(),Is.False);Assert.That(c.HasUniqueChunkAssignments(),Is.False);Object.DestroyImmediate(c);
  }
  [Test] public void ValidatesDeclaredConnections()
  {
   WorldRegionCatalog c=ScriptableObject.CreateInstance<WorldRegionCatalog>();
   c.regions=new[]{new WorldRegionEntry{id="north",connectedRegionIds=new[]{"south"}},new WorldRegionEntry{id="south",connectedRegionIds=new[]{"north"}}};
   Assert.That(c.HasValidConnections(),Is.True);c.regions[0].connectedRegionIds=new[]{"missing"};
   Assert.That(c.HasValidConnections(),Is.False);Object.DestroyImmediate(c);
  }
 }
}
