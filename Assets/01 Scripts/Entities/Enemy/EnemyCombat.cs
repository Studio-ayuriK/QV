using UnityEngine;
using static AttackStrategies;

public class EnemyCombat : CombatBase
{
    #region Attack Settings

    [Header("Attack Settings")]
    [SerializeField]
    private AttackType _attackType = AttackType.Melee;

    private const string _AttackLayerName = "Upper Layer";
    private int _attackLayerIndex = -1;

    [Header("Animation Settings")]
    [SerializeField]
    private float _crossFadeDuration = 0.1f;

    [Header("Ranged Attack Settings")]
    [SerializeField]
    private AttackProjectile _projectilePrefab;

    [SerializeField]
    private Transform _projectileSpawnPoint;

    [SerializeField]
    private float _projectileAimHeight = 0.8f;

    [Header("Directional Attack Settings")]
    [SerializeField, Range(0f, 360f)]
    private float _attackAngle = 90f;    // 전체 공격 각도

    [SerializeField]
    private Transform _attackDirectionReference;    // 공격 방향을 참조할 Transform

    // 공격 전체 각도
    public float AttackAngle => _attackAngle;

    // 실제 공격 방향
    public Vector3 AttackForward
    {
        get
        {
            Transform reference =
                _attackDirectionReference != null
                    ? _attackDirectionReference
                    : transform;

            Vector3 forward = reference.forward;
            forward.y = 0f;

            return forward.sqrMagnitude > 0.0001f
                ? forward.normalized
                : Vector3.zero;
        }
    }

    #endregion

    #region Components

    private Enemy _enemy;
    private EnemyDetector _detector;
    private Animator _animator;

    #endregion

    #region Strategy Pattern
    private IAttackStrategy _meleeStrategy;
    private IAttackStrategy _rangedStrategy;
    #endregion

    #region Attack Status

    private bool _isAttacking;               // 현재 공격 중인지 여부
    private bool _isAttackAnimationPlaying;  // 공격 애니메이션이 재생 중인지 여부
    private bool _hasExecutedAttack;         // 공격이 실제로 수행되었는지 여부

    private float _attackTimer;

    public AttackType CurrentAttackType => _attackType;
    public bool IsAttacking => _isAttacking;
    public bool IsAttackAnimationPlaying => _isAttackAnimationPlaying;

    private bool _isInitialized;

    #endregion

    // 초기화
    public bool Initialize(Enemy enemy)
    {
        if (_isInitialized) return true;

        if (enemy == null) return false;
        
        this._enemy = enemy;
        owner = enemy;
        
        _detector = enemy.GetComponent<EnemyDetector>();
        _animator = enemy.Animator;

        if (_detector == null || _animator == null) return false;

        //  공격용 Animator Layer 확인
        _attackLayerIndex = _animator.GetLayerIndex(_AttackLayerName);
        if (_attackLayerIndex < 0)
        {
            return false;
        }
        _animator.SetLayerWeight(_attackLayerIndex, 0f);

        // 근접 공격 전략 초기화
        _meleeStrategy = new MeleeAttackStrategy();

        // 원거리 공격 전략 초기화
        if (_attackType == AttackType.Ranged)
        {
            if (_projectilePrefab == null || _projectileSpawnPoint == null)
            {
                return false;
            }

            _rangedStrategy = new RangedAttackStrategy(
                _projectilePrefab,
                _projectileSpawnPoint,
                _projectileAimHeight
            );
        }

        _isInitialized = true;

        return true;
    }

    private void Update()
    {
        if (!_isInitialized || !_isAttacking)
            return;

        if (_enemy == null || _enemy.IsDead)
        {
            EndAttack();
            return;
        }

        if (_attackTimer > 0f)
            _attackTimer -= Time.deltaTime;

        if (_isAttackAnimationPlaying) return;
        
        if (_attackTimer <= 0f)
        {
            if (PerformAttack())
            {
                // 쿨다운이 0일 때 매 프레임 공격하는 것 방지
                _attackTimer = Mathf.Max(_enemy.AttackCooldown, 0.05f);
            }
            else _attackTimer = 0.1f; // 공격 실패 시 짧은 딜레이를 줘서 반복 공격 방지
        }
    }

    #region Attack Control

    // 공격 시작
    public void BeginAttack()
    {
        if (!_isInitialized || _isAttacking || _enemy.IsDead)
            return;

        _isAttacking = true;
        
        _attackTimer = 0f;

        _hasExecutedAttack = false;
        _isAttackAnimationPlaying = false;
    }

    // 공격 종료
    public void EndAttack()
    {
        _isAttacking = false;

        _hasExecutedAttack = false;
        _isAttackAnimationPlaying = false;

        _attackTimer = 0f;

        // 공격 레이어 비활성화
        if (_animator != null && _attackLayerIndex >= 0)
        {
            _animator.SetLayerWeight(_attackLayerIndex, 0f);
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

        _hasExecutedAttack = false;

        switch (_attackType)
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

        return _isAttackAnimationPlaying;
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
        if (_animator == null || _attackLayerIndex < 0)
            return;

        if (!_animator.HasState(_attackLayerIndex, stateHash))
        {
            _isAttackAnimationPlaying = false;
            return;
        }

        // 공격 레이어 활성화
        _animator.SetLayerWeight(_attackLayerIndex, 1f);

        _hasExecutedAttack = false;
        _isAttackAnimationPlaying = true;

        // 공격 애니메이션 재생
        _animator.CrossFade(
            stateHash,
            _crossFadeDuration,
            _attackLayerIndex,
            0f
        );
    }
    #endregion

    #region Animation Events

    // 근접 공격 Animation Event
    public void AnimationEvent_MeleeAttack()
    {
        //Debug.Log($"{name}: 근접 공격 Animation Event 실행");
        if (!_isAttacking || 
            !_isAttackAnimationPlaying ||
            _attackType != AttackType.Melee ||
            _hasExecutedAttack)
            return;

        MeleeAttack();
    }

    // 원거리 공격 Animation Event
    public void AnimationEvent_RangedAttack()
    {
        //Debug.Log($"{name}: 원거리 공격 Animation Event 실행");

        if (!_isAttacking || 
            !_isAttackAnimationPlaying ||
            _attackType != AttackType.Ranged ||
            _hasExecutedAttack)
            return;

        RangedAttack();
    }

    // 공격 애니메이션 종료 Animation Event
    public void AnimationEvent_AttackFinished()
    {
        _isAttackAnimationPlaying = false;

        if (_animator != null && _attackLayerIndex >= 0)
        {
            _animator.SetLayerWeight(_attackLayerIndex, 0f);
        }
    }

    #endregion

    #region Melee Attack

    // 실제 근접 공격
    private void MeleeAttack()
    {
        if (_enemy.IsDead || _hasExecutedAttack) return;

        if (!TryGetTarget(out SkeletalEntity target)) return;

        if (_meleeStrategy == null) return;

        _hasExecutedAttack = true;

        ExecuteAttack(_meleeStrategy, target, _enemy.AttackDamage);
    }

    #endregion

    #region Ranged Attack

    // 실제 원거리 공격
    private void RangedAttack()
    {
        if (_enemy.IsDead || _hasExecutedAttack) return;

        if (!TryGetTarget(out SkeletalEntity target))
            return;
        if (_rangedStrategy == null) return;

        _hasExecutedAttack = true;

        ExecuteAttack(_rangedStrategy, target, _enemy.AttackDamage);
    }

    #endregion

    #region Target & Distance
    // 전방 공격 범위 확인
    public bool IsTargetInAttackRange(Transform target)
    {
        if (_enemy == null || target == null)
            return false;

        Vector3 direction = target.position - _enemy.transform.position;

        direction.y = 0f;

        // 공격 거리 확인
        if (direction.magnitude > _enemy.AttackRange)
            return false;

        // 공격 방향 확인
        Vector3 forward = AttackForward;

        // 전방과 타깃 사이의 각도 확인
        float angle = Vector3.Angle(forward, direction);

        return angle <= _attackAngle * 0.5f;
    }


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

        // 거리 및 전방 각도 검사
        if(!IsTargetInAttackRange(foundTarget.transform)) return false;

        /* // 기존 코드
        //float distance = GetHorizontalDistance(
        //    transform.position,
        //    foundTarget.transform.position
        //);

        //if (distance > _enemy.AttackRange) return false;
        */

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