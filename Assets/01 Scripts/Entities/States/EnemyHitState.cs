using UnityEngine;

public class EnemyHitState : EnemyState
{
    private bool isAnimationFinished;
    public EnemyHitState(EnemyController enemyController,
        EnemyStateMachine enemyStateMachine) : base(enemyController, enemyStateMachine) { }

    public override void Enter()
    {
        isAnimationFinished = false;
        EnemyController.combat.CancelAttackForHit();     // 공격 정지
        EnemyController.movement.Stop();        // 이동 멈춤
        EnemyController.enemy.Animator.CrossFade(EnemyAnimationsData.Hit_A, 0.1f, 0);
    }

    public override void Update()
    {
        if (!isAnimationFinished)
            return;

        if (EnemyController.enemy.IsDead)
        {
            EnemyStateMachine.ChangeState(EnemyController.deadState);
            return;
        }

        Transform player = EnemyController.detector.Target;

        if (player == null)
        {
            EnemyStateMachine.ChangeState(EnemyController.idleState);
            return;
        }

        float distance = GetHorizontalDistance(EnemyController.transform.position, player.position);

        float attackRange = EnemyController.enemy.AttackRange;

        if (distance <= attackRange)
        {
            EnemyStateMachine.ChangeState(
                EnemyController.attackState
            );
        }
        else
        {
            EnemyStateMachine.ChangeState(
                EnemyController.chaseState
            );
        }
    }
    public void RestartHitAnimation()
    {
        if (EnemyController.enemy.IsDead) return;

        // 이전 애니메이션 종료 상태 초기화
        isAnimationFinished = false;
        Animator animator = EnemyController.enemy.Animator;

        if(animator != null)
        {
            animator.Play(EnemyAnimationsData.Hit_A, 0, 0f);
        }
        //Debug.Log("hit 애니메이션 재 실행");
    }
    public void AnimationFinished()
    {
        isAnimationFinished = true;
    }
}
