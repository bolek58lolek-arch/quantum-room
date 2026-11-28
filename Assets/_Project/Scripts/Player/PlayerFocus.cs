using System;
using System.Collections;
using UnityEngine;

namespace QuantumRoom.Player
{
    /// <summary>
    /// Tryb skupienia: kamera płynnie podjeżdża do punktu widoku (np. przed monitor),
    /// ruch i interakcja są wyłączone, kursor jest odblokowany. Wyjście: Esc / Tab.
    /// Steruje wyłącznie obiektem kamery – pivot i obrót gracza zostają nietknięte.
    /// </summary>
    public sealed class PlayerFocus : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float transitionTime = 0.6f;

        private Action _onExit;
        private Coroutine _transition;

        public bool IsFocused { get; private set; }
        public bool IsTransitioning => _transition != null;

        /// <summary>true = wejście w tryb skupienia, false = powrót do eksploracji.</summary>
        public event Action<bool> FocusStateChanged;

        private void Awake()
        {
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (controller == null) controller = GetComponent<FirstPersonController>();
            if (interactor == null) interactor = GetComponent<PlayerInteractor>();
        }

        private void Start() => SetCursorFree(false);

        private void Update()
        {
            if (IsFocused && !IsTransitioning && input.BackPressed)
                Exit();

            // W edytorze Esc zwalnia kursor – kliknięcie w okno gry blokuje go ponownie.
            if (!IsFocused && !GameState.IsPaused && controller.ControlsEnabled
                && Cursor.lockState != CursorLockMode.Locked
                && UnityEngine.InputSystem.Mouse.current != null
                && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                SetCursorFree(false);
        }

        public void Enter(Transform viewPoint, Action onExit = null)
        {
            if (IsFocused || viewPoint == null) return;

            IsFocused = true;
            _onExit = onExit;
            controller.ControlsEnabled = false;
            interactor.InteractionEnabled = false;
            SetCursorFree(true);

            StartTransition(viewPoint.position, viewPoint.rotation, null);
            FocusStateChanged?.Invoke(true);
        }

        public void Exit()
        {
            if (!IsFocused) return;

            Transform pivot = cameraTransform.parent;
            StartTransition(pivot.position, pivot.rotation, () =>
            {
                cameraTransform.localPosition = Vector3.zero;
                cameraTransform.localRotation = Quaternion.identity;
                IsFocused = false;
                controller.ControlsEnabled = true;
                interactor.InteractionEnabled = true;
                SetCursorFree(false);

                Action callback = _onExit;
                _onExit = null;
                callback?.Invoke();
                FocusStateChanged?.Invoke(false);
            });
        }

        private void StartTransition(Vector3 position, Quaternion rotation, Action onComplete)
        {
            if (_transition != null) StopCoroutine(_transition);
            _transition = StartCoroutine(MoveCamera(position, rotation, onComplete));
        }

        private IEnumerator MoveCamera(Vector3 targetPosition, Quaternion targetRotation, Action onComplete)
        {
            Vector3 startPosition = cameraTransform.position;
            Quaternion startRotation = cameraTransform.rotation;

            for (float t = 0f; t < 1f; t += Time.deltaTime / transitionTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                cameraTransform.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, targetPosition, k),
                    Quaternion.Slerp(startRotation, targetRotation, k));
                yield return null;
            }

            cameraTransform.SetPositionAndRotation(targetPosition, targetRotation);
            _transition = null;
            onComplete?.Invoke();
        }

        private static void SetCursorFree(bool free)
        {
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}
