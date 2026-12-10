using Unity.VisualScripting;
using UnityEngine;

public class EnemyIdleState : EnemyState
{
    public EnemyIdleState(EnemyController enemyController, EnemyStateMachine enemyStateMachine)
        : base(enemyController, enemyStateMachine) { }

    public override void Enter()
    {
        EnemyController.movement.Stop();
        EnemyController.enemy.Animator.CrossFade(EnemyAnimationsData.Idle, 0.1f,0);
    }

    public override void Update()
    {
        Transform target = EnemyController.detector.Target;

        if (target == null) return;

        float distance = GetHorizontalDistance(EnemyController.transform.position, target.position);

        if (distance <= EnemyController.enemy.AttackRange)
        {
            EnemyStateMachine.ChangeState(EnemyController.attackState);
            return;
        }

        if (EnemyController.detector.Target != null)
        {
            EnemyStateMachine.ChangeState(EnemyController.chaseState);
        }
    }
}
