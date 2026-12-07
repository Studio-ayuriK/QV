using UnityEngine;
using static AttackStrategies;

public class EnemyCombat : CombatBase
{
    #region Attack Settings

    [Header("Attack Settings")]
    [SerializeField]
    private AttackType attackType = AttackType.Melee;

    private const string AttackLayerName = "Upper Layer";
    private int attackLayerIndex = -1;

    [Header("Animation Settings")]
    [SerializeField]
    private float crossFadeDuration = 0.1f;

    [Header("Ranged Attack Settings")]
    [SerializeField]
    private AttackProjectile projectilePrefab;

    [SerializeField]
    private Transform projectileSpawnPoint;

    [SerializeField]
    private float projectileAimHeight = 0.8f;

    #endregion

    #region Components

    private Enemy _enemy;
    private EnemyDetector _detector;
    private Animator _animator;

    #endregion

    #region Strategy Pattern
    private IAttackStrategy meleeStrategy;
    private IAttackStrategy rangedStrategy;
    #endregion

    #region Attack Status

    private bool isAttacking;               // 현재 공격 중인지 여부
    private bool isAttackAnimationPlaying;  // 공격 애니메이션이 재생 중인지 여부
    private bool hasExecutedAttack;         // 공격이 실제로 수행되었는지 여부

    private float attackTimer;

    public AttackType CurrentAttackType => attackType;
    public bool IsAttacking => isAttacking;
    public bool IsAttackAnimationPlaying => isAttackAnimationPlaying;

    private bool isInitialized;

    #endregion

    // 초기화
    public bool Initialize(Enemy enemy)
    {
        if (isInitialized) return true;

        if (enemy == null) return false;
        
        this._enemy = enemy;
        owner = enemy;
        
        _detector = enemy.GetComponent<EnemyDetector>();
        _animator = enemy.Animator;

        if (_detector == null || _animator == null) return false;

        //  공격용 Animator Layer 확인
        attackLayerIndex = _animator.GetLayerIndex(AttackLayerName);
        if (attackLayerIndex < 0)
        {
            return false;
        }
        _animator.SetLayerWeight(attackLayerIndex, 0f);

        // 근접 공격 전략 초기화
        meleeStrategy = new MeleeAttackStrategy();

        // 원거리 공격 전략 초기화
        if (attackType == AttackType.Ranged)
        {
            if (projectilePrefab == null || projectileSpawnPoint == null)
            {
                return false;
            }

            rangedStrategy = new RangedAttackStrategy(
                projectilePrefab,
                projectileSpawnPoint,
                projectileAimHeight
            );
        }

        isInitialized = true;

        return true;
    }

    private void Update()
    {
        if (!isInitialized || !isAttacking)
            return;

        if (_enemy == null || _enemy.IsDead)
        {
            EndAttack();
            return;
        }

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        if (isAttackAnimationPlaying) return;
        
        if (attackTimer <= 0f)
        {
            if (PerformAttack())
            {
                // 쿨다운이 0일 때 매 프레임 공격하는 것 방지
                attackTimer = Mathf.Max(_enemy.AttackCooldown, 0.05f);
            }
            else attackTimer = 0.1f; // 공격 실패 시 짧은 딜레이를 줘서 반복 공격 방지
        }
    }

    #region Attack Control

    // 공격 시작
    public void BeginAttack()
    {
        if (!isInitialized || isAttacking || _enemy.IsDead)
            return;

        isAttacking = true;
        
        attackTimer = 0f;

        hasExecutedAttack = false;
        isAttackAnimationPlaying = false;
    }

    // 공격 종료
    public void EndAttack()
    {
        isAttacking = false;

        hasExecutedAttack = false;
        isAttackAnimationPlaying = false;

        attackTimer = 0f;

        // 공격 레이어 비활성화
        if (_animator != null && attackLayerIndex >= 0)
        {
            _animator.SetLayerWeight(attackLayerIndex, 0f);
        }
    }

    // 애니메이션 Upper Layer
    public void CancelAttackForHit()
    {
        EndAttack();
    }

    #endregion

    #region Attack Execution

    // 공격 수행
    private bool PerformAttack()
    {
        if (_detector == null || _animator == null)
            return false;

        if (!TryGetTarget(out SkeletalEntity target))
        {
            return false;
        }

        hasExecutedAttack = false;

        switch (attackType)
        {
            case AttackType.Melee:
                PlayMeleeAttack();
                break;

            case AttackType.Ranged:
                PlayRangedAttack();
                break;

            default:
                return false;
        }

        return isAttackAnimationPlaying;
    }

    // 근접 공격 애니메이션
    private void PlayMeleeAttack()
    {
        PlayAttackAnimation(EnemyAnimationsData.MeleeAttack);
    }

    // 원거리 공격 애니메이션
    private void PlayRangedAttack()
    {
        PlayAttackAnimation(EnemyAnimationsData.RangedAttack);
    }

    // 공격 애니메이션 실행
    private void PlayAttackAnimation(int stateHash)
    {
        if (_animator == null || attackLayerIndex < 0)
            return;

        if (!_animator.HasState(attackLayerIndex, stateHash))
        {
            isAttackAnimationPlaying = false;
            return;
        }

        // 공격 레이어 활성화
        _animator.SetLayerWeight(attackLayerIndex, 1f);

        hasExecutedAttack = false;
        isAttackAnimationPlaying = true;

        // 공격 애니메이션 재생
        _animator.CrossFade(
            stateHash,
            crossFadeDuration,
            attackLayerIndex,
            0f
        );
    }
    #endregion

    #region Animation Events

    // 근접 공격 Animation Event
    public void AnimationEvent_MeleeAttack()
    {
        //Debug.Log($"{name}: 근접 공격 Animation Event 실행");
        if (!isAttacking || 
            !isAttackAnimationPlaying ||
            attackType != AttackType.Melee ||
            hasExecutedAttack)
            return;

        MeleeAttack();
    }

    // 원거리 공격 Animation Event
    public void AnimationEvent_RangedAttack()
    {
        //Debug.Log($"{name}: 원거리 공격 Animation Event 실행");

        if (!isAttacking || 
            !isAttackAnimationPlaying ||
            attackType != AttackType.Ranged ||
            hasExecutedAttack)
            return;

        RangedAttack();
    }

    // 공격 애니메이션 종료 Animation Event
    public void AnimationEvent_AttackFinished()
    {
        isAttackAnimationPlaying = false;

        if (_animator != null && attackLayerIndex >= 0)
        {
            _animator.SetLayerWeight(attackLayerIndex, 0f);
        }
    }

    #endregion

    #region Melee Attack

    // 실제 근접 공격
    private void MeleeAttack()
    {
        if (_enemy.IsDead || hasExecutedAttack) return;

        if (!TryGetTarget(out SkeletalEntity target)) return;

        if (meleeStrategy == null) return;

        hasExecutedAttack = true;

        ExecuteAttack(meleeStrategy, target, _enemy.AttackDamage);
    }

    #endregion

    #region Ranged Attack

    // 실제 원거리 공격
    private void RangedAttack()
    {
        if (_enemy.IsDead || hasExecutedAttack) return;

        if (!TryGetTarget(out SkeletalEntity target))
            return;
        if (rangedStrategy == null) return;

        hasExecutedAttack = true;

        ExecuteAttack(rangedStrategy, target, _enemy.AttackDamage);
    }

    #endregion

    #region Target & Distance

    // 타깃 확인 및 사거리 검사
    private bool TryGetTarget(out SkeletalEntity targetEntity)
    {
        targetEntity = null;

        if (_enemy == null || _enemy.IsDead || _detector == null)
            return false;

        Transform target = _detector.Target;

        if (target == null)
            return false;

        SkeletalEntity foundTarget =
            target.GetComponentInParent<SkeletalEntity>();

        if (foundTarget == null || foundTarget == _enemy) return false;

        if (foundTarget.IsDead) return false;

        float distance = GetHorizontalDistance(
            transform.position,
            foundTarget.transform.position
        );

        if (distance > _enemy.AttackRange) return false;

        targetEntity = foundTarget;

        return true;
    }

    // 수평 거리 계산
    private float GetHorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b);
    }

    #endregion
}