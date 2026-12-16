using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(EnemyController))]
public class Enemy : SkeletalEntity
{
    #region Enemy Data

    [Header("Enemy Data")]
    [SerializeField] private EnemyDataSO _enemyData;

    private int _attackDamage;

    private float _enemyMoveSpeed;
    private float _attackRange;
    private float _attackCooldown;

    public int AttackDamage => _attackDamage;
    public float MoveSpeed => _enemyMoveSpeed;
    public float AttackRange => _attackRange;
    public float AttackCooldown => _attackCooldown;
    #endregion

    private EnemyController _enemyController;
    private bool _isInitialized;

    [Header("Gizmo Settings")]
    [SerializeField]
    private Color _attackRangeColor = Color.cyan;

    // 초기화
    public bool Initialize(EnemyController controller)
    {
        if (_isInitialized)
            return true;

        if (controller == null || _enemyData == null)
        {
            return false;
        }

        _enemyController = controller;

        if (_animator == null)
        {
            _animator = GetComponent<Animator>();

            if (_animator == null)
                _animator = GetComponentInChildren<Animator>();
        }

        if (_animator == null)
        {
            return false;
        }

        EnemyCopyData();

        // 부모 클래스의 공통 체력 초기화
        InitializeHealth(_enemyData.MaxHealth);

        _isInitialized = true;

        return true;
    }

    // SO 데이터 복사
    private void EnemyCopyData()
    {
        _attackDamage = _enemyData.AttackDamage;

        _enemyMoveSpeed = _enemyData.MoveSpeed;
        _attackRange = _enemyData.AttackRange;
        _attackCooldown = _enemyData.AttackCooldown;
    }

    // 사망 처리
    protected override void Die()
    {
        if (IsDead) return;

        base.Die();

        // 몬스터 FSM을 죽은 상태로 전환
        _enemyController?.EnterDeadState();
    }

    public override void TakeDamage(int damage, SkeletalEntity attacker)
    {
        if(IsDead || damage <= 0) return;

        _enemyController?.detector.TrySetTargetFromDamage(attacker);

        int previousHealth = CurrentHealth;

        // 공통 체력 감소 처리
        base.TakeDamage(damage, attacker);

        // 체력이 감소하지 않았거나 사망한 경우
        if (CurrentHealth >= previousHealth || IsDead) return;

        // 공격자 감지 및 타겟 설정
        _enemyController?.detector.TrySetTargetFromDamage(attacker);

        // 피격 상태 진입
        _enemyController?.EnterHitState();
    }

    private void OnDrawGizmosSelected()
    {
        if (_enemyData == null)
            return;

        EnemyCombat _enemyCombat = GetComponent<EnemyCombat>();

        if(_enemyCombat == null) return;

        DrawAttackRange(
            transform.position,
            _enemyData.AttackRange,
            _enemyCombat.AttackForward,
            _enemyCombat.AttackAngle
        );
    }

    private const int GizmoArcSegments = 48;

    private void DrawAttackRange(Vector3 center, float radius, Vector3 forward, float attackAngle)
    {
        if (forward.sqrMagnitude < 0.0001f)
            return;

        forward.y = 0f;
        forward.Normalize();

        Gizmos.color = _attackRangeColor;

        // 360도 공격이면 원형으로 표시
        if (attackAngle >= 360f)
        {
            DrawAttackRangeCircle(center, radius);
            return;
        }

        float halfAngle = attackAngle * 0.5f;

        // 부채꼴 시작 지점
        Vector3 previousPoint =
            center +
            Quaternion.AngleAxis(-halfAngle, Vector3.up)
            * forward * radius;

        // 부채꼴 왼쪽 경계
        Gizmos.DrawLine(center, previousPoint);

        // 원호 그리기
        for (int i = 1; i <= GizmoArcSegments; i++)
        {
            float angle =
                -halfAngle +
                attackAngle * i / GizmoArcSegments;

            Vector3 direction =
                Quaternion.AngleAxis(angle, Vector3.up)
                * forward;

            Vector3 nextPoint =
                center + direction * radius;

            Gizmos.DrawLine(previousPoint, nextPoint);

            previousPoint = nextPoint;
        }

        // 부채꼴 오른쪽 경계
        Gizmos.DrawLine(center, previousPoint);
    }

    private void DrawAttackRangeCircle(Vector3 center, float radius)
    {
        Vector3 previousPoint =
            center + new Vector3(radius, 0f, 0f);

        for (int i = 1; i <= GizmoArcSegments; i++)
        {
            float angle =
                i * Mathf.PI * 2f / GizmoArcSegments;

            Vector3 nextPoint = center + new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius
            );

            Gizmos.DrawLine(previousPoint, nextPoint);

            previousPoint = nextPoint;
        }
    }
}