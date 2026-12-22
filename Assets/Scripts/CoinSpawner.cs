using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class CoinSpawner : NetworkBehaviour
{
    [SerializeField] private float _spawnAreaSize;
    [SerializeField] private Vector3 _gizmoOffset;
    [SerializeField] private NetworkObject _coinPrefab;
    [SerializeField] private float _spawnInterval;

    private Coroutine _spawnCoroutine;
    private WaitForSeconds _wait;

    // ------------------------------
    public override void OnNetworkSpawn() => StartSpawning();
    public override void OnNetworkDespawn() => StopSpawning();
    // ------------------------------

    private void StartSpawning()
    {
        if (!IsServer) return;
        if (_spawnCoroutine != null) return;

        _spawnCoroutine = StartCoroutine(SpawnCoroutine());
    }

    private void StopSpawning()
    {
        if (_spawnCoroutine == null) return;

        StopCoroutine(_spawnCoroutine);
        _spawnCoroutine = null;
    }

    private IEnumerator SpawnCoroutine()
    {
        _wait = new WaitForSeconds(_spawnInterval);

        while (true)
        {
            yield return _wait;

            SpawnCoin();
        }
    }

    private void SpawnCoin()
    {
        float half = _spawnAreaSize / 2;
        float x = Random.Range(-half, half);
        float z = Random.Range(-half, half);
        Vector3 position = new Vector3(x, 0f, z);

        _coinPrefab.InstantiateAndSpawn(
            NetworkManager.Singleton,
            NetworkManager.ServerClientId,
            true,
            false,
            false,
            position,
            Quaternion.identity
        );
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.orange;
        Vector3 center = transform.position + _gizmoOffset;
        Gizmos.DrawWireCube(center, new Vector3(_spawnAreaSize, 0.1f, _spawnAreaSize));
    }
}
