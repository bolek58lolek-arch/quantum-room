using QuantumRoom.Player;
using QuantumRoom.UI;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Strefa za drzwiami – wejście gracza kończy prototyp i pokazuje ekran końcowy.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PrototypeEndTrigger : MonoBehaviour
    {
        [SerializeField] private EndScreenUI endScreen;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            var controller = other.GetComponent<FirstPersonController>();
            if (controller == null) return;

            controller.ControlsEnabled = false;
            var interactor = other.GetComponent<PlayerInteractor>();
            if (interactor != null) interactor.InteractionEnabled = false;

            if (endScreen != null) endScreen.Show();
        }
    }
}
