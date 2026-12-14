using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RallyUIController : MonoBehaviour
{
    private const string StartLabel = "START";
    private const string RestartLabel = "RESTART";

    [SerializeField] private GameManager _gameManager;
    [SerializeField] private RallyController _rallyController;

    [Header("Texts")]
    [SerializeField] private TMP_Text _stateText;
    [SerializeField] private TMP_Text _elapsedTimeText;
    [SerializeField] private TMP_Text _rallyCountText;
    [SerializeField] private TMP_Text _bestRallyText;
    [SerializeField] private TMP_Text _ballSpeedText;
    [SerializeField] private TMP_Text _maxSpeedText;

    [Header("Buttons")]
    [Tooltip("Practice 모드에서는 START, Rally 모드에서는 RESTART로 동작한다")]
    [SerializeField] private Button _startRestartButton;
    [SerializeField] private TMP_Text _startRestartLabel;
    [SerializeField] private Button _mainMenuButton;

    [Tooltip("ElapsedTime·BallSpeed·MaxSpeed 갱신 주기 (초)")]
    [SerializeField] private float _refreshInterval = 0.1f;

    private float _refreshElapsed;
    private int _displayedSeconds = -1;

    private void OnEnable()
    {
        _gameManager.ModeChanged += OnModeChanged;
        _gameManager.BestRallyChanged += OnBestRallyChanged;
        _rallyController.StateChanged += OnRallyStateChanged;
        _rallyController.RallyCountChanged += OnRallyCountChanged;
        _startRestartButton.onClick.AddListener(OnStartRestartClicked);
        _mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    private void Start()
    {
        RefreshAll();
    }

    private void OnDisable()
    {
        _gameManager.ModeChanged -= OnModeChanged;
        _gameManager.BestRallyChanged -= OnBestRallyChanged;
        _rallyController.StateChanged -= OnRallyStateChanged;
        _rallyController.RallyCountChanged -= OnRallyCountChanged;
        _startRestartButton.onClick.RemoveListener(OnStartRestartClicked);
        _mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
    }

    private void Update()
    {
        _refreshElapsed += Time.deltaTime;
        if (_refreshElapsed < _refreshInterval)
            return;

        _refreshElapsed = 0f;
        RefreshPeriodicStats();
    }

    private void OnStartRestartClicked()
    {
        if (_gameManager.Mode == GameMode.Practice)
            _gameManager.StartRally();
        else
            _gameManager.RestartRally();
    }

    private void OnMainMenuClicked()
    {
        _gameManager.ReturnToPractice();
    }

    private void OnModeChanged(GameMode mode)
    {
        RefreshAll();
    }

    private void OnRallyStateChanged(RallyState state)
    {
        RefreshStateText();
    }

    private void OnRallyCountChanged(int count)
    {
        _rallyCountText.SetText("{0}", count);
    }

    private void OnBestRallyChanged(int bestRally)
    {
        _bestRallyText.SetText("{0}", bestRally);
    }

    private void RefreshAll()
    {
        var isRally = _gameManager.Mode == GameMode.Rally;
        _startRestartLabel.text = isRally ? RestartLabel : StartLabel;
        _mainMenuButton.interactable = isRally;

        RefreshStateText();
        OnRallyCountChanged(_rallyController.RallyCount);
        OnBestRallyChanged(_gameManager.BestRally);
        _displayedSeconds = -1;
        RefreshPeriodicStats();
    }

    private void RefreshStateText()
    {
        _stateText.text = GetStateLabel();
    }

    private string GetStateLabel()
    {
        if (_gameManager.Mode == GameMode.Practice)
            return "PRACTICE";

        switch (_rallyController.State)
        {
            case RallyState.Ready:
                return "READY";
            case RallyState.InPlay:
            case RallyState.Returning:
                return "IN PLAY";
            default:
                return "RALLY END";
        }
    }

    private void RefreshPeriodicStats()
    {
        _ballSpeedText.SetText("{0:1}", _gameManager.BallSpeedKmh);
        _maxSpeedText.SetText("{0:1}", _gameManager.MaxSpeedKmh);

        // 경과 시간은 초 단위가 바뀔 때만 갱신한다.
        var seconds = Mathf.FloorToInt(_gameManager.ElapsedTime);
        if (seconds == _displayedSeconds)
            return;

        _displayedSeconds = seconds;
        _elapsedTimeText.SetText("{0:00}:{1:00}", seconds / 60, seconds % 60);
    }
}
