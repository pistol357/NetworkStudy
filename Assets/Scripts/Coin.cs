using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Coin : NetworkBehaviour
{
    [SerializeField] private float _lifeTime;

    // ------------------------------
    private void OnTriggerEnter(Collider other) => TryCollect(other);
    public override void OnNetworkSpawn() => StartLifetime();
    // ------------------------------

    private void TryCollect(Collider other)
    {
        if (!IsServer || !IsSpawned || !other.TryGetComponent(out PlayerStats stat)) return;

        stat.AddScore(1);
        NetworkObject.Despawn();
    }

    private void StartLifetime()
    {
        if (!IsServer) return;

        StartCoroutine(DespawnAfterLifetime());
    }

    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifeTime);

        NetworkObject.Despawn();
    }

    /*
    // 기존
    // ------------------------------
    private void Start()
    {
        StartCoroutine(DespawnAfterLifetime());
    }
    // ------------------------------

    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifeTime);

        Destroy(gameObject);
    }
    */
}
