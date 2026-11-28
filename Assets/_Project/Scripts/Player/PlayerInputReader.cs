using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumRoom.Player
{
    /// <summary>
    /// Akcje wejścia gracza zdefiniowane w kodzie, ze standardowym układem klawiszy FPP:
    ///
    ///  Klawiatura/mysz            Pad (Xbox)
    ///  WASD / strzałki – ruch     lewa gałka
    ///  mysz – rozglądanie         prawa gałka
    ///  Shift – bieg               wciśnięcie lewej gałki
    ///  Spacja – skok              A
    ///  Ctrl / C – kucanie         B
    ///  E – interakcja             X
    ///  Esc / Tab – wstecz         B
    ///  Esc – pauza                Start
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private InputActionMap _map;
        private InputAction _move;
        private InputAction _lookMouse;
        private InputAction _lookStick;
        private InputAction _sprint;
        private InputAction _jump;
        private InputAction _crouch;
        private InputAction _interact;
        private InputAction _back;
        private InputAction _pause;

        public bool PausePressed => _pause.WasPressedThisFrame();

        public Vector2 Move => _move.ReadValue<Vector2>();
        /// <summary>Przesunięcie myszy w pikselach od ostatniej klatki.</summary>
        public Vector2 LookMouse => _lookMouse.ReadValue<Vector2>();
        /// <summary>Wychylenie prawej gałki (-1..1) – trzeba mnożyć przez czas.</summary>
        public Vector2 LookStick => _lookStick.ReadValue<Vector2>();
        public bool SprintHeld => _sprint.IsPressed();
        public bool JumpPressed => _jump.WasPressedThisFrame();
        public bool CrouchHeld => _crouch.IsPressed();
        public bool InteractPressed => _interact.WasPressedThisFrame();
        public bool BackPressed => _back.WasPressedThisFrame();

        private void Awake()
        {
            _map = new InputActionMap("Player");

            _move = _map.AddAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _lookMouse = _map.AddAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            _lookStick = _map.AddAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            _sprint = _map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _sprint.AddBinding("<Gamepad>/leftStickPress");

            _jump = _map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _crouch = _map.AddAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            _crouch.AddBinding("<Keyboard>/c");
            _crouch.AddBinding("<Gamepad>/buttonEast");

            _interact = _map.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonWest");

            _back = _map.AddAction("Back", InputActionType.Button, "<Keyboard>/escape");
            _back.AddBinding("<Keyboard>/tab");
            _back.AddBinding("<Gamepad>/buttonEast");

            _pause = _map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            _pause.AddBinding("<Gamepad>/start");
        }

        private void OnEnable() => _map.Enable();
        private void OnDisable() => _map.Disable();
        private void OnDestroy() => _map.Dispose();
    }
}
