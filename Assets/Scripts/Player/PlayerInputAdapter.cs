using UnityEngine;

namespace CruzaYAprende
{
    public sealed class PlayerInputAdapter : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private GridMovement _movement;
        [SerializeField] private UnityEngine.InputSystem.InputActionReference _move;
        [SerializeField] private bool _repeatHeldInput;

        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _moveAction;
        private Vector2Int _heldDirection;
        private bool _inputEnabled = true;

        public bool InputEnabled => _inputEnabled;

        private void Awake()
        {
            _map = _move.action.actionMap.Clone();
            _moveAction = _map.FindAction(_move.action.name, true);
        }

        private void OnEnable()
        {
            _moveAction.performed += OnMove;
            _moveAction.canceled += OnMove;
            _movement.OnMoved += OnMoved;
            if (_inputEnabled) _moveAction.Enable();
        }

        private void OnDisable()
        {
            _moveAction.performed -= OnMove;
            _moveAction.canceled -= OnMove;
            _movement.OnMoved -= OnMoved;
            _moveAction.Disable();
            _heldDirection = Vector2Int.zero;
        }

        private void OnDestroy()
        {
            _map?.Dispose();
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            _heldDirection = Vector2Int.zero;
            if (!isActiveAndEnabled) return;
            if (enabled) _moveAction.Enable();
            else _moveAction.Disable();
        }

        private void OnMove(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            _heldDirection = GridMovement.CardinalDirection(context.ReadValue<Vector2>());
            if (_inputEnabled && _heldDirection != Vector2Int.zero)
                _movement.TryMove(_heldDirection);
        }

        private void OnMoved(Vector2Int cell)
        {
            if (_repeatHeldInput && _inputEnabled && _heldDirection != Vector2Int.zero)
                _movement.TryMove(_heldDirection);
        }
    }
}
