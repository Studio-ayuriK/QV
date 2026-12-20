using System;
using UnityEngine;

public class EnemyDetector : MonoBehaviour
{
    #region Detection Settings

    [Header("Detection Settings")]
    [SerializeField] private float _detectionRange = 8f; // 감지 범위
    [SerializeField] private LayerMask _playerLayer;     // 감지 할 플레이어 레이어
    [SerializeField] private float _scanInterval = 0.2f; // 스캔 간격

    // 전방 감지 각도
    [Header("Field Of View Settings")]
    [SerializeField, Range(0f, 360f)]
    private float _fieldOfView = 120f; // 기본값 120도

    // 전방 방향을 참조할 Transform
    [SerializeField]
    private Transform _forwardReference;    // 모델이 정면을 바라보지 않는 경우, ForwardReference 를 지정하여 전방 방향을 참조하도록 설정

    #endregion

    #region Detection Status
    public Transform Target { get; private set; }

    private readonly Collider[] _players = new Collider[32];
    private float _scanTimer;
    #endregion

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
            bool isTargetInvalid =
                !Target.gameObject.activeInHierarchy ||  
                GetHorizontalDistance(transform.position, Target.position) > _detectionRange;

            // 추격 범위 안에 있다면 시야각과 관계없이 기존 타깃 유지
            if (!isTargetInvalid)
                return;

            // 추격 범위를 벗어나거나 비활성화된 경우 타깃 해제
            Target = null;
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


            float distance = GetHorizontalDistance(transform.position, candidate.position);

            if(distance > _detectionRange) continue;

            // 시야각 검사
            if (!IsInFieldOfView(candidate.position)) continue;
            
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

        forward.Normalize(); // 전방 방향 벡터 정규화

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

        // 추격 가능 범위 밖에 있으면 타깃으로 지정하지 않음
        if (distance > _detectionRange) return false;

        Target = attackerTransform;

        // 피격에 의해 지정된 타깃은 시야각과 관계없이 유지
        return true;

    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;

        Transform reference =
            _forwardReference != null
                ? _forwardReference
                : transform;

        Vector3 forward = reference.forward;
        forward.y = 0f;

        forward.Normalize();

        // 추격 가능 범위
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, _detectionRange);

        // 전방 감지 시야각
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

    #endregion
}
