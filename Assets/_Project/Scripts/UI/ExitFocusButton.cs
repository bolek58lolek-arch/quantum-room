using QuantumRoom.Player;
using UnityEngine;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Przycisk na ekranie komputera „odejdź” – to samo co Esc/Tab: kamera wraca do gracza.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ExitFocusButton : MonoBehaviour
    {
        private PlayerFocus _focus;

        private void Awake() => GetComponent<Button>().onClick.AddListener(Exit);

        private void Exit()
        {
            if (_focus == null) _focus = FindAnyObjectByType<PlayerFocus>();
            if (_focus != null && _focus.IsFocused && !_focus.IsTransitioning) _focus.Exit();
        }
    }
}
