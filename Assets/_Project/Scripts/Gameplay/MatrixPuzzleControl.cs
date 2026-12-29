using QuantumRoom.Player;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Element tablicy z macierzą, którego gracz używa [E]: pole wyniku albo przycisk SPRAWDŹ.</summary>
    public sealed class MatrixPuzzleControl : MonoBehaviour, IInteractable
    {
        public enum ControlKind { TopAnswer, BottomAnswer, Submit }

        [SerializeField] private MatrixPuzzle puzzle;
        [SerializeField] private ControlKind kind;

        public string Prompt
        {
            get
            {
                if (puzzle == null) return string.Empty;
                return kind == ControlKind.Submit ? "Sprawdź wynik" : puzzle.AnswerPrompt((int)kind);
            }
        }

        public bool CanInteract => puzzle != null && puzzle.CanUse;

        public void Interact(PlayerInteractor interactor)
        {
            if (kind == ControlKind.Submit) puzzle.Submit();
            else puzzle.CycleAnswer((int)kind);
        }
    }
}
