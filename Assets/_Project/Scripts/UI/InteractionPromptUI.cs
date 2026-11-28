using QuantumRoom.Player;
using TMPro;
using UnityEngine;

namespace QuantumRoom.UI
{
    /// <summary>Celownik i podpowiedź "[E] …" na środku ekranu.</summary>
    public sealed class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerFocus focus;
        [SerializeField] private RectTransform crosshair;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private string keyLabel = "E";
        [SerializeField] private float highlightScale = 1.8f;

        private void Update()
        {
            bool exploring = focus == null || !focus.IsFocused;
            IInteractable target = exploring ? interactor.Current : null;

            crosshair.gameObject.SetActive(exploring);
            float scale = target != null ? highlightScale : 1f;
            crosshair.localScale = Vector3.Lerp(crosshair.localScale, Vector3.one * scale, Time.deltaTime * 15f);

            promptText.text = target != null ? $"[{keyLabel}] {target.Prompt}" : string.Empty;
        }
    }
}
