using UnityEngine;
using System.Collections.Generic;
using Ant.Navigation.Pathfinding;
using UnityEngine.Tilemaps;

namespace Ant.Navigation
{
    public class NavigationManager : MonoBehaviour
    {
        public static NavigationManager Instance;

        [Header("Grid Settings")]
        public int width = 1000;
        public int height = 1000;
        public float cellSize = 1f;

        [SerializeField]
        private Tilemap[] walkableTilemaps;

        [Header("Obstacle Detection")]
        public LayerMask obstacleMask;

        public NavigationGrid OverworldGrid { get; private set; }

        private AStarPathfinder pathfinder = new AStarPathfinder();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            //BakeGrid();
        }

        public void BakeGrid()
        {
            var mapInfo = FindObjectOfType<NavigationMapInfo>();

            OverworldGrid = new NavigationGrid(
                mapInfo.width,
                mapInfo.height,
                mapInfo.cellSize,
                mapInfo.origin);

            walkableTilemaps = mapInfo.walkableTilemaps;

            Debug.Log("Baking navigation grid...");

            for (int x = 0; x < mapInfo.width; x++)
            {
                for (int y = 0; y < mapInfo.height; y++)
                {
                    Vector2Int cellCoord = new Vector2Int(x, y);

                    Vector2 worldPos =
                        OverworldGrid.CellToWorld(cellCoord);

                    bool hasGround = false;

                    foreach (Tilemap tilemap in walkableTilemaps)
                    {
                        if (tilemap == null) continue;

                        Vector3Int tilePos = tilemap.WorldToCell(worldPos);

                        if (tilemap.HasTile(tilePos))
                        {
                            hasGround = true;
                            break;
                        }
                    }

                    bool blocked =
                        Physics2D.OverlapBox(
                            worldPos,
                            Vector2.one * cellSize * 0.9f,
                            0f,
                            obstacleMask);

                    bool walkable =
                        hasGround && !blocked;

                    OverworldGrid.SetWalkable(
                        cellCoord,
                        walkable);
                }
            }

            Debug.Log("Navigation grid bake complete.");

        }

        public List<Vector2> RequestPath(Vector2 start, Vector2 end)
        {
            if (OverworldGrid == null)
            {
                Debug.LogWarning("Cannot request path: navigation grid has not been baked.");
                return null;
            }

            List<Vector2> path = pathfinder.FindPath(OverworldGrid, start, end);

            if (path == null || path.Count == 0)
            {
                Debug.LogWarning($"NavigationManager returning null path for start:{start}, end:{end}");
                return null;
            }

            // Replace the starting cell centre with the actual start position and smooth path.
            path[0] = start;
            List<Vector2> smoothedPath = SmoothPath(path);

            // The first point is the units current position - doesn't need to move towards itself.
            if (smoothedPath.Count > 0)
            {
                smoothedPath.RemoveAt(0);
            }

            return smoothedPath;
        }

        /// <summary>
        /// Attempts to snap a world position to the nearest walkable point in the navigation grid.
        /// </summary>
        public bool TryGetWalkablePoint(
            Vector3 position,
            out Vector3 result)
        {
            result = default;

            NavigationGrid grid = OverworldGrid;

            if (grid == null)
                return false;

            Vector2Int cellCoord = grid.WorldToCell(position);
            NavigationCell cell = grid.GetCell(cellCoord);

            if (cell == null || !cell.Walkable)
                return false;

            result = cell.WorldPosition;
            return true;
        }

        /// <summary>
        /// Finds a random walkable point within a distance range of the origin.
        /// 
        /// If no reachable point was found, returns the fallback position.
        /// </summary>
        public Vector3 GetReachableGridPoint(
            Vector3 origin, 
            Vector3 fallback,
            float minRange,
            float maxRange,
            int attempts=20)
        {
            if (OverworldGrid == null)
            {
                Debug.LogWarning("Navigation grid is null.");
                return fallback;
            }

            if (!TryGetWalkablePoint(origin, out _))
            {
                origin = fallback;
            }

            for (int i = 0; i < attempts; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;

                float t = Random.value;

                float distance = Mathf.Lerp(
                    minRange,
                    maxRange,
                    t * t
                );

                Vector3 candidate =
                    origin + (Vector3)(direction * distance);

                if (TryGetWalkablePoint(
                    candidate,
                    out Vector3 result))
                {
                    return result;
                }
            }

            Debug.LogWarning(
                $"No walkable grid point found near {origin}. " +
                $"Range: {minRange}-{maxRange}"
            );

            return fallback;
        }

        /// <summary>
        /// Finds a walkable grid point near the target.
        /// 
        /// Searches outward in rings until a walkable point is found or the max radius is reached.
        /// </summary>
        public Vector3 FindClosestReachablePoint(
            Vector3 target,
            Vector3 fallback,
            float maxRadius = 20f,
            float radiusStep = 2f, 
            int samplesPerRing = 12)
        {
            // Check target first.
            if (TryGetWalkablePoint(target, out Vector3 result))
                return result;

            // Search outward.
            for (float radius = radiusStep;
                 radius <= maxRadius;
                 radius += radiusStep)
            {
                for (int i = 0; i < samplesPerRing; i++)
                {
                    float angle =
                        i * Mathf.PI * 2f / samplesPerRing;

                    Vector3 candidate =
                        target +
                        new Vector3(
                            Mathf.Cos(angle),
                            Mathf.Sin(angle),
                            0f
                        ) * radius;

                    if (TryGetWalkablePoint(
                        candidate,
                        out result))
                    {
                        return result;
                    }
                }
            }

            return fallback;
        }

        private List<Vector2> SmoothPath(List<Vector2> path)
        {
            if (path.Count <= 2)
                return path;

            List<Vector2> result = new List<Vector2>();
            int current = 0;

            result.Add(path[current]);

            while (current < path.Count - 1)
            {
                int furthestVisible = current + 1;
                for (int i = current + 2; i < path.Count; i++)
                {
                    if (HasLineOfSight(path[current], path[i]))
                    {
                        furthestVisible = i;
                    }
                    else
                    {
                        break;
                    }
                }
                result.Add(path[furthestVisible]);
                current = furthestVisible;
            }

            return result;
        }

        private bool HasLineOfSight(Vector2 start, Vector2 end)
        {
            float distance = Vector2.Distance(start, end);
            float stepSize = OverworldGrid.CellSize * 0.5f;

            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / stepSize));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;

                Vector2 point = Vector2.Lerp(start, end, t);

                Vector2Int coord = OverworldGrid.WorldToCell(point);
                NavigationCell cell = OverworldGrid.GetCell(coord);

                if (cell == null || !cell.Walkable)
                    return false;
            }
            return true;
        }

    }
}

