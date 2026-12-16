using UnityEngine;

public class EnemyChaseState : EnemyState
{
    private float _repathTimer;      // 경로 찾는 시간
    private const float RepathInterval = 0.2f;  //  재경로 탐색 시간
    public EnemyChaseState(EnemyController enemyController, EnemyStateMachine enemyStateMachine) : base(enemyController, enemyStateMachine)
    {
    }

    public override void Enter()
    {
        _repathTimer = 0f;
        EnemyController.movement.Resume();
        EnemyController.enemy.Animator.CrossFade(EnemyAnimationsData.Run, 0.1f, 0);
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

        float distance = GetHorizontalDistance(EnemyController.transform.position, target.position);

        // 공격 사거리 진입
        //if (distance <= EnemyController.enemy.AttackRange)
        if(EnemyController.combat.IsTargetInAttackRange(target))
        {
            EnemyStateMachine.ChangeState(EnemyController.attackState);
            return;
        }

        // 일정 간격으로 목적지 갱신
        _repathTimer -= Time.deltaTime;

        if (_repathTimer <= 0f)
        {
            EnemyController.movement.SetDestination(target.position);

            _repathTimer = RepathInterval;
        }
    }

    public override void Exit()
    {
        EnemyController.movement.Stop();
    }
}
