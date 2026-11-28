using System;
using UnityEngine;

namespace QuantumRoom.Player
{
    /// <summary>
    /// Sterowanie FPP z wartościami typowymi dla większości gier:
    /// chód 4 m/s, bieg 6,5 m/s, kucanie 2 m/s, skok 1 m, FOV 60° (pionowo ≈ 90° poziomo przy 16:9).
    ///
    /// Hierarchia: Player (ten skrypt, obrót w poziomie) → CameraPivot (pochylenie, kołysanie) → Camera.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform cameraPivot;

        [Header("Ruch (m/s)")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float crouchSpeed = 2f;
        [Tooltip("Jak szybko postać osiąga docelową prędkość na ziemi (m/s²).")]
        [SerializeField] private float groundAcceleration = 40f;
        [Tooltip("Sterowanie w powietrzu (m/s²) – mniejsze niż na ziemi.")]
        [SerializeField] private float airAcceleration = 8f;

        [Header("Skok i grawitacja")]
        [SerializeField] private float jumpHeight = 1f;
        [SerializeField] private float gravity = -20f;
        [Tooltip("Czas po zejściu z krawędzi, w którym nadal można skoczyć (s).")]
        [SerializeField] private float coyoteTime = 0.1f;
        [Tooltip("Skok wciśnięty chwilę przed lądowaniem zostanie wykonany (s).")]
        [SerializeField] private float jumpBuffer = 0.1f;

        [Header("Kucanie")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.1f;
        [SerializeField] private float standingEyeHeight = 1.65f;
        [SerializeField] private float crouchEyeHeight = 0.95f;
        [SerializeField] private float crouchTransitionSpeed = 10f;

        [Header("Rozglądanie")]
        [Tooltip("Stopnie na piksel ruchu myszy.")]
        [SerializeField] private float mouseSensitivity = 0.1f;
        [Tooltip("Stopnie na sekundę przy pełnym wychyleniu gałki.")]
        [SerializeField] private float stickSensitivity = 180f;
        [SerializeField] private bool invertY;
        [SerializeField] private float maxPitch = 89f;

        [Header("Kołysanie głowy")]
        [SerializeField] private bool headBob = true;
        [Tooltip("Długość kroku (m) – jedno pełne kołysanie w pionie na krok.")]
        [SerializeField] private float stepLength = 1.7f;
        [SerializeField] private float bobAmplitude = 0.035f;

        private CharacterController _controller;
        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _pitch;
        private float _bobPhase;
        private Vector3 _bobOffset;
        private float _lastGroundedTime = float.NegativeInfinity;
        private float _lastJumpPressedTime = float.NegativeInfinity;
        private float _currentHeight;
        private float _currentEyeHeight;
        private bool _wasGrounded = true;
        private float _airTime;

        /// <summary>Postawienie stopy. Parametr: siła kroku (1 = chód, więcej = bieg/lądowanie).</summary>
        public event Action<float> Stepped;

        /// <summary>Wyłączane np. podczas korzystania z komputera.</summary>
        public bool ControlsEnabled { get; set; } = true;
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => _controller.isGrounded;
        public float CurrentSpeed => _planarVelocity.magnitude;

        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Mathf.Max(0.001f, value);
        }

        public bool InvertY
        {
            get => invertY;
            set => invertY = value;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<PlayerInputReader>();

            _currentHeight = standingHeight;
            _currentEyeHeight = standingEyeHeight;
            ApplyHeight();
            _pitch = NormalizeAngle(cameraPivot.localEulerAngles.x);
        }

        private void OnEnable() => GameSettings.Changed += ApplySettings;
        private void OnDisable() => GameSettings.Changed -= ApplySettings;
        private void Start() => ApplySettings();

        /// <summary>Czułość, odwrócenie osi i kołysanie pochodzą z ustawień gracza.</summary>
        private void ApplySettings()
        {
            mouseSensitivity = GameSettings.MouseSensitivity;
            invertY = GameSettings.InvertY;
            headBob = GameSettings.HeadBob;
        }

        private void Update()
        {
            if (ControlsEnabled) UpdateLook();
            UpdateCrouch();
            UpdateMovement();
            UpdateCameraPosition();
        }

        private void UpdateLook()
        {
            Vector2 delta = input.LookMouse * mouseSensitivity
                          + input.LookStick * (stickSensitivity * Time.deltaTime);
            if (invertY) delta.y = -delta.y;

            transform.Rotate(0f, delta.x, 0f, Space.Self);
            _pitch = Mathf.Clamp(_pitch - delta.y, -maxPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void UpdateCrouch()
        {
            bool wantsCrouch = ControlsEnabled && input.CrouchHeld;

            if (wantsCrouch) IsCrouching = true;
            else if (IsCrouching && CanStandUp()) IsCrouching = false;

            float targetHeight = IsCrouching ? crouchHeight : standingHeight;
            float targetEye = IsCrouching ? crouchEyeHeight : standingEyeHeight;
            float k = 1f - Mathf.Exp(-crouchTransitionSpeed * Time.deltaTime);
            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, k);
            _currentEyeHeight = Mathf.Lerp(_currentEyeHeight, targetEye, k);
            ApplyHeight();
        }

        private bool CanStandUp()
        {
            float radius = _controller.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * (_currentHeight - _controller.radius);
            float distance = standingHeight - _currentHeight + 0.05f;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeight()
        {
            _controller.height = _currentHeight;
            _controller.center = new Vector3(0f, _currentHeight / 2f, 0f);
        }

        private void UpdateMovement()
        {
            bool grounded = _controller.isGrounded;
            if (grounded) _lastGroundedTime = Time.time;

            Vector2 move = ControlsEnabled ? Vector2.ClampMagnitude(input.Move, 1f) : Vector2.zero;

            // Bieg tylko do przodu (lub po skosie do przodu), nie podczas kucania.
            IsSprinting = ControlsEnabled && input.SprintHeld && !IsCrouching && move.y > 0.1f;
            float speed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;

            Vector3 target = (transform.right * move.x + transform.forward * move.y) * speed;
            float accel = grounded ? groundAcceleration : airAcceleration;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, target, accel * Time.deltaTime);

            // Skok z buforem i „coyote time” – standard w grach, wybacza drobne spóźnienia.
            if (ControlsEnabled && input.JumpPressed) _lastJumpPressedTime = Time.time;
            bool canJump = Time.time - _lastGroundedTime <= coyoteTime && !IsCrouching;
            if (canJump && Time.time - _lastJumpPressedTime <= jumpBuffer)
            {
                _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                _lastJumpPressedTime = float.NegativeInfinity;
                _lastGroundedTime = float.NegativeInfinity;
            }
            else if (grounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f; // lekki docisk, żeby isGrounded było stabilne
            }

            _verticalVelocity += gravity * Time.deltaTime;

            CollisionFlags flags = _controller.Move((_planarVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime);
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
                _verticalVelocity = 0f; // uderzenie głową w sufit
        }

        private void UpdateCameraPosition()
        {
            Vector3 targetBob = Vector3.zero;
            float speed = _planarVelocity.magnitude;
            bool grounded = _controller.isGrounded;

            // Lądowanie po skoku/upadku – mocniejszy „krok”.
            if (grounded && !_wasGrounded && _airTime > 0.25f) Stepped?.Invoke(1.3f);
            _airTime = grounded ? 0f : _airTime + Time.deltaTime;
            _wasGrounded = grounded;

            if (grounded && speed > 0.2f)
            {
                // Jeden cykl w pionie na krok, w poziomie co dwa kroki – jak przy chodzeniu.
                // Krok (dźwięk) wypada w najniższym punkcie kołysania.
                int stepBefore = Mathf.FloorToInt(_bobPhase / (Mathf.PI * 2f));
                _bobPhase += speed * Time.deltaTime / stepLength * Mathf.PI * 2f;
                if (Mathf.FloorToInt(_bobPhase / (Mathf.PI * 2f)) != stepBefore)
                    Stepped?.Invoke(speed / walkSpeed);

                if (headBob)
                {
                    float intensity = Mathf.Clamp01(speed / walkSpeed);
                    targetBob = new Vector3(
                        Mathf.Sin(_bobPhase * 0.5f) * bobAmplitude * 0.6f,
                        Mathf.Abs(Mathf.Sin(_bobPhase * 0.5f)) * bobAmplitude - bobAmplitude * 0.5f,
                        0f) * intensity;
                }
            }

            _bobOffset = Vector3.Lerp(_bobOffset, targetBob, 1f - Mathf.Exp(-12f * Time.deltaTime));
            cameraPivot.localPosition = new Vector3(0f, _currentEyeHeight, 0f) + _bobOffset;
        }

        private static float NormalizeAngle(float angle) => angle > 180f ? angle - 360f : angle;
    }
}
