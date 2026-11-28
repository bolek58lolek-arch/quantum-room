using System;
using UnityEngine;

namespace QuantumRoom.Player
{
    /// <summary>
    /// Promień ze środka kamery wykrywa obiekty <see cref="IInteractable"/> w zasięgu ręki.
    /// Klawisz interakcji wywołuje Interact() na wskazanym obiekcie.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float range = 2.5f;
        [SerializeField] private LayerMask layerMask = ~0;

        private bool _interactionEnabled = true;

        public IInteractable Current { get; private set; }
        public event Action<IInteractable> FocusChanged;

        public bool InteractionEnabled
        {
            get => _interactionEnabled;
            set
            {
                _interactionEnabled = value;
                if (!value) SetCurrent(null);
            }
        }

        private void Awake()
        {
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            if (!_interactionEnabled) return;

            SetCurrent(FindTarget());

            if (Current != null && input.InteractPressed)
                Current.Interact(this);
        }

        private IInteractable FindTarget()
        {
            Transform cam = viewCamera.transform;
            if (!Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, range, layerMask, QueryTriggerInteraction.Ignore))
                return null;

            var target = hit.collider.GetComponentInParent<IInteractable>();
            return target != null && target.CanInteract ? target : null;
        }

        private void SetCurrent(IInteractable target)
        {
            if (ReferenceEquals(Current, target)) return;
            Current = target;
            FocusChanged?.Invoke(target);
        }
    }
}
