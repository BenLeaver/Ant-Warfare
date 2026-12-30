using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// State where the stag beetle roams to random NavMesh points.
/// </summary>
public class StagMoveState : StagBaseState
{
    public StagMoveState(StagStateManager manager) : base(manager) { }

    /// <summary>
    /// Attempts to chose a random navigable destination.
    /// </summary>
    public override void EnterState() {
        manager.SetRotationMode(UnitMovement.RotationMode.MovementDirection);
        manager.currentStateName = "Move";
        manager.anim.SetBool("isMoving", true);
        Vector3 randomPoint = manager.GetReachableGridPoint(manager.transform.position, 2f, 5f);
        if (randomPoint == manager.transform.position)
        {
            manager.ChangeState(manager.IdleState);
            return;
        }
        else
        {
            manager.SetDestination(randomPoint);
        }
    }

    public override void UpdateState() {
        if (manager.FindNearestEnemyDist() <= 15f){
            manager.ChangeState(manager.MoveTowardsEnemyState);
            return;
        }
        // TODO: Update HasActivePath to instead check distance to destination against a threshold.
        else if (!manager.HasActivePath()){
            manager.ChangeState(manager.IdleState);
            return;
        }
    }

    public override void OnDamageTaken() {
        manager.ChangeState(manager.MoveTowardsEnemyState);
    }
}
