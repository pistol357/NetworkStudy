using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : NetworkBehaviour
{
    [SerializeField] private float _fireCooldown;
    [SerializeField] private InputActionReference _attackAction;
    [SerializeField] private NetworkObject _projectilePrefab;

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

    }
}
