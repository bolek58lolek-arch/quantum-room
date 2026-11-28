using QuantumRoom.Player;
using UnityEngine;
using UnityEngine.Events;

namespace QuantumRoom.Gameplay
{
    /// <summary>
    /// Obiekt, przy którym kamera przechodzi w tryb skupienia – np. komputer kwantowy.
    /// W etapie 5 do onFocusEntered/onFocusExited podepniemy terminal.
    /// </summary>
    public sealed class FocusInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Użyj komputera";
        [SerializeField] private Transform viewPoint;
        [SerializeField] private UnityEvent onFocusEntered = new UnityEvent();
        [SerializeField] private UnityEvent onFocusExited = new UnityEvent();

        public string Prompt => prompt;
        public bool CanInteract => viewPoint != null && isActiveAndEnabled;
        public UnityEvent OnFocusEntered => onFocusEntered;
        public UnityEvent OnFocusExited => onFocusExited;

        public void Interact(PlayerInteractor interactor)
        {
            var focus = interactor.GetComponent<PlayerFocus>();
            if (focus == null)
            {
                Debug.LogWarning("Gracz nie ma komponentu PlayerFocus.", this);
                return;
            }

            focus.Enter(viewPoint, onFocusExited.Invoke);
            onFocusEntered.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            if (viewPoint == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(viewPoint.position, 0.05f);
            Gizmos.DrawRay(viewPoint.position, viewPoint.forward * 0.5f);
        }
    }
}
