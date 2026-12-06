using QuantumRoom.Player;
using TMPro;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Miejsce na torze obwodu na konsoli stanowiska. Pokazuje kafelek kroku o tym samym indeksie.</summary>
    public sealed class TileSlot : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private TileStation station;
        [SerializeField] private int index;
        [SerializeField] private GameObject tile;
        [SerializeField] private Renderer tileRenderer;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text lockLabel;

        private MaterialPropertyBlock _block;

        public int Index => index;
        public string Prompt => station != null ? station.SlotPrompt(index) : string.Empty;
        public bool CanInteract => station != null && station.CanUseSlot(index);

        public void Interact(PlayerInteractor interactor) => station.UseSlot(index);

        public void Show(string gateLabel, Color color, bool locked)
        {
            tile.SetActive(true);
            label.text = gateLabel;
            if (lockLabel != null) lockLabel.gameObject.SetActive(locked);
            var c = locked ? color * 0.45f : color;
            c.a = 1f;
            _block ??= new MaterialPropertyBlock();
            tileRenderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, c * 0.6f);
            _block.SetColor(EmissionColorId, c * (locked ? 0.4f : 1.2f));
            tileRenderer.SetPropertyBlock(_block);
        }

        public void Hide() => tile.SetActive(false);
    }
}
