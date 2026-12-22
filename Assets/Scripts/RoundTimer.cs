using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoundTimer : NetworkBehaviour
{
    [SerializeField] private string _gameSceneName;
    [SerializeField] private string _resultSceneName;
    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private int _roundSeconds;

    private NetworkVariable<int> _remainingSeconds = new(0);
    private Coroutine _countdownRoutine;

    // ------------------------------
    public override void OnNetworkSpawn()
    {
        BindValueEvents();
        InitServerTimer();
        // InitDisplay();
    }
    public override void OnNetworkDespawn()
    {
        StopCountdown();
        UnbindValueEvents();
        UnbindSceneEvents();
    }
    // ------------------------------

    private void InitServerTimer()
    {
        if (!IsServer) return;

        _remainingSeconds.Value = _roundSeconds;
        BindSceneEvents();
    }

    private void BindSceneEvents()
    {
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
    }

    private void UnbindSceneEvents()
    {
        if (!IsServer) return;
        if (NetworkManager.SceneManager == null) return;

        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
    }

    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimeOut)
    {
        if (sceneName != _gameSceneName) return;

        StartCountdown();
    }

    private void StartCountdown()
    {
        if (_countdownRoutine != null) return;

        _countdownRoutine=StartCoroutine(CountdownRoutine());
    }

    private void StopCountdown()
    {
        if (_countdownRoutine == null) return;

        StopCoroutine(_countdownRoutine);
        _countdownRoutine = null;
    }

    private void BindValueEvents()
    {
        _remainingSeconds.OnValueChanged += HandleRemainingSecondsChanged;
    }

    private void UnbindValueEvents()
    {
        _remainingSeconds.OnValueChanged -= HandleRemainingSecondsChanged;
    }

    private void HandleRemainingSecondsChanged(int prev, int curr)
    {
        ShowRemainingSeconds(curr);
    }

    private void ShowRemainingSeconds(int sec)
    {
        _timerText.text = $"Time : {sec}";
    }

    private void InitDisplay()
    {
        ShowRemainingSeconds(_remainingSeconds.Value);
    }

    private IEnumerator CountdownRoutine()
    {
        WaitForSeconds wait = new(1f);
        while (_remainingSeconds.Value > 0)
        {
            yield return wait;
            _remainingSeconds.Value--;
        }

        _countdownRoutine = null;
        LoadResultScene();
    }

    private void LoadResultScene()
    {
        SceneEventProgressStatus status = NetworkManager.SceneManager.LoadScene(_resultSceneName, LoadSceneMode.Single);

        if (status == SceneEventProgressStatus.Started) return;

        Debug.LogWarning($"RoundTimer : 결과 씬 로드 실패 - {status}");
    }
}
