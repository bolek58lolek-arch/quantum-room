using QuantumRoom.Player;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Duży przycisk POMIAR na konsoli stanowiska – uruchamia serię pomiarów.</summary>
    public sealed class StationRunButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private TileStation station;
        [SerializeField] private Transform cap;
        [SerializeField] private float pressDepth = 0.02f;

        private Vector3 _capRest;
        private float _press;

        public string Prompt => station != null ? $"Uruchom pomiar × {station.ShotsRequired}" : string.Empty;
        public bool CanInteract => station != null && station.CanRun;

        private void Awake()
        {
            if (cap != null) _capRest = cap.localPosition;
        }

        public void Interact(PlayerInteractor interactor)
        {
            _press = 1f;
            station.Run();
        }

        private void Update()
        {
            if (cap == null) return;
            _press = Mathf.MoveTowards(_press, 0f, Time.deltaTime * 4f);
            cap.localPosition = _capRest - Vector3.up * (pressDepth * _press);
        }
    }
}
