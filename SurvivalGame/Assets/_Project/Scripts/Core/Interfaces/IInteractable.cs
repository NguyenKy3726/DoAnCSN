using UnityEngine;

namespace SurvivalGame.Core
{
    public interface IInteractable
    {
        string GetPromptText();
        void Interact(GameObject interactor);
    }
}