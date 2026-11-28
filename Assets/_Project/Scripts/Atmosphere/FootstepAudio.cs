using QuantumRoom.Player;
using UnityEngine;

namespace QuantumRoom.Atmosphere
{
    /// <summary>Odgłosy kroków zsynchronizowane z kołysaniem głowy (zdarzenie Stepped kontrolera).</summary>
    public sealed class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private float volume = 0.5f;
        [SerializeField] private float crouchVolumeMultiplier = 0.45f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);

        private int _lastIndex = -1;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<FirstPersonController>();
        }

        private void OnEnable()
        {
            if (controller != null) controller.Stepped += OnStepped;
        }

        private void OnDisable()
        {
            if (controller != null) controller.Stepped -= OnStepped;
        }

        private void OnStepped(float strength)
        {
            if (source == null || clips == null || clips.Length == 0) return;

            // Losowy klip, ale nigdy ten sam dwa razy z rzędu.
            int index = Random.Range(0, clips.Length);
            if (clips.Length > 1 && index == _lastIndex) index = (index + 1) % clips.Length;
            _lastIndex = index;

            float v = volume * Mathf.Clamp(strength, 0.4f, 1.4f);
            if (controller.IsCrouching) v *= crouchVolumeMultiplier;

            source.pitch = Random.Range(pitchRange.x, pitchRange.y);
            source.PlayOneShot(clips[index], v);
        }
    }
}
