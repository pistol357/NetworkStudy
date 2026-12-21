using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed;
    [SerializeField] private float _lifetime;
    [SerializeField] private int _damage;

    private ulong _shooterClientId;

    // ------------------------------
    private void OnTriggerEnter(Collider other) => TryHit(other);
    public override void OnNetworkSpawn() => StartLifetime();
    public void Update() => MoveForward();
    // ------------------------------

    public void Init(ulong shooterId)
    {
        _shooterClientId = shooterId;
    }

    private void TryHit(Collider other)
    {
        if (!IsServer || !IsSpawned) return;
        if (other.isTrigger) return;

        if (other.TryGetComponent(out PlayerStats stats))
        {
            if (stats.OwnerClientId == _shooterClientId) return;

            stats.TakeDamage(_damage);

            Debug.Log($"{_shooterClientId} 공격-> {stats.OwnerClientId}");
            other.GetComponent<PlayerHitEffect>().PlayEffectRpc();
        }

        NetworkObject.Despawn();
    }

    private void MoveForward()
    {
        if (!IsServer) return;

        transform.position += transform.forward * _speed * Time.deltaTime;
    } 

    private void StartLifetime()
    {
        if (!IsServer) return;

        StartCoroutine(DespawnAfterLifetime());
    }

    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifetime);

        if (!IsSpawned) yield break;

        NetworkObject.Despawn();
    }
}
