using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class PlayerStats : NetworkBehaviour
{
    [SerializeField] private int _defaultHealth;
    [SerializeField] private TextMeshProUGUI _scoreText;
    [SerializeField] private TextMeshProUGUI _healthText;

    private NetworkVariable<int> _score = new();
    private NetworkVariable<int> _health = new();

    public event Action OnDied;
    public int Score => _score.Value;
    public int Health => _health.Value;

    // ------------------------------
    public override void OnNetworkSpawn()
    {
        BindValueChanged();
        InitStats();
        InitDisplay();
    }

    public override void OnNetworkDespawn()
    {
        UnbindValueChanged();   
    }
    // ------------------------------

    private void InitStats()
    {
        if (!IsServer) return;

        ResetScore();
        ResetHealth();
    }

    private void ResetScore()
    {
        _score.Value = 0;
    }

    public void ResetHealth()
    {
        _health.Value = _defaultHealth;
    }

    public void TakeDamage(int damage)
    {
        if (!IsServer) return;

        _health.Value = Mathf.Clamp(_health.Value - damage, 0, _defaultHealth);

        if (_health.Value > 0) return;

        OnDied?.Invoke();
    }

    public void AddScore(int amount)
    {
        if (!IsServer) return;

        _score.Value += amount;
    }

    private void BindValueChanged()
    {
        _score.OnValueChanged += HandleScoreChanged;
        _health.OnValueChanged += HandleHealthChanged;
    }

    private void UnbindValueChanged()
    {
        _score.OnValueChanged -= HandleScoreChanged;
        _health.OnValueChanged -= HandleHealthChanged;
    }

    private void HandleScoreChanged(int previous, int current)
    {
        ShowScore(current);
    }

    private void HandleHealthChanged(int previous, int current)
    {
        ShowHealth(current);
    }

    private void InitDisplay()
    {
        ShowScore(Score);
        ShowHealth(Health);
    }

    private void ShowScore(int score)
    {
        _scoreText.text = $"{score}";
    }

    private void ShowHealth(int health)
    {
        _healthText.text = $"{health}";
    }
}
