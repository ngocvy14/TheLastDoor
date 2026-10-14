using UnityEngine;

public class CoasterSlot : MonoBehaviour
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

    private Transform GetPlacementTransform()
    {
        return placementPoint != null ? placementPoint : transform;
    }
}
