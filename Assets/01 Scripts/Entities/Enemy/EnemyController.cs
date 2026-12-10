using UnityEngine;

[RequireComponent(typeof(EnemyDetector))]
[RequireComponent(typeof(EnemyCombat))]
public class EnemyController : MonoBehaviour
{
    #region Enemy AI
    public Enemy enemy { get; private set; }
    public EnemyDetector detector { get; private set; }     
    public IEnemyMovement movement { get; private set; }
    public EnemyStateMachine stateMachine { get; private set; }
    public EnemyCombat combat { get; private set; }
    #endregion


    #region Enemy State
    public EnemyIdleState idleState { get; private set; }           // 대기
    public EnemyChaseState chaseState { get; private set; }         // 추격
    public EnemyAttackState attackState { get; private set; }       // 공격
    public EnemyHitState hitState { get; private set; }             // 피격
    public EnemyDeadState deadState { get; private set; }           // 죽음
    #endregion

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        detector = GetComponent<EnemyDetector>();
        combat = GetComponent<EnemyCombat>();   
        movement = GetComponent<NavMeshMovement>();

        // 필수 컴포넌트 확인
        if (enemy == null || detector == null ||
            combat == null || movement == null)
        {
            enabled = false;
            return;
        }

        if (!enemy.Initialize(this))
        {
            enabled = false;
            return;
        }

        if(!combat.Initialize(enemy))
        {
            enabled = false;
            return;
        }

        // 상태 머신 초기화
        stateMachine = new EnemyStateMachine();

        idleState = new EnemyIdleState(this, stateMachine);
        chaseState = new EnemyChaseState(this, stateMachine);
        attackState = new EnemyAttackState(this, stateMachine);
        hitState = new EnemyHitState(this, stateMachine);
        deadState = new EnemyDeadState(this, stateMachine);

    }

    private void Start()
    {
        if (movement is NavMeshMovement navMeshMovement) navMeshMovement.Initialize(enemy.MoveSpeed);

        stateMachine.Initialize(idleState);
    }

    private void Update()
    {
        stateMachine.Update();
    }
    

    // 죽은 상태 호출
    public void EnterDeadState()
    {
        if (stateMachine == null || deadState == null)
            return;

        stateMachine.ChangeState(deadState);
    }

    // 피격 상태 호출
    public void EnterHitState()
    {
        if(enemy == null || enemy.IsDead) return;

        if (stateMachine == null || hitState == null) return;
        
        // 이미 hitState라면
        if (stateMachine.CurrentState == hitState)
        {
            hitState.RestartHitAnimation();
            return;
        }

        // 다른 상태라면
        stateMachine.ChangeState(hitState);
    }
    public void AnimationEvent_HitFinished()
    {
        if (enemy == null || enemy.IsDead)
            return;

        if (stateMachine == null || stateMachine.CurrentState != hitState) return;

        hitState?.AnimationFinished();
    }

}
