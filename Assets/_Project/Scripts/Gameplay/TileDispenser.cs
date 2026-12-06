using QuantumRoom.Player;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Przegródka regału z kafelkami jednej bramki (nieskończony zapas).</summary>
    public sealed class TileDispenser : MonoBehaviour, IInteractable
    {
        [SerializeField] private TileStation station;
        [SerializeField] private int paletteIndex;
        [Tooltip("Model kafelka – kopia trafia do ręki gracza.")]
        [SerializeField] private GameObject tileVisual;

        public int PaletteIndex => paletteIndex;
        public GameObject TileVisual => tileVisual;
        public string Prompt => station != null ? station.DispenserPrompt(paletteIndex) : string.Empty;
        public bool CanInteract => station != null && station.CanUseDispensers;

        public void Interact(PlayerInteractor interactor) => station.Pick(this);
    }
}
