using UnityEngine;
using Ant.Navigation;

/// <summary>
/// Base state manager for bug units.
/// 
/// Handles unit registration, movement & rotation (via UnitMovement), enemy queries, retreat behaviour, damage forwarding, and death.
/// 
/// Movement is handled by UnitMovement.
/// Navigation is handled by NavigationManager.
/// </summary>
[RequireComponent(typeof(UnitMovement))]
public class BugStateManager : StateManager, IPhysicalUnit
{
    public UnitInfo myInfo;
    public Animator anim;

    protected UnitMovement movement;

    public GameObject foodPrefab;
    public int foodAmount = 5;
    public float dropRadius = 2f;

    [Header("Physical Properties")]

    [SerializeField] private float collisionRadius = 0.75f;
    [SerializeField] private float collisionMass = 5f;

    public float CollisionRadius => collisionRadius;
    public float CollisionMass => collisionMass;

    protected virtual void Awake()
    {
        movement = GetComponent<UnitMovement>();
    }

    private void OnEnable()
    {
        if (UnitManager.Instance != null)
        {
            myInfo = UnitManager.Instance.RegisterUnit(gameObject);
            movement.Initialize(myInfo);
        }
    }

    public override void Update()
    {
        base.Update();

        movement.Tick(Time.deltaTime);
        movement.UpdateRotation(Time.deltaTime);
        anim.SetBool("isMoving", movement.HasActivePath());
    }

    public bool HasActivePath()
    {
        return movement.HasActivePath();
    }

    public void SetDestination(Vector3 target)
    {
        movement.SetDestination(target);
        anim.SetBool("isMoving", movement.HasActivePath());
    }

    public void StopMovement()
    {
        movement.StopMovement();
        anim.SetBool("isMoving", false);
    }

    public void ChangeSpeed(float newSpeed)
    {
        movement.SetSpeed(newSpeed);
        anim.SetFloat("moveSpeed", movement.MoveSpeed);
    }

    public void SetRotation(Vector3 direction)
    {
        movement.SetRotation(direction);
    }

    public void SetRotationMode(UnitMovement.RotationMode mode)
    {
        movement.SetRotationMode(mode);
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
        return NavigationManager.Instance.GetReachableGridPoint(
            origin,
            fallback: myInfo.transform.position,
            minRange: minRange,
            maxRange: maxRange,
            attempts: attempts
        );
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
            return GetReachableGridPoint(
                transform.position,
                3f,
                8f,
                maxAttempts
            );
        }

        // Direction away from the enemy
        Vector3 away = myInfo.transform.position - enemy.transform.position;

        away.z = 0f;

        if (away.sqrMagnitude < 0.01f)
        {
            away = Random.insideUnitCircle.normalized;
        }
        else
        {
            away.Normalize();
        }

        // Bias the origin slightly away from the enemy to reduce bad samples
        Vector3 biasedOrigin = myInfo.transform.position + away * 0.5f;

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
