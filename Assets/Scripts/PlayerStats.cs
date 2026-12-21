using TMPro;
using Unity.Netcode;
using UnityEngine;

public class PlayerStats : NetworkBehaviour
{
    [SerializeField] private TextMeshProUGUI _scoreText;

    private NetworkVariable<int> _score = new(0);

    public int Score => _score.Value;

    // ------------------------------
    public override void OnNetworkSpawn()
    {
        BindHealthChanged();
        InitDisplay();
    }

    public override void OnNetworkDespawn()
    {
        UnbindHealthChanged();   
    }
    // ------------------------------

    public void TakeDamage(int damage)
    {
        Debug.Log($"{OwnerClientId} : TakeDamage {damage}");
    }

    public void AddScore(int amount)
    {
        if (!IsServer) return;

        _score.Value += amount;
    }

    private void BindHealthChanged()
    {
        _score.OnValueChanged += HandleScoreChanged;
    }

    private void UnbindHealthChanged()
    {
        _score.OnValueChanged -= HandleScoreChanged;
    }

    private void HandleScoreChanged(int previous, int current)
    {
        ShowScore(current);
    }

    private void InitDisplay()
    {
        ShowScore(Score);
    }

    private void ShowScore(int score)
    {
        _scoreText.text = $"{score}";
    }
}
