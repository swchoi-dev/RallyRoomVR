using System;
using UnityEngine;

public enum GameMode
{
    Practice,
    Rally
}

public class GameManager : MonoBehaviour
{
    [SerializeField] private RallyController _rallyController;

    public event Action<GameMode> ModeChanged;
    public event Action<int> BestRallyChanged;

    public GameMode Mode { get; private set; } = GameMode.Practice;
    public float ElapsedTime { get; private set; }
    public int BestRally { get; private set; }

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
        if (Mode == GameMode.Rally)
            ElapsedTime += Time.deltaTime;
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
        BestRally = 0;
        BestRallyChanged?.Invoke(BestRally);
    }

    private void SetMode(GameMode mode)
    {
        Mode = mode;
        ModeChanged?.Invoke(mode);
    }
}
