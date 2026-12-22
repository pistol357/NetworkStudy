using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerRespawn : NetworkBehaviour
{
    private PlayerStats _stats;
    private NetworkTransform _networkTransform;
    private Vector3 _spawnPosition;

    // ------------------------------
    private void Awake() => CacheComponents();
    public override void OnNetworkSpawn() => BindStatEvents();
    public override void OnNetworkDespawn() => UnbindStatEvents();
    // ------------------------------

    public void SetSpawnPosition(Vector3 spawnPosition)
    {
        _spawnPosition = spawnPosition;
    }

    private void BindStatEvents()
    {
        if (!IsServer) return;

        _stats.OnDied += HandleDied;
    }

    private void UnbindStatEvents()
    {
        if (!IsServer) return;

        _stats.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        Respawn();
    }

    private void Respawn()
    {
        _stats.ResetHealth();
        TeleportRpc(_spawnPosition);
    }

    [Rpc(SendTo.Owner)]
    private void TeleportRpc(Vector3 position)
    {
        _networkTransform.Teleport(position, Quaternion.identity, transform.localScale);
    }

    private void CacheComponents()
    {
        _stats = GetComponent<PlayerStats>();
        _networkTransform = GetComponent<NetworkTransform>();
    }
}
