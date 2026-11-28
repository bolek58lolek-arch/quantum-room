namespace QuantumRoom.Player
{
    /// <summary>Obiekt, którego gracz może użyć klawiszem interakcji.</summary>
    public interface IInteractable
    {
        /// <summary>Tekst podpowiedzi, np. "Użyj komputera" (wyświetlany jako "[E] Użyj komputera").</summary>
        string Prompt { get; }

        /// <summary>Czy w tej chwili można wejść w interakcję.</summary>
        bool CanInteract { get; }

        void Interact(PlayerInteractor interactor);
    }
}
