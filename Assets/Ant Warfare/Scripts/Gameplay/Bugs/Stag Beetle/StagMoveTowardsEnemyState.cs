using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StagMoveTowardsEnemyState : StagBaseState
{
    public StagMoveTowardsEnemyState(StagStateManager manager) : base(manager) { }

    private float repathTimer;

    public override void EnterState() {
        manager.SetRotationMode(UnitMovement.RotationMode.MovementDirection);
        manager.currentStateName = "MoveTowardsEnemy";
        manager.anim.SetBool("isMoving", true);

        repathTimer = 999f;
    }

    public override void UpdateState() {
        UnitInfo closestEnemy = manager.FindNearestEnemy();

        if (closestEnemy == null)
        {
            manager.ChangeState(manager.IdleState);
            return;
        }
        if (closestEnemy.transform == null)
        {
            manager.ChangeState(manager.IdleState);
            return;
        }

        // Update enemy destination target
        repathTimer += Time.deltaTime;
        if (repathTimer >= 0.5f)
        {
            repathTimer = 0f;
            manager.SetDestination(closestEnemy.transform.position);
        }
        
        float closestEnemyDist = Vector3.Distance(manager.transform.position, closestEnemy.transform.position);
        if (closestEnemyDist < 4f){
            manager.ChangeState(manager.AttackIdleState);
            return;
        }
        else if (closestEnemyDist > 15f)
        {
            manager.ChangeState(manager.IdleState);
            return;
        }
    }

    public override void OnDamageTaken() { }
}
