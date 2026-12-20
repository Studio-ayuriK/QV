using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NavMeshMovement : MonoBehaviour, IEnemyMovement
{
    private NavMeshAgent _agent;

    [Tooltip("멈추는 거리")]
    [SerializeField] private float _stoppingDistance = 1.5f;
    public bool HasReachedDestination =>
        _agent != null &&
        _agent.isOnNavMesh &&
        !_agent.pathPending &&
        _agent.hasPath &&
        _agent.remainingDistance <= _agent.stoppingDistance;

    private void Awake()
    {
        InitializeAgent();
    }

    private void InitializeAgent()
    {
        if (_agent == null)
            _agent = GetComponent<NavMeshAgent>();

        if (_agent != null)
            _agent.stoppingDistance = _stoppingDistance;
    }
    // Enemy에서 전달받은 이동 속도 적용
    public void Initialize(float moveSpeed)
    {
        InitializeAgent();

        if (_agent == null)
        {
            Debug.LogError($"{name}: NavMeshAgent를 찾을 수 없습니다.", this);
            return;
        }

        _agent.speed = moveSpeed;

        // 이동 방향에 따라 회전하도록 설정
        _agent.updateRotation = true;
    }

    public void SetDestination(Vector3 destination)
    {
        if(!_agent.isOnNavMesh) return;

        _agent.isStopped = false;
        _agent.SetDestination(destination);
    }
    
    public void Resume()
    {
        if (_agent.isOnNavMesh)
            _agent.isStopped = false;
    }

   
    public void Stop()
    {
        if(_agent.isOnNavMesh)
            _agent.isStopped = true;
    }
}
