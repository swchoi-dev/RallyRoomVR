using System;
using UnityEngine;

public enum RallyState
{
    Ready,
    InPlay,
    Returning,
    BallLost,
    Resetting
}

public class RallyController : MonoBehaviour
{
    private const float IdleSpeedThreshold = 0.05f;

    [SerializeField] private BallController _ball;
    [SerializeField] private Collider _floorCollider;

    [Header("Rally Judgement")]
    [SerializeField] private Collider _tableCollider;
    [SerializeField] private Rigidbody _racketBody;
    [Tooltip("상대방 코트 영역. 상판 충돌 지점의 XZ가 이 Collider 범위 안이면 상대 코트 바운스로 판정한다")]
    [SerializeField] private Collider _awayArea;

    [Header("Reset")]
    [Tooltip("바닥 충돌 후 공을 초기 위치로 되돌리기까지의 대기 시간")]
    [SerializeField] private float _resetDelaySeconds = 1f;

    [Tooltip("플레이 중 공이 이 시간 이상 멈춰 있으면 초기화한다 (가구 위 정지 등)")]
    [SerializeField] private float _idleResetSeconds = 3f;

    [Tooltip("공이 벗어나면 즉시 초기화하는 플레이 가능 영역 (월드 좌표)")]
    [SerializeField] private Bounds _playArea = new Bounds(new Vector3(0f, 1.75f, 0f), new Vector3(6.2f, 4f, 8.2f));

    private float _stateElapsed;
    private float _idleElapsed;

    // 마지막 라켓 타격 이후 아직 상대 코트 바운스가 집계되지 않았는지 여부.
    // 타격 1회당 유효 바운스는 최대 1회만 집계한다.
    private bool _hasUncountedHit;

    // 유효한 상대 코트 바운스 이후 자동 리시브를 기다리는지 여부. 리시브 1회 후 해제한다.
    private bool _isAwaitingReceive;

    public event Action<RallyState> StateChanged;
    public event Action<int> RallyCountChanged;
    public event Action<int> RallyEnded;

    public RallyState State { get; private set; } = RallyState.Ready;
    public bool IsCountingRally { get; private set; }
    public int RallyCount { get; private set; }

    public void BeginRallySession()
    {
        IsCountingRally = true;
        ResetBall();
    }

    public void EndRallySession()
    {
        IsCountingRally = false;
        ResetBall();
    }

    public bool TryBeginReceive()
    {
        if (!IsCountingRally || State != RallyState.InPlay || !_isAwaitingReceive || _ball.IsHeld)
            return false;

        // 상대방 방향으로 진행 중인 공만 받아친다.
        var awayDirection = _awayArea.bounds.center - _tableCollider.bounds.center;
        if (Vector3.Dot(_ball.Velocity, awayDirection) <= 0f)
            return false;

        _isAwaitingReceive = false;
        SetState(RallyState.Returning);
        return true;
    }

    public void ResetBall()
    {
        SetState(RallyState.Resetting);
        _hasUncountedHit = false;
        _isAwaitingReceive = false;
        SetRallyCount(0);
        _ball.ResetToSpawn();
        SetState(RallyState.Ready);
    }

    private void OnEnable()
    {
        BindBallEvents();
    }

    private void Start()
    {
        ResetBall();
    }

    private void OnDisable()
    {
        UnBindBallEvents();
    }

    private void Update()
    {
        _stateElapsed += Time.deltaTime;

        switch (State)
        {
            case RallyState.Ready:
            case RallyState.InPlay:
            case RallyState.Returning:
                CheckAbnormalBall();
                break;
            case RallyState.BallLost:
                if (_stateElapsed >= _resetDelaySeconds)
                    ResetBall();
                break;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(_playArea.center, _playArea.size);
    }

    private void BindBallEvents()
    {
        _ball.Released += OnBallReleased;
        _ball.Collided += OnBallCollided;
    }

    private void UnBindBallEvents()
    {
        _ball.Released -= OnBallReleased;
        _ball.Collided -= OnBallCollided;
    }

    private void OnBallReleased()
    {
        if (State == RallyState.Ready)
            SetState(RallyState.InPlay);
    }

    private void OnBallCollided(Collision collision)
    {
        if (State == RallyState.Resetting || State == RallyState.BallLost || _ball.IsHeld)
            return;

        if (collision.collider == _floorCollider)
        {
            LoseBall();
            return;
        }

        if (collision.rigidbody != null && collision.rigidbody == _racketBody)
        {
            _hasUncountedHit = true;
            _isAwaitingReceive = false;

            // 손으로 놓지 않고 라켓으로 바로 쳐낸 경우, 리시브된 공을 다시 친 경우 플레이를 이어간다.
            if (State != RallyState.InPlay)
                SetState(RallyState.InPlay);

            return;
        }

        if (collision.collider == _tableCollider)
            OnTableBounce(collision.GetContact(0).point);
    }

    private void OnTableBounce(Vector3 contactPoint)
    {
        if (!IsCountingRally || !_hasUncountedHit || !IsInsideAwayArea(contactPoint))
            return;

        _hasUncountedHit = false;
        _isAwaitingReceive = true;
        SetRallyCount(RallyCount + 1);
    }

    private bool IsInsideAwayArea(Vector3 point)
    {
        // 상판 충돌 지점은 Trigger 두께 밖일 수 있으므로 높이를 제외하고 XZ 범위만 비교한다.
        var bounds = _awayArea.bounds;
        return point.x >= bounds.min.x && point.x <= bounds.max.x
            && point.z >= bounds.min.z && point.z <= bounds.max.z;
    }

    private void CheckAbnormalBall()
    {
        if (_ball.IsHeld)
        {
            _idleElapsed = 0f;
            return;
        }

        if (!_playArea.Contains(_ball.Position))
        {
            LoseBall();
            return;
        }

        // Ready 상태에서는 초기 위치에 정지해 있는 것이 정상이므로 정지 판정을 하지 않는다.
        if (State == RallyState.Ready)
            return;

        _idleElapsed = _ball.Velocity.sqrMagnitude < IdleSpeedThreshold * IdleSpeedThreshold
            ? _idleElapsed + Time.deltaTime
            : 0f;

        if (_idleElapsed >= _idleResetSeconds)
            LoseBall();
    }

    private void LoseBall()
    {
        SetState(RallyState.BallLost);

        if (IsCountingRally)
            RallyEnded?.Invoke(RallyCount);
    }

    private void SetRallyCount(int count)
    {
        if (RallyCount == count)
            return;

        RallyCount = count;
        RallyCountChanged?.Invoke(count);
    }

    private void SetState(RallyState state)
    {
        State = state;
        _stateElapsed = 0f;
        _idleElapsed = 0f;
        StateChanged?.Invoke(state);
    }
}
