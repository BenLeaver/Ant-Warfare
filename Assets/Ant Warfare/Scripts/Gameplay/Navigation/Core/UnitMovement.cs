using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Ant.Navigation;

[RequireComponent(typeof(Animator))]
public class UnitMovement : MonoBehaviour
{
    public enum RotationMode
    {
        MovementDirection,
        ClosestEnemy,
        None
    }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float waypointReachDistance = 0.5f;
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Separation")]
    [SerializeField] private bool enableSeparation = true;
    [SerializeField] private float separationRadius = 5f;
    [SerializeField] private float separationWeight = 0.4f;

    [Header("Collision")]
    [SerializeField] private bool enableCollisionResolution = true;

    private UnitInfo myInfo;

    private List<Vector2> currentPath;
    private int currentWaypointIndex;

    private RotationMode rotationMode = RotationMode.MovementDirection;

    public float MoveSpeed => moveSpeed;
    public List<Vector2> CurrentPath => currentPath;
    public int CurrentWaypointIndex => currentWaypointIndex;

    public bool AutoRotate
    {
        get => rotationMode != RotationMode.None;
        set => rotationMode = value
            ? RotationMode.MovementDirection
            : RotationMode.None;
    }

    public bool HasActivePath()
    {
        return currentPath != null &&
               currentWaypointIndex < currentPath.Count;
    }

    public void Initialize(UnitInfo info)
    {
        myInfo = info;
    }

    public void SetSpeed(float speed)
    {
        moveSpeed = Mathf.Max(0f, speed);
    }

    public void MultiplySpeed(float multiplier)
    {
        SetSpeed(moveSpeed * multiplier);
    }

    public void SetRotationMode(RotationMode mode)
    {
        rotationMode = mode;
    }

    public void SetDestination(Vector3 target)
    {
        currentPath = NavigationManager.Instance.RequestPath(
            transform.position,
            target
        );

        currentWaypointIndex = 0;
    }

    public void StopMovement()
    {
        currentPath = null;
        currentWaypointIndex = 0;
    }

    public void Tick(float deltaTime)
    {
        if (myInfo == null)
            return;

        UpdatePathMovement(deltaTime);

        if (enableCollisionResolution)
            ResolveOverlaps();
    }

    private void UpdatePathMovement(float deltaTime)
    {
        if (!HasActivePath())
            return;

        Vector2 currentPos = transform.position;
        Vector2 waypoint = currentPath[currentWaypointIndex];

        Vector2 direction = waypoint - currentPos;
        float distance = direction.magnitude;

        if (distance <= waypointReachDistance)
        {
            currentWaypointIndex++;

            if (!HasActivePath())
                return;

            waypoint = currentPath[currentWaypointIndex];
            direction = waypoint - currentPos;
            distance = direction.magnitude;
        }

        if (distance < 0.0001f)
            return;

        direction.Normalize();

        Vector2 finalDirection = direction;

        if (enableSeparation)
        {
            Vector2 separation =
                CalculateSeparationForce() * separationWeight;

            Vector2 separatedDirection = direction + separation;

            if (separatedDirection.sqrMagnitude > 0.0001f)
                separatedDirection.Normalize();
            else
                separatedDirection = direction;

            Vector2 candidatePos =
                currentPos + separatedDirection * moveSpeed * deltaTime;

            if (IsWalkable(candidatePos))
                finalDirection = separatedDirection;
        }

        if (rotationMode == RotationMode.MovementDirection)
            SetRotation(finalDirection, deltaTime);

        float moveDistance = moveSpeed * deltaTime;

        if (moveDistance >= distance)
        {
            transform.position = new Vector3(
                waypoint.x,
                waypoint.y,
                transform.position.z
            );

            currentWaypointIndex++;
        }
        else
        {
            transform.position +=
                (Vector3)(finalDirection * moveDistance);
        }
    }

    private Vector2 CalculateSeparationForce()
    {
        Vector2 force = Vector2.zero;

        List<UnitInfo> nearbyUnits =
            UnitManager.Instance.GetNearbyUnits(transform.position);

        foreach (UnitInfo unit in nearbyUnits)
        {
            if (unit == myInfo)
                continue;

            if (unit.team != myInfo.team)
                continue;

            Vector2 offset =
                (Vector2)transform.position -
                (Vector2)unit.transform.position;

            float distance = offset.magnitude;

            if (distance < 0.001f || distance > separationRadius)
                continue;

            force += offset.normalized * 0.1f;
        }

        return force;
    }

    private void ResolveOverlaps()
    {
        List<UnitInfo> nearbyUnits =
            UnitManager.Instance.GetNearbyUnits(transform.position);

        Vector2 push = Vector2.zero;

        foreach (UnitInfo unit in nearbyUnits)
        {
            if (unit == myInfo)
                continue;

            Vector2 offset =
                (Vector2)transform.position -
                (Vector2)unit.transform.position;

            float distance = offset.magnitude;

            float minDistance =
                myInfo.Radius + unit.Radius;

            if (distance < 0.001f)
            {
                offset = Random.insideUnitCircle.normalized;
                distance = 0.001f;
            }

            if (distance >= minDistance)
                continue;

            float overlap = minDistance - distance;

            float totalMass = myInfo.Mass + unit.Mass;

            if (totalMass <= 0f)
                continue;

            float myShare = unit.Mass / totalMass;

            push += offset.normalized * overlap * myShare;
        }

        if (push.sqrMagnitude > 0.0001f)
        {
            Vector2 candidatePos =
                (Vector2)transform.position + push;

            if (IsWalkable(candidatePos))
            {
                transform.position = new Vector3(
                    candidatePos.x,
                    candidatePos.y,
                    transform.position.z
                );
            }
        }
    }

    private bool IsWalkable(Vector2 position)
    {
        return NavigationManager.Instance.TryGetWalkablePoint(position, out _);
    }

    public void SetRotation(Vector3 direction)
    {
        SetRotation(direction, Time.deltaTime);
    }

    private void SetRotation(Vector3 direction, float deltaTime)
    {
        direction.z = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(
                Vector3.forward,
                direction.normalized
            );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * deltaTime
        );
    }

    public void RotateTowardsClosestEnemy(float deltaTime)
    {
        if (myInfo == null)
            return;

        UnitInfo enemy =
            UnitManager.Instance.GetClosestEnemyUnit(
                transform.position,
                myInfo.team,
                20f
            );

        if (enemy == null)
            return;

        SetRotation(
            enemy.transform.position - transform.position,
            deltaTime
        );
    }

    public void UpdateRotation(float deltaTime)
    {
        if (rotationMode == RotationMode.ClosestEnemy)
            RotateTowardsClosestEnemy(deltaTime);
    }
}
