using UnityEngine;

namespace StealthGame
{
    public interface IInteractable
    {
        void Interact(GameObject player);
        string GetPrompt();
        bool CanInteract(GameObject player);
    }
}
