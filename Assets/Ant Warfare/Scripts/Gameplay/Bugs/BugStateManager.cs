using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Ant.Navigation;

/// <summary>
/// A StateManager used to represent a unit in the game e.g. Beetles.
/// 
/// Handles registering and unregistering in UnitManager, initialising a navmesh agent, rotating towards the navmesh 
/// target, forwards taking damage to states, and handles spawning food and deleting the game object on death.
/// 
/// Also contains useful utility methods to use when pathfinding with the navmesh.
/// 
/// </summary>
public class BugStateManager : StateManager, IPhysicalUnit
{
    public enum RotationMode
    {
        MovementDirection,
        ClosestEnemy,
        None
    }

    public UnitInfo myInfo;
    public Animator anim;
    public float rotationSpeed = 5f;

    protected List<Vector2> currentPath;
    protected int currentWaypointIndex;
    protected float currentMoveSpeed;
    private float waypointReachDistance = 0.5f;

    public GameObject foodPrefab;
    public int foodAmount = 5;
    public float dropRadius = 2f;

    protected RotationMode currentRotationMode = RotationMode.MovementDirection;

    [Header("Physical Properties")]

    [SerializeField] private float collisionRadius = 0.75f;
    [SerializeField] private float collisionMass = 5f;

    public float CollisionRadius => collisionRadius;
    public float CollisionMass => collisionMass;

    protected virtual void Awake()
    {

    }

    private void OnEnable()
    {
        if (UnitManager.Instance != null)
        {
            myInfo = UnitManager.Instance.RegisterUnit(gameObject);
        }
    }

    public override void Update()
    {
        UpdatePathMovement();

        base.Update();
    }

    public bool HasActivePath()
    {
        return currentPath != null && currentWaypointIndex < currentPath.Count;
    }

    public void SetDestination(Vector3 target)
    {
        anim.SetBool("isMoving", true);

        currentPath = NavigationManager.Instance.RequestPath(myInfo.transform.position, target);
        currentWaypointIndex = 0;
    }

    public void StopMovement()
    {
        currentPath = null;
        currentWaypointIndex = 0;
        anim.SetBool("isMoving", false);
    }

    protected virtual void UpdatePathMovement()
    {
        if (currentPath == null)
            return;

        if (currentWaypointIndex >= currentPath.Count)
            return;

        Vector2 waypoint = currentPath[currentWaypointIndex];
        Vector2 currentPos = myInfo.transform.position;
        Vector2 direction = (waypoint - currentPos);
        float distance = direction.magnitude;

        if (distance <= waypointReachDistance)
        {
            currentWaypointIndex++;

            if (currentWaypointIndex >= currentPath.Count)
            {
                StopMovement();
                return;
            }

            waypoint = currentPath[currentWaypointIndex];
            direction = waypoint - (Vector2)myInfo.transform.position;
            distance = direction.magnitude;
        }

        direction.Normalize();

        // Separation/other ant world move logic?

        Debug.Log($"Moving {currentMoveSpeed} {direction}");

        myInfo.transform.position +=
            (Vector3)(
                direction *
                currentMoveSpeed *
                Time.deltaTime);
    }

    protected void RotateTowardsMovementPath()
    {
        if (!HasActivePath()) return;

        Vector2 waypoint = currentPath[currentWaypointIndex];
        Vector2 direction = waypoint - (Vector2)myInfo.transform.position;

        SetRotation(direction);
    }

    public void SetRotation(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f) return;

        float rotationSpeed = 10f;
        direction.z = 0f;
        Quaternion targetRotation = Quaternion.LookRotation(Vector3.forward, direction.normalized);

        myInfo.transform.rotation = Quaternion.Slerp(
            myInfo.transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    protected void LateUpdate()
    {
        switch (currentRotationMode)
        {
            case RotationMode.MovementDirection:
                RotateTowardsMovementPath();
                break;
            case RotationMode.ClosestEnemy:
                RotateTowardsClosestEnemy();
                break;
            case RotationMode.None:
                break;
        }
    }

    public void SetRotationMode(RotationMode mode)
    {
        currentRotationMode = mode;
    }

    protected void RotateTowardsClosestEnemy()
    {
        UnitInfo enemy = FindNearestEnemy();

        if (enemy == null) return;

        Vector3 direction = enemy.transform.position - myInfo.transform.position;

        if (direction.sqrMagnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(Vector3.forward, direction);
            myInfo.transform.rotation = Quaternion.Slerp(myInfo.transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }
    }

    /// <summary>
    /// Finds the nearest enemy unit within sight range.
    /// </summary>
    /// <returns>The closest enemy, or null if none exist.</returns>
    public UnitInfo FindNearestEnemy()
    {
        return UnitManager.Instance.GetClosestEnemyUnit(myInfo.transform.position, myInfo.team, 20f);
    }

    /// <summary>
    /// Finds the nearest enemy that is not a queen.
    /// </summary>
    /// <returns></returns>
    public UnitInfo FindNearestNonQueenEnemy()
    {
        return UnitManager.Instance.GetClosestNonQueenEnemy(myInfo.transform.position, myInfo.team, 20f);
    }

    public float FindNearestEnemyDist()
    {
        UnitInfo nearest = FindNearestEnemy();

        // If there are no enemies in sight range, just return the sight range.
        if (nearest == null) return 20f;

        return Vector3.Distance(myInfo.transform.position, nearest.transform.position);
    }

    /// <summary>
    /// Finds the furthest enemy within a given range, excluding a specific enemy.
    /// </summary>
    public UnitInfo FindFurthestEnemyInRange(float sightRange, float minRange, GameObject exclude)
    {
        var visibleEnemies = UnitManager.Instance.GetVisibleEnemyUnits(myInfo.transform.position, myInfo.team, sightRange);
        UnitInfo furthest = null;
        float maxDist = float.MinValue;

        foreach (UnitInfo u in visibleEnemies)
        {
            if (u.go == exclude) continue;

            float dist = Vector3.Distance(myInfo.transform.position, u.transform.position);

            if (dist > maxDist && dist >= minRange)
            {
                maxDist = dist;
                furthest = u;
            }
        }
        return furthest;
    }

    /// <summary>
    /// Forwards damage events to the active state.
    /// </summary>
    public void DamageTaken()
    {
        currentState.OnDamageTaken();
    }

    /// <summary>
    /// Spawns food items around the beetle and removes it from the game.
    /// </summary>
    public void Death()
    {
        for (int i = 0; i < foodAmount; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * dropRadius;
            Vector3 randomPos = transform.position + new Vector3(randomCircle.x, randomCircle.y, 0);
            Instantiate(foodPrefab, randomPos, Quaternion.identity);
        }
        if (UnitManager.Instance != null)
        {
            UnitManager.Instance.UnregisterUnit(myInfo);
        }
        Destroy(gameObject);
    }

    public Vector3 GetReachableGridPoint(
        Vector3 origin,
        float minRange,
        float maxRange,
        int attempts = 20)
    {
        NavigationGrid grid = NavigationManager.Instance.OverworldGrid;

        if (grid == null)
        {
            Debug.LogWarning("Navigation grid is null");
            return myInfo.transform.position;
        }

        // Ensure origin is inside a walkable cell.
        Vector2Int originCell =
            grid.WorldToCell(origin);

        NavigationCell startCell =
            grid.GetCell(originCell);

        if (startCell == null || !startCell.Walkable)
        {
            origin = myInfo.transform.position;
        }

        for (int i = 0; i < attempts; i++)
        {
            Vector2 dir2D = Random.insideUnitCircle.normalized;

            float t = Random.value;
            float dist = Mathf.Lerp(minRange, maxRange, t * t);

            Vector3 candidate =
                origin +
                new Vector3(dir2D.x, dir2D.y, 0f) * dist;

            Vector2Int candidateCell =
                grid.WorldToCell(candidate);

            NavigationCell cell =
                grid.GetCell(candidateCell);

            if (cell == null)
                continue;

            if (!cell.Walkable)
                continue;

            return cell.WorldPosition;
        }

        Debug.LogWarning(
            $"No valid grid point found for origin {origin}, maxRange {maxRange}");

        return myInfo.transform.position;
    }

    /// <summary>
    /// Attempts to generate a retreat point that moves the beetle away from the nearest enemy.
    /// 
    /// The method biases the retreat direction away from the threat and searches for a reachable
    /// NavMesh position within a retreat distance band. If no valid retreat point can be found,
    /// the beetle's current position is returned and a warning is logged.
    /// </summary>
    /// <param name="maxAttempts">
    /// Number of sampling attempts used when searching for a valid retreat point.
    /// </param>
    /// <returns>
    /// A reachable retreat position, or the beetle's current position if none could be found.
    /// </returns>
    public Vector3 GetRetreatPoint(int maxAttempts = 20)
    {
        UnitInfo enemy = FindNearestEnemy();

        // No enemy: fallback to a generic movement point
        if (enemy == null)
        {
            Vector3 fallback =
                GetReachableGridPoint(transform.position, 3f, 8f, maxAttempts);

            if (fallback == transform.position)
            {
                Debug.LogWarning(
                    $"[{name}] Retreat fallback failed (no enemy): no reachable NavMesh point found.");
            }

            return fallback;
        }

        // Direction away from the enemy
        Vector3 away = myInfo.transform.position - enemy.transform.position;

        if (away.sqrMagnitude < 0.01f)
            away = Random.insideUnitCircle.normalized;
        else
            away.Normalize();

        // Bias the origin slightly away from the enemy to reduce bad samples
        Vector3 biasedOrigin = transform.position + away * 0.5f;

        Vector3 retreatPoint =
            GetReachableGridPoint(
                biasedOrigin,
                minRange: 6f,
                maxRange: 12f,
                attempts: maxAttempts
            );

        if (retreatPoint == transform.position)
        {
            Debug.LogWarning(
                $"[{name}] Retreat failed: no valid reachable retreat point found. " +
                $"Enemy: {enemy.go.name}");
        }

        return retreatPoint;
    }
}
