using UnityEngine;

namespace HeavyHaulers.World
{
    public static class WorldChunkCoordinates
    {
        public static Vector2Int FromWorldPosition(Vector3 worldPosition, Vector3 worldOrigin, float chunkSizeMetres)
        {
            float safeChunkSize = Mathf.Max(1f, chunkSizeMetres);
            Vector3 relative = worldPosition - worldOrigin;
            return new Vector2Int(
                Mathf.FloorToInt(relative.x / safeChunkSize),
                Mathf.FloorToInt(relative.z / safeChunkSize));
        }

        public static Vector3 GetWorldOrigin(Vector2Int coordinate, Vector3 worldOrigin, float chunkSizeMetres)
        {
            float safeChunkSize = Mathf.Max(1f, chunkSizeMetres);
            return worldOrigin + new Vector3(
                coordinate.x * safeChunkSize,
                0f,
                coordinate.y * safeChunkSize);
        }

        public static bool IsWithinRadius(Vector2Int first, Vector2Int second, int radius)
        {
            int safeRadius = Mathf.Max(0, radius);
            long deltaX = (long)first.x - second.x;
            long deltaY = (long)first.y - second.y;
            long radiusSquared = (long)safeRadius * safeRadius;
            return deltaX * deltaX + deltaY * deltaY <= radiusSquared;
        }
    }
}
