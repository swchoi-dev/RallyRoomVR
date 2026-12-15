using System;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(BoxCollider))]
public class ReceiveController : MonoBehaviour
{
    [SerializeField] private BallController _ball;
    [SerializeField] private RallyController _rallyController;

    [Tooltip("반환된 공이 착지할 플레이어 코트 위치. 높이는 상판 위 공 중심 높이로 둔다")]
    [SerializeField] private Transform _receiveTarget;

    [Tooltip("착지 지점 기준 궤적 최고점 높이. 네트를 넘고, 착지 속도가 Bounce Threshold를 넘어 다시 튀어 오를 만큼 높게 둔다")]
    [SerializeField] private float _returnArcHeight = 0.45f;

    [Tooltip("착지 지점 무작위 허용 반경 (XZ)")]
    [SerializeField] private float _targetRadius = 0.15f;

    private Rigidbody _ballBody;

    public event Action BallReturned;
    
    private void Awake()
    {
        _ballBody = _ball.GetComponent<Rigidbody>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != _ballBody || !_rallyController.TryBeginReceive())
            return;

        ReturnToBall();
    }

    private Vector3 CalculateReturnVelocity(Vector3 start, Vector3 target)
    {
        // 최고점 높이를 정하고 상승·하강 시간을 각각 구해 포물선 초기 속도를 계산한다.
        // 진입 높이가 최고점보다 높으면 수평으로 출발한다.
        var gravity = -Physics.gravity.y;
        var apexY = Mathf.Max(target.y + _returnArcHeight, start.y);
        var riseTime = Mathf.Sqrt(2f * (apexY - start.y) / gravity);
        var fallTime = Mathf.Sqrt(2f * (apexY - target.y) / gravity);
        var flightTime = riseTime + fallTime;

        var horizontal = target - start;
        horizontal.y = 0f;
        var velocity = horizontal / flightTime;
        velocity.y = gravity * riseTime;
        return velocity;
    }

    private void OnDrawGizmos()
    {
        var area = GetComponent<BoxCollider>();
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(area.center, area.size);
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 1f);
        Gizmos.DrawWireCube(area.center, area.size);
        Gizmos.matrix = Matrix4x4.identity;

        if (_receiveTarget == null)
            return;

        var target = _receiveTarget.position;
        Gizmos.DrawWireSphere(target, 0.02f);
        DrawCircle(target, _targetRadius);
        Gizmos.DrawLine(transform.TransformPoint(area.center), target + Vector3.up * _returnArcHeight);
    }

    private static void DrawCircle(Vector3 center, float radius)
    {
        const int segments = 24;
        var previous = center + new Vector3(radius, 0f, 0f);
        for (var i = 1; i <= segments; i++)
        {
            var angle = i * Mathf.PI * 2f / segments;
            var next = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }

    private void ReturnToBall()
    {
        var randomOffset = Random.insideUnitCircle * _targetRadius;
        
        var target = _receiveTarget.position + new Vector3(randomOffset.x, 0f, randomOffset.y);
        
        _ball.Launch(CalculateReturnVelocity(_ball.Position, target));
        
        BallReturned?.Invoke();
    }
}
