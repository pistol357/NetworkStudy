using Firebase.Auth;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

public class RoomPanel : MonoBehaviour
{
    [SerializeField] private string _nameKey = "name";
    [SerializeField] private string _readyKey = "ready";
    [SerializeField] private string _readyTrue = "true";
    [SerializeField] private string _readyFalse = "false";
    [SerializeField] private int _minPlayers;
    [SerializeField] private int _idLength;
    [SerializeField] private GameObject _roomPanel;
    [SerializeField] private GameStarter _gameStarter;
    [SerializeField] private TextMeshProUGUI _roomNameText;
    [SerializeField] private TextMeshProUGUI _roomCodeText;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _leaveButton;

    [Header("Player List")]
    [SerializeField] private GameObject[] _playerRows;
    [SerializeField] private TextMeshProUGUI[] _playerIdTexts;
    [SerializeField] private Button[] _readyButtons;
    [SerializeField] private TextMeshProUGUI[] _readyTexts;

    private ISession _session;
    private bool _isSaving;
    private bool _isStarting;

    public event Action OnLeft;

    // ------------------------------
    private void OnEnable() => BindButtonEvents();
    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindSessionEvents();
    // ------------------------------

    public void Open(ISession session)
    {
        _session = session;
        _isSaving = false;
        _isStarting = false;
        _roomPanel.SetActive(true);
        BindSessionEvents();
        ShowRoom();
        SaveMyName();
    }

    private void BindButtonEvents()
    {
        _startButton.onClick.AddListener(OnStartButtonClicked);
        _leaveButton.onClick.AddListener(OnLeaveButtonClicked);
        foreach (Button btn in _readyButtons)
        {
            btn.onClick.AddListener(OnReadyButtonClicked);
        }
    }

    private void UnbindButtonEvents()
    {
        _startButton.onClick.RemoveListener(OnStartButtonClicked);
        _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
        foreach (Button btn in _readyButtons)
        {
            btn.onClick.RemoveListener(OnReadyButtonClicked);
        }
    }

    private void BindSessionEvents()
    {
        _session.Changed += HandleSessionChanged;
    }

    private void UnbindSessionEvents()
    {
        if (_session == null) return;

        _session.Changed -= HandleSessionChanged;
    }

    private void HandleSessionChanged()
    {
        if (_session.State != SessionState.Connected)
        {
            CloseRoom();
            return;
        }

        ShowRoom();
    }

    private async void OnStartButtonClicked()
    {
        if (!CanStartGame()) return;

        _isStarting = true;
        ShowRoom();

        try
        {
            await LockSessionAsync();
            _gameStarter.GameStart();
        }
        catch (SessionException e)
        {
            Debug.LogError($"RoomPanel : 방 잠금 실패 - {e.Error} / {e.Message}");

            _isStarting = false;
            if (_session != null) ShowRoom();
        }
    }

    private async void OnReadyButtonClicked()
    {
        _isSaving = true;
        ShowRoom();

        try
        {
            string value = IsReady(_session.CurrentPlayer) ? _readyFalse : _readyTrue;
            PlayerProperty property = new(value, VisibilityPropertyOptions.Member);
            _session.CurrentPlayer.SetProperty(_readyKey, property);

            await _session.SaveCurrentPlayerDataAsync();
        }
        catch (SessionException e)
        {
            Debug.LogError($"RoomPanel : 준비 상태 저장 실패 - {e.Error} / {e.Message}");
        }

        _isSaving = false;

        if (_session != null) ShowRoom();
    }

    private async void OnLeaveButtonClicked()
    {
        try
        {
            await LeaveSessionAsync();

            Debug.Log("RoomPanel : 방에서 나감");

            CloseRoom();
        }
        catch (SessionException e)
        {
            Debug.Log($"RoomPanel : 방 나가기 실패 - {e.Error} / {e.Message}");
        }
    }

    private async Task LeaveSessionAsync()
    {
        if (_session.IsHost)
        {
            await _session.AsHost().DeleteAsync();
            return;
        }

        await _session.LeaveAsync();
    }

    private async Task LockSessionAsync()
    {
        IHostSession host = _session.AsHost();
        host.IsLocked = true;
        await host.SavePropertiesAsync();

        Debug.Log("RoomPanel : 방 잠금");
    }

    private async Task UnlockSessionAsync()
    {
        if (_session == null || !_session.IsHost || !_session.IsLocked) return;

        IHostSession host = _session.AsHost();
        host.IsLocked = false;
        await host.SavePropertiesAsync();

        Debug.Log("RoomPanel : 방 잠금 해제");
    }

    private void ShowRoom()
    {
        _roomNameText.text = _session.Name;
        _roomCodeText.text = _session.Code;
        ShowPlayers();
        ShowStartButton();
    }

    private void ShowPlayers()
    {
        IReadOnlyList<IReadOnlyPlayer> players = _session.Players;

        for (int i = 0; i < _playerRows.Length; i++)
        {
            bool hasPlayer = i < players.Count;
            _playerRows[i].SetActive(hasPlayer);

            if (!hasPlayer) continue;

            SetPlayerRow(i, players[i]);
        }
    }

    private void ShowStartButton()
    {
        _startButton.gameObject.SetActive(_session.IsHost);
        _startButton.interactable = CanStartGame();
    }

    private void CloseRoom()
    {
        if (_session == null) return;

        UnbindSessionEvents();
        _session = null;
        _roomPanel.SetActive(false);
        OnLeft?.Invoke();
    }

    private void SetPlayerRow(int index, IReadOnlyPlayer player)
    {
        string host = player.Id == _session.Host ? "(Host)" : "";
        _playerIdTexts[index].text = $"{ResolvePlayerName(player)}{host}";
        _readyTexts[index].text = IsReady(player) ? "Ready" : "Not Ready";

        bool isMine = player.Id == _session.CurrentPlayer.Id;
        _readyButtons[index].interactable = isMine && !_isSaving && !_isStarting;
    }

    private bool IsReady(IReadOnlyPlayer player)
    {
        if (!player.Properties.TryGetValue(_readyKey, out PlayerProperty property)) return false;

        return property.Value == _readyTrue;
    }

    private bool CanStartGame()
    {
        if (!_session.IsHost || _isStarting || _isSaving) return false;

        return AreAllPlayersReady();
    }

    private bool AreAllPlayersReady()
    {
        IReadOnlyList<IReadOnlyPlayer> players = _session.Players;
        if (players.Count < _minPlayers) return false;

        foreach (IReadOnlyPlayer player in players)
        {
            if (!IsReady(player)) return false;
        }

        return true;
    }

    private async void SaveMyName()
    {
        _isSaving = true;
        ShowRoom();

        try
        {
            PlayerProperty nameProperty = new(ResolveMyName(), VisibilityPropertyOptions.Member);
            PlayerProperty readyProperty = new(_readyFalse, VisibilityPropertyOptions.Member);
            _session.CurrentPlayer.SetProperty(_nameKey, nameProperty);
            _session.CurrentPlayer.SetProperty(_readyKey, readyProperty);
            await _session.SaveCurrentPlayerDataAsync();

            Debug.Log($"RoomPanel : 이름 저장 - {nameProperty.Value}");

            await UnlockSessionAsync();
        }
        catch (SessionException e)
        {
            Debug.LogError($"RoomPanel : 이름 저장 실패 - {e.Error} / {e.Message}");
        }

        _isSaving = false;
        if (_session != null) ShowRoom();
    }

    private string ResolveMyName()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        return user == null ? "" : user.DisplayName;
    }

    private string ResolvePlayerName(IReadOnlyPlayer player)
    {
        string shortId = player.Id.Substring(0, _idLength);
        if (!player.Properties.TryGetValue(_nameKey, out PlayerProperty property))
        {
            return shortId;
        }

        return string.IsNullOrEmpty(property.Value) ? shortId : property.Value;
    }
}
