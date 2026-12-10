using System;
using UnityEngine;

public class EnemyDetector : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float _detectionRange = 8f; // 감지 범위
    [SerializeField] private LayerMask _playerLayer;     // 감지 할 플레이어 레이어
    [SerializeField] private float _scanInterval = 0.2f; // 스캔 간격

    // 전방 감지 각도
    [SerializeField, Range(0f, 360f)]
    private float _fieldOfView = 120f; // 기본값 120도

    // 전방 방향을 참조할 Transform
    [SerializeField]
    private Transform _forwardReference;

    public Transform Target { get; private set; }

    private readonly Collider[] _players = new Collider[32];
    private float _scanTimer;
    private bool _isDamageAggroTarget;


    private void Awake()
    {
        if (_playerLayer.value == 0)
        {
            Debug.LogWarning(
                $"{name}: Player LayerMask가 설정되지 않았습니다.",
                this
            );
        }

    }
    // Update is called once per frame
    void Update()
    {
        _scanTimer -= Time.deltaTime;

        if (_scanTimer > 0f) return;

        _scanTimer = _scanInterval;
        DetectPlayer();
    }

    private void DetectPlayer()
    {
        // 기존 타깃 유효성 확인
        if (Target != null)
        {
            bool isTargetInvalid = !Target.gameObject.activeInHierarchy ||
                GetHorizontalDistance(transform.position, Target.position) > _detectionRange;

            // 시야각 확인
            if (!_isDamageAggroTarget && !IsInFieldOfView(Target.position))
            {
                isTargetInvalid = true;
            }
            else return;
        }
        else
        {
            _isDamageAggroTarget = false;
        }

        // 원형 범위 내 플레이어 감지
        int count = Physics.OverlapSphereNonAlloc(
            transform.position, 
            _detectionRange,
            _players, 
            _playerLayer,
            QueryTriggerInteraction.Collide
        );

        Transform nearestTarget = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider hit = _players[i];

            if (hit == null) continue;

            Transform candidate = hit.transform;

            // 플레이어 콜라이더가 자식 오브젝트에 있는 경우도 처리
            if (!candidate.CompareTag("Player"))
                candidate = candidate.root;

            if (!candidate.CompareTag("Player"))
                continue;

            if (!IsInFieldOfView(candidate.position)) continue;

            float distance = GetHorizontalDistance(transform.position, candidate.position);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestTarget = candidate;
            }
        }

        Target = nearestTarget;
    }

    private bool IsInFieldOfView(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        // 적의 전방 방향
        Transform reference = _forwardReference != null ? _forwardReference : transform;
        Vector3 forward = reference.forward;
        forward.y = 0f;

        // 전방 방향과 타깃 방향 사이의 각도
        float angle = Vector3.Angle(forward, direction);

        // 시야각의 절반 이내 인지 확인
        return angle <= _fieldOfView * 0.5f;
    }

    private float GetHorizontalDistance(Vector3 position1, Vector3 position2)
    {
        position1.y = 0f;
        position2.y = 0f;

        return Vector3.Distance(position1, position2);
    }

    public bool TrySetTargetFromDamage(SkeletalEntity attacker)
    {
        if (attacker == null || attacker.IsDead)
            return false;

        Transform attackerTransform = attacker.transform.root;

        if (!attackerTransform.CompareTag("Player")) return false;

        float distance = GetHorizontalDistance(transform.position, attackerTransform.position);

        if (distance > _detectionRange) return false;

        Target = attackerTransform;
        
        _isDamageAggroTarget = true;
    
        return true;

    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;

        Transform reference =
            _forwardReference != null ? _forwardReference : transform;

        Vector3 forward = reference.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
            return;

        forward.Normalize();

        Gizmos.color = Color.yellow;

        // 기존 감지 범위
        Gizmos.DrawWireSphere(origin, _detectionRange);

        // 전방 시야각
        float halfAngle = _fieldOfView * 0.5f;

        Vector3 leftDirection =
            Quaternion.Euler(0f, -halfAngle, 0f) * forward;

        Vector3 rightDirection =
            Quaternion.Euler(0f, halfAngle, 0f) * forward;

        Gizmos.color = Color.green;

        Gizmos.DrawLine(
            origin,
            origin + leftDirection * _detectionRange
        );

        Gizmos.DrawLine(
            origin,
            origin + rightDirection * _detectionRange
        );

        Gizmos.DrawRay(
            origin,
            forward * _detectionRange
        );
    }
}
