using System;
using System.Collections.Generic;
using UnityEngine;
namespace HeavyHaulers.World
{
 public enum WorldRegionKind { Wilderness, Rural, Urban, Industrial, RouteCorridor, LoadingArea }
 [Serializable] public sealed class WorldRegionEntry
 {
  public string id; public string displayName; public WorldRegionKind kind; [TextArea] public string description;
  public Vector2Int[] chunkCoordinates = Array.Empty<Vector2Int>();
  public string[] connectedRegionIds = Array.Empty<string>();
  public bool Contains(Vector2Int c) { if(chunkCoordinates==null)return false; for(int i=0;i<chunkCoordinates.Length;i++)if(chunkCoordinates[i]==c)return true; return false; }
 }
 [CreateAssetMenu(menuName="Heavy Haulers/World/Region Catalog",fileName="WorldRegionCatalog")]
 public sealed class WorldRegionCatalog : ScriptableObject
 {
  public WorldRegionEntry[] regions = Array.Empty<WorldRegionEntry>();
  public bool TryGetRegionAtChunk(Vector2Int c,out WorldRegionEntry region)
  {
   if(regions!=null)for(int i=0;i<regions.Length;i++)if(regions[i]!=null&&regions[i].Contains(c)){region=regions[i];return true;}
   region=null;return false;
  }
  public bool HasUniqueRegionIds()
  {
   if(regions==null)return true; HashSet<string> ids=new HashSet<string>(StringComparer.Ordinal);
   for(int i=0;i<regions.Length;i++)if(regions[i]==null||string.IsNullOrWhiteSpace(regions[i].id)||!ids.Add(regions[i].id.Trim()))return false;
   return true;
  }
  public bool HasUniqueChunkAssignments()
  {
   if(regions==null)return true; HashSet<Vector2Int> coords=new HashSet<Vector2Int>();
   for(int i=0;i<regions.Length;i++){WorldRegionEntry r=regions[i];if(r==null||r.chunkCoordinates==null)continue;for(int j=0;j<r.chunkCoordinates.Length;j++)if(!coords.Add(r.chunkCoordinates[j]))return false;}
   return true;
  }
  public bool HasValidConnections()
  {
   if(regions==null)return true; HashSet<string> ids=new HashSet<string>(StringComparer.Ordinal);
   for(int i=0;i<regions.Length;i++)if(regions[i]!=null&&!string.IsNullOrWhiteSpace(regions[i].id))ids.Add(regions[i].id.Trim());
   for(int i=0;i<regions.Length;i++){WorldRegionEntry r=regions[i];if(r==null||r.connectedRegionIds==null)continue;for(int j=0;j<r.connectedRegionIds.Length;j++){string id=r.connectedRegionIds[j];if(string.IsNullOrWhiteSpace(id)||string.Equals(r.id,id,StringComparison.Ordinal)||!ids.Contains(id))return false;}}
   return true;
  }
  public bool TryGetRegion(string id,out WorldRegionEntry region)
  {
   if(!string.IsNullOrWhiteSpace(id)&&regions!=null)for(int i=0;i<regions.Length;i++)if(regions[i]!=null&&string.Equals(regions[i].id,id,StringComparison.Ordinal)){region=regions[i];return true;}
   region=null;return false;
  }
  private void OnValidate()
  {
   if(regions==null)regions=Array.Empty<WorldRegionEntry>();
   for(int i=0;i<regions.Length;i++){if(regions[i]==null)regions[i]=new WorldRegionEntry();if(regions[i].chunkCoordinates==null)regions[i].chunkCoordinates=Array.Empty<Vector2Int>();if(regions[i].connectedRegionIds==null)regions[i].connectedRegionIds=Array.Empty<string>();}
  }
 }
}
