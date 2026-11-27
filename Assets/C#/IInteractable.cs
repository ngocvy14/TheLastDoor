using UnityEngine;

public enum InteractionInputType
{
    LeftMouse,
    PickupKey,
    InteractKey
}

public interface IInteractable
{
    // hitTransform là vật thể người chơi đang ngắm; null dùng cho tương tác theo vùng.
    bool TryGetInteraction(
        Transform hitTransform,
        out string prompt,
        out InteractionInputType inputType);

    void Interact(Transform hitTransform);
}
