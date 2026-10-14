using UnityEngine;

public class CoasterSlot : MonoBehaviour
{
    [Tooltip("Object Puzzle phải được đặt vào coaster này (ví dụ: Puzzle1).")]
    public GameObject requiredPuzzle;

    [Tooltip("Khoảng cách tối đa (mét) từ tâm coaster tới tâm puzzle để coi là đã đặt đúng. Tăng nếu khó nhận diện, giảm nếu nhận nhầm.")]
    public float snapDistance = 0.5f;

    public bool IsCorrectPuzzlePlaced()
    {
        if (requiredPuzzle == null) return false;

        float dist = Vector3.Distance(transform.position, requiredPuzzle.transform.position);
        return dist <= snapDistance;
    }
}
