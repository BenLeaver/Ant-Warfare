using UnityEngine;
using Ant.Navigation;

/// <summary>
/// Acts as context for the stage beetle's finite state machine.
/// Holds state instances, runs updates, and provides shared utilities.
/// </summary>
public class StagStateManager : BugStateManager
{
    [Header("Movement")]
    public float moveSpeed = 3f;

    [Header("Attacks")]
    public float simpleAttackDamage = 50f;
    public float throwDamage = 40f;
    public GameObject throwImpactEffect;


    public StagIdleState IdleState { get; private set; }
    public StagMoveState MoveState { get; private set; }
    public StagMoveTowardsEnemyState MoveTowardsEnemyState { get; private set; }
    public StagAttackIdleState AttackIdleState { get; private set; }
    public StagSimpleAttackState SimpleAttackState { get; private set; }
    public StagThrowState ThrowState { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        IdleState = new StagIdleState(this);
        MoveState = new StagMoveState(this);
        MoveTowardsEnemyState = new StagMoveTowardsEnemyState(this);
        AttackIdleState = new StagAttackIdleState(this);
        SimpleAttackState = new StagSimpleAttackState(this);
        ThrowState = new StagThrowState(this);
    }

    private void Start()
    {
        ChangeSpeed(moveSpeed);

        currentState = IdleState;
        currentState.EnterState();
    }

    public override void Update()
    {
        base.Update();
    }

    public Vector3 GetEnemyThrowTarget(GameObject thrownAnt)
    {
        const float maxThrowRange = 20f;
        const float minThrowRange = 10f;
        const int attempts = 100;

        NavigationManager navigation = NavigationManager.Instance;

        UnitInfo targetEnemy = FindFurthestEnemyInRange(
            maxThrowRange,
            minThrowRange,
            thrownAnt
        );

        // Prefer throwing towards another enemy.
        if (targetEnemy != null)
        {
            Vector3 targetPos = targetEnemy.transform.position;

            targetPos.x += Random.Range(-1.5f, 1.5f);
            targetPos.y += Random.Range(-1.5f, 1.5f);

            if (navigation.TryGetWalkablePoint(
                targetPos,
                out Vector3 validTarget))
            {
                return validTarget;
            }
        }

        // Otherwise, generate a random walkable destination.
        Vector3 randomTarget = navigation.GetReachableGridPoint(
            transform.position,
            transform.position,
            minThrowRange,
            maxThrowRange,
            attempts
        );

        if (randomTarget == transform.position)
        {
            Debug.LogWarning(
                $"[{name}] Could not find a valid throw target."
            );
        }

        return randomTarget;
    }
}