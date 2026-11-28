using QuantumRoom.Player;
using UnityEngine;
using UnityEngine.Events;

namespace QuantumRoom.Gameplay
{
    /// <summary>
    /// Ogólny obiekt interaktywny: podpowiedź + UnityEvent podpinany w Inspektorze.
    /// Przydatny dla przycisków, notatek, zamkniętych drzwi itp.
    /// </summary>
    public sealed class SimpleInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Użyj";
        [SerializeField] private bool canInteract = true;
        [Tooltip("Opcjonalny komunikat w konsoli – do testów, zanim powstanie właściwa reakcja.")]
        [SerializeField] private string debugMessage;
        [SerializeField] private UnityEvent onInteract = new UnityEvent();

        public string Prompt
        {
            get => prompt;
            set => prompt = value;
        }

        public bool CanInteract
        {
            get => canInteract && isActiveAndEnabled;
            set => canInteract = value;
        }

        public UnityEvent OnInteract => onInteract;

        public void Interact(PlayerInteractor interactor)
        {
            if (!string.IsNullOrEmpty(debugMessage)) Debug.Log(debugMessage, this);
            onInteract.Invoke();
        }
    }
}
