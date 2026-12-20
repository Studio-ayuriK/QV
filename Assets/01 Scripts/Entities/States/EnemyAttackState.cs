using UnityEngine;

public class EnemyAttackState : EnemyState
{
    public EnemyAttackState(EnemyController enemyController, EnemyStateMachine enemyStateMachine) : base(enemyController, enemyStateMachine) { }

    public override void Enter()
    {
        EnemyController.movement.Stop();

        // Base Layer의 Hit 애니메이션 자세에서 벗어나기
        Animator animator = EnemyController.enemy.Animator;

        if (animator != null)
        {
            animator.CrossFade(EnemyAnimationsData.Idle, 0.1f, 0);
        }

        EnemyController.combat.BeginAttack();
    }

    public override void Update()
    {
        Transform target = EnemyController.detector.Target;

        // 플레이어를 놓친 경우
        if (target == null)
        {
            EnemyStateMachine.ChangeState(EnemyController.idleState);
            return;
        }

        // 공격 애니메이션 중에는 현재 상태 유지
        if (EnemyController.combat.IsAttackAnimationPlaying) return;

        // 전방 공격 범위 이탈
        if(!EnemyController.combat.IsTargetInAttackRange(target) )
        {
            EnemyStateMachine.ChangeState(EnemyController.chaseState);
            return;
        }
    }

    public override void Exit()
    {
        EnemyController.combat.EndAttack();
    }
}
