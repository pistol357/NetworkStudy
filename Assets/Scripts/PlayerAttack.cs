using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : NetworkBehaviour
{
    [SerializeField] private float _fireCooldown;
    [SerializeField] private InputActionReference _attackAction;
    [SerializeField] private NetworkObject _projectilePrefab;
    [SerializeField] private Transform _muzzleTransform;

    private float _nextFireTime;

    // ------------------------------
    public override void OnNetworkSpawn() => InitOwnerAttack();
    public override void OnNetworkDespawn() => ReleaseOwnerAttack();
    // ------------------------------

    private void InitOwnerAttack()
    {
        if (!IsOwner) return;

        ActivateInputActions();
        BindInputEvents();
    }

    private void ReleaseOwnerAttack()
    {
        if (!IsOwner) return;

        UnbindInputEvents();
        DeactivateInputActions();
    }

    private void ActivateInputActions()
    {
        _attackAction.action.Enable();
    }

    private void DeactivateInputActions()
    {
        _attackAction.action.Disable();
    }

    private void BindInputEvents()
    {
        _attackAction.action.performed += HandleAttack;
    }

    private void UnbindInputEvents()
    {
        _attackAction.action.performed -= HandleAttack;
    }

    private void HandleAttack(InputAction.CallbackContext ctx)
    {
        FireRPC(_muzzleTransform.forward);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void FireRPC(Vector3 direction)
    {
        if (!TryUseCooldown()) return;

        SpawnProjectile(direction);
    }

    private void SpawnProjectile(Vector3 direction)
    {
        // NetworkObject projectile = Instantiate(_projectilePrefab, direction, Quaternion.identity);
        // projectile.Spawn();

        NetworkObject projectile = _projectilePrefab.InstantiateAndSpawn(
            NetworkManager,
            NetworkManager.ServerClientId,
            false,
            false,
            false,
            _muzzleTransform.position,
            Quaternion.LookRotation(direction)
        );

        projectile.GetComponent<Projectile>().Init(OwnerClientId);
    }

    private bool TryUseCooldown()
    {
        if (Time.time < _nextFireTime) return false;

        _nextFireTime = Time.time + _fireCooldown;

        return true;
    }
}
