using UnityEngine;

public class EnemyDeadState : EnemyState
{
    public EnemyDeadState(
        EnemyController enemyController,
        EnemyStateMachine enemyStateMachine)
        : base(enemyController, enemyStateMachine)
    {
    }
    public override bool IsTerminal => true;

    public override void Enter()
    {
        EnemyController.combat.EndAttack();
        EnemyController.movement.Stop();
        EnemyController.detector.enabled = false;

        Debug.Log($"{EnemyController.name}: DeadState 진입");
        // 추후 사망 애니메이션,
        // 충돌 비활성화 등의 처리를 추가.
        EnemyController.enemy.Animator.CrossFade(EnemyAnimationsData.Death, 0.1f, 0);

    }

    public override void Update()
    {
        // 사망 상태에서는 일반 AI 행동을 수행하지 않음.
    }
}