using System;
using UnityEngine;

public enum RallyState
{
    Ready,
    InPlay,
    BallLost,
    Resetting
}

public class RallyController : MonoBehaviour
{
    private const float IdleSpeedThreshold = 0.05f;

    [SerializeField] private BallController _ball;
    [SerializeField] private Collider _floorCollider;

    [Tooltip("바닥 충돌 후 공을 초기 위치로 되돌리기까지의 대기 시간")]
    [SerializeField] private float _resetDelaySeconds = 1f;

    [Tooltip("플레이 중 공이 이 시간 이상 멈춰 있으면 초기화한다 (가구 위 정지 등)")]
    [SerializeField] private float _idleResetSeconds = 3f;

    [Tooltip("공이 벗어나면 즉시 초기화하는 플레이 가능 영역 (월드 좌표)")]
    [SerializeField] private Bounds _playArea = new Bounds(new Vector3(0f, 1.75f, 0f), new Vector3(6.2f, 4f, 8.2f));

    private float _stateElapsed;
    private float _idleElapsed;

    public event Action<RallyState> StateChanged;

    public RallyState State { get; private set; } = RallyState.Ready;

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

    public void ResetBall()
    {
        SetState(RallyState.Resetting);
        _ball.ResetToSpawn();
        SetState(RallyState.Ready);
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
        if (State == RallyState.Resetting || _ball.IsHeld)
            return;

        if (collision.collider == _floorCollider)
        {
            if (State != RallyState.BallLost)
                SetState(RallyState.BallLost);

            return;
        }

        // 손으로 놓지 않고 라켓 등으로 바로 쳐낸 경우에도 플레이를 시작한다.
        if (State == RallyState.Ready && collision.rigidbody != null)
            SetState(RallyState.InPlay);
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
            SetState(RallyState.BallLost);
            return;
        }

        // Ready 상태에서는 초기 위치에 정지해 있는 것이 정상이므로 정지 판정을 하지 않는다.
        if (State != RallyState.InPlay)
            return;

        _idleElapsed = _ball.Velocity.sqrMagnitude < IdleSpeedThreshold * IdleSpeedThreshold
            ? _idleElapsed + Time.deltaTime
            : 0f;

        if (_idleElapsed >= _idleResetSeconds)
            SetState(RallyState.BallLost);
    }

    private void SetState(RallyState state)
    {
        State = state;
        _stateElapsed = 0f;
        _idleElapsed = 0f;
        StateChanged?.Invoke(state);
    }
}
