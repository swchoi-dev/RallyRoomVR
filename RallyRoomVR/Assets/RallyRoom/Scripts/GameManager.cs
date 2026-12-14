using System;
using UnityEngine;

public enum GameMode
{
    Practice,
    Rally
}

public class GameManager : MonoBehaviour
{
    private const float MetersPerSecondToKmh = 3.6f;

    [SerializeField] private RallyController _rallyController;
    [SerializeField] private BallController _ball;

    public event Action<GameMode> ModeChanged;
    public event Action<int> BestRallyChanged;

    public GameMode Mode { get; private set; } = GameMode.Practice;
    public float ElapsedTime { get; private set; }
    public int BestRally { get; private set; }
    public float MaxSpeedKmh { get; private set; }

    // 손에 든 동안은 Kinematic 추적 속도이므로 공의 비행 속도로 보지 않는다.
    public float BallSpeedKmh => _ball.IsHeld ? 0f : _ball.Velocity.magnitude * MetersPerSecondToKmh;

    public void StartRally()
    {
        ResetSession();
        SetMode(GameMode.Rally);
        _rallyController.BeginRallySession();
    }

    public void RestartRally()
    {
        StartRally();
    }

    public void ReturnToPractice()
    {
        ResetSession();
        SetMode(GameMode.Practice);
        _rallyController.EndRallySession();
    }

    private void OnEnable()
    {
        _rallyController.RallyEnded += OnRallyEnded;
    }

    private void OnDisable()
    {
        _rallyController.RallyEnded -= OnRallyEnded;
    }

    private void Update()
    {
        if (Mode != GameMode.Rally)
            return;

        ElapsedTime += Time.deltaTime;
        UpdateMaxSpeed();
    }

    private void UpdateMaxSpeed()
    {
        // 초기화·대기 중의 속도는 플레이 중 속도가 아니므로 비행 중(InPlay·Returning)에만 기록한다.
        var state = _rallyController.State;
        if (state != RallyState.InPlay && state != RallyState.Returning)
            return;

        MaxSpeedKmh = Mathf.Max(MaxSpeedKmh, BallSpeedKmh);
    }

    private void OnRallyEnded(int rallyCount)
    {
        if (rallyCount <= BestRally)
            return;

        BestRally = rallyCount;
        BestRallyChanged?.Invoke(BestRally);
    }

    private void ResetSession()
    {
        ElapsedTime = 0f;
        MaxSpeedKmh = 0f;
        BestRally = 0;
        BestRallyChanged?.Invoke(BestRally);
    }

    private void SetMode(GameMode mode)
    {
        Mode = mode;
        ModeChanged?.Invoke(mode);
    }
}
