using UnityEngine;

public enum InteractionInputType
{
    None,
    LeftMouse,
    PickupKey,
    InteractKey
}

public readonly struct InteractionContext
{
    public Transform HitTransform { get; }
    public PlayerInventory Inventory { get; }
    public GameObject HeldItem { get; }

    public InteractionContext(
        Transform hitTransform,
        PlayerInventory inventory,
        GameObject heldItem)
    {
        HitTransform = hitTransform;
        Inventory = inventory;
        HeldItem = heldItem;
    }
}

public readonly struct InteractionResult
{
    public string Feedback { get; }
    public GameObject HeldItem { get; }
    public bool HasHeldItemChange { get; }

    public InteractionResult(string feedback)
    {
        Feedback = feedback;
        HeldItem = null;
        HasHeldItemChange = false;
    }

    public InteractionResult(string feedback, GameObject heldItem)
    {
        Feedback = feedback;
        HeldItem = heldItem;
        HasHeldItemChange = true;
    }
}

public interface IInteractable
{
    // HitTransform là vật thể đang được ngắm; null dùng cho tương tác theo vùng.
    bool TryGetInteraction(InteractionContext context, out string prompt, out InteractionInputType inputType);

    InteractionResult Interact(InteractionContext context);
}
