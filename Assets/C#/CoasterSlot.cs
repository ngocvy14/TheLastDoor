using UnityEngine;

public class CoasterSlot : MonoBehaviour, IInteractable
{
    [Tooltip("Object Puzzle phải được đặt vào coaster này (ví dụ: Puzzle1).")]
    public GameObject requiredPuzzle;

    [Tooltip("Điểm đặt và hướng xoay của puzzle. Nếu để trống sẽ dùng Transform của coaster.")]
    public Transform placementPoint;

    [Tooltip("Khoảng cách tối đa (mét) từ tâm coaster tới tâm puzzle để coi là đã đặt đúng. Tăng nếu khó nhận diện, giảm nếu nhận nhầm.")]
    public float snapDistance = 0.5f;

    public bool IsCorrectPuzzlePlaced()
    {
        if (requiredPuzzle == null) return false;

        float dist = Vector3.Distance(GetPlacementTransform().position, requiredPuzzle.transform.position);
        return dist <= snapDistance;
    }

    public bool CanPlacePuzzle(GameObject puzzle)
    {
        return puzzle != null && puzzle == requiredPuzzle && !IsCorrectPuzzlePlaced();
    }

    public bool TryPlacePuzzle(GameObject puzzle)
    {
        if (!CanPlacePuzzle(puzzle)) return false;

        puzzle.SetActive(true);
        puzzle.transform.SetParent(transform, true);
        Transform target = GetPlacementTransform();
        puzzle.transform.SetPositionAndRotation(target.position, target.rotation);
        return true;
    }

    public bool TryGetInteraction(
        InteractionContext context,
        out string prompt,
        out InteractionInputType inputType)
    {
        prompt = string.Empty;
        inputType = InteractionInputType.None;

        Transform hitTransform = context.HitTransform;
        if (requiredPuzzle == null || hitTransform == null)
            return false;

        if (context.HeldItem == null
            && IsRequiredPuzzleOrChild(hitTransform)
            && !IsCorrectPuzzlePlaced())
        {
            prompt = "TO PICK UP";
            inputType = InteractionInputType.LeftMouse;
            return true;
        }

        if (CanPlacePuzzle(context.HeldItem)
            && IsSlotOrChild(hitTransform))
        {
            prompt = "TO PLACE PUZZLE";
            inputType = InteractionInputType.LeftMouse;
            return true;
        }

        return false;
    }

    public InteractionResult Interact(InteractionContext context)
    {
        if (!TryGetInteraction(context, out _, out InteractionInputType inputType))
            return new InteractionResult(null);

        if (inputType == InteractionInputType.LeftMouse
            && context.HeldItem == null)
            return new InteractionResult("THE ITEM HAS BEEN PICKED UP!", requiredPuzzle);

        if (inputType == InteractionInputType.LeftMouse
            && TryPlacePuzzle(context.HeldItem))
        {
            return new InteractionResult("THE ITEM HAS BEEN PLACED!", null);
        }

        return new InteractionResult(null);
    }

    private bool IsRequiredPuzzleOrChild(Transform target)
    {
        Transform puzzleTransform = requiredPuzzle.transform;
        return target == puzzleTransform || target.IsChildOf(puzzleTransform);
    }

    private bool IsSlotOrChild(Transform target)
    {
        return target == transform || target.IsChildOf(transform);
    }

    private Transform GetPlacementTransform()
    {
        return placementPoint != null ? placementPoint : transform;
    }
}
