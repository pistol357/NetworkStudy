using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

public class SessionUI : MonoBehaviour
{
    [SerializeField] private int _maxPlayerCount;
    [SerializeField] private int _listSize;
    [SerializeField] private GameObject _sessionPanel;
    [SerializeField] private RoomPanel _roomPanel;
    [SerializeField] private TMP_InputField _roomNameInput;
    [SerializeField] private TMP_InputField _joinCodeInput;
    [SerializeField] private Button _createButton;
    [SerializeField] private Button _refreshButton;
    [SerializeField] private Button _joinButton;
    [SerializeField] private Button[] _sessionButtons;
    // [SerializeField] private TextMeshProUGUI _roomCodeText;

    private TextMeshProUGUI[] _sessionButtonTexts;
    private ISession _session;

    // ------------------------------
    private void Awake() => CacheComponents();
    private void OnEnable()
    {
        BindButtonEvents();
        BindRoomPanelEvents();
    }
    private void Start()
    {
        BindNetworkEvents();
        RestoreRoom();
    }
    private void OnDisable()
    {
        UnbindButtonEvents();
        UnbindRoomPanelEvents();
    }
    private void OnDestroy() => UnbindNetworkEvents();
    // ------------------------------

    private void BindButtonEvents()
    {
        _createButton.onClick.AddListener(OnCreateButtonClicked);
        _refreshButton.onClick.AddListener(OnRefreshButtonClicked);
        _joinButton.onClick.AddListener(OnJoinButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _createButton.onClick.RemoveListener(OnCreateButtonClicked);
        _refreshButton.onClick.RemoveListener(OnRefreshButtonClicked);
        _joinButton.onClick.RemoveListener(OnJoinButtonClicked);

        foreach (Button b in _sessionButtons)
        {
            b.onClick.RemoveAllListeners();
        }
    }

    private void BindRoomPanelEvents()
    {
        _roomPanel.OnLeft += HandleRoomLeft;
    }

    private void UnbindRoomPanelEvents()
    {
        _roomPanel.OnLeft -= HandleRoomLeft;
    }

    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnConnectionEvent += HandleConnectionEvent;
    }

    private void UnbindNetworkEvents()
    {
        if (NetworkManager.Singleton == null) return;

        NetworkManager.Singleton.OnConnectionEvent -= HandleConnectionEvent;
    }

    private async void OnCreateButtonClicked()
    {
        if (!TryReadRoomName(out string roomName)) return;

        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            _session = await CreateSessionAsync(roomName);
            ShowRoomPanel();
            HideSessionPanel();
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");

            SetButtonsInteractable(true);
        }
        catch (SessionException e)
        {
            Debug.LogError($"SessionUI : 방 생성 실패 - {e.Error} / {e.Message}");

            SetButtonsInteractable(true);
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");

            SetButtonsInteractable(true);
        }
    }

    private async void OnRefreshButtonClicked()
    {
        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            IList<ISessionInfo> sessions = await QuerySessionAsync();
            ShowSessionList(sessions);

           //  Debug.Log($"SessionUI : 방 목록 - {sessions.Count}개");
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");
        }
        catch (SessionException e)
        {
            Debug.LogError($"SessionUI : 방 목록 조회 실패 - {e.Error} / {e.Message}");
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");
        }

        SetButtonsInteractable(true);
    }

    private async void OnJoinButtonClicked()
    {
        if (!TryReadRoomCode(out string roomCode)) return;

        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(roomCode);
            ShowRoomPanel();
            HideSessionPanel();
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");

            SetButtonsInteractable(true);
        }
        catch (SessionException e)
        {
            Debug.LogError($"SessionUI : 방 참가 실패 - {e.Error} / {e.Message}");

            SetButtonsInteractable(true);
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");

            SetButtonsInteractable(true);
        }
    }

    private async Task<ISession> CreateSessionAsync(string roomName)
    {
        SessionOptions options = new();
        options.Name = roomName;
        options.MaxPlayers = _maxPlayerCount;

        IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options.WithRelayNetwork());

        return session;
    }

    private async Task<IList<ISessionInfo>> QuerySessionAsync()
    {
        QuerySessionsOptions options = new();
        options.Count = _listSize;
        FilterOption filter = new(FilterField.IsLocked, "false", FilterOperation.Equal);
        options.FilterOptions.Add(filter);

        QuerySessionsResults results = await MultiplayerService.Instance.QuerySessionsAsync(options);

        return results.Sessions;
    }

    private void HandleConnectionEvent(NetworkManager networkManager, ConnectionEventData eventData)
    {
        Debug.Log($"SessionUI : {eventData.EventType}, 클라이언트 {eventData.ClientId}");
    }

    private bool TryReadRoomName(out string roomName)
    {
        roomName = _roomNameInput.text.Trim();

        if (!string.IsNullOrEmpty(roomName)) return true;

        Debug.LogWarning($"SessionUI : 방 이름을 입력하세요");
        return false;
    }

    private bool TryReadRoomCode(out string roomCode)
    {
        roomCode = _joinCodeInput.text.Trim();

        if (!string.IsNullOrEmpty(roomCode)) return true;

        Debug.LogWarning($"SessionUI : 방 코드를 입력하세요");
        return false;
    }

    private void ShowSessionList(IList<ISessionInfo> sessions)
    {
        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            bool hasSession = i < sessions.Count;
            _sessionButtons[i].gameObject.SetActive(hasSession);

            if (!hasSession) continue;

            SetSessionButton(i, sessions[i]);
        }
    }

    private void SetSessionButton(int index, ISessionInfo info)
    {
        int playerCount = info.MaxPlayers - info.AvailableSlots;
        _sessionButtonTexts[index].text = $"{info.Name} - ({playerCount}/{info.MaxPlayers})";

        string sessionId = info.Id;
        _sessionButtons[index].onClick.RemoveAllListeners();
        _sessionButtons[index].onClick.AddListener(() => OnSessionButtonClicked(sessionId));
    }

    private async void OnSessionButtonClicked(string sessionId)
    {
        SetButtonsInteractable(false);

        try
        {
            _session = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId);
            ShowRoomPanel();
            HideSessionPanel();
        }
        catch (SessionException e)
        {
            Debug.Log($"SessionUI : 방 참가 실패 - {e.Error} / {e.Message}");

            SetButtonsInteractable(true);
        }
    }

    private async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

            Debug.Log($"SessionUI : 로그인 완료, PlayerId {AuthenticationService.Instance.PlayerId}");
        }
    }

    private void SetButtonsInteractable(bool isInteractable)
    {
        _createButton.interactable = isInteractable;
        _refreshButton.interactable = isInteractable;
        _joinButton.interactable = isInteractable;

        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            _sessionButtons[i].interactable = isInteractable;
        }
    }

    private void CacheComponents()
    {
        _sessionButtonTexts = new TextMeshProUGUI[_sessionButtons.Length];

        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            _sessionButtonTexts[i] = _sessionButtons[i].GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    private void HideSessionPanel()
    {
        SetButtonsInteractable(true);
        _sessionPanel.SetActive(false);
    }

    private void ShowRoomPanel()
    {
        // _roomCodeText.text = $"Room Code : {_session.Code}";

        _roomPanel.Open(_session);
    }

    private void HandleRoomLeft()
    {
        _session = null;
        _sessionPanel.SetActive(true);
    }

    private void RestoreRoom()
    {
        if (!NetworkManager.Singleton.IsListening) return;

        _session = MultiplayerService.Instance.Sessions.Values.FirstOrDefault();
        if (_session == null) return;

        HideSessionPanel();
        ShowRoomPanel();
    }
}
