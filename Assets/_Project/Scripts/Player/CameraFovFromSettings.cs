using UnityEngine;

namespace QuantumRoom.Player
{
    /// <summary>Ustawia pole widzenia kamery z <see cref="GameSettings.FieldOfView"/> i reaguje na zmiany.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFovFromSettings : MonoBehaviour
    {
        private Camera _camera;

        private void Awake() => _camera = GetComponent<Camera>();
        private void OnEnable() { GameSettings.Changed += Apply; Apply(); }
        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply()
        {
            if (_camera != null) _camera.fieldOfView = GameSettings.FieldOfView;
        }
    }
}
