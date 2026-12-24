using UnityEngine;

namespace HamsterEscape
{
    /// <summary>A world object the hamster can use with Interact (for example the exit door).</summary>
    public interface IInteractable
    {
        Vector3 InteractionPoint { get; }
        string GetPrompt(PlayerController player);
        bool CanInteract(PlayerController player);
        void Interact(PlayerController player);
    }
}
