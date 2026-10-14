using UnityEngine;

public class PuzzleCoasterSolver : MonoBehaviour
{
    [Header("Coaster Slots (vị trí đặt puzzle)")]
    [Tooltip("Vị trí đặt Puzzle1 (coaster_circus).")]
    public CoasterSlot slot1;

    [Tooltip("Vị trí đặt Puzzle2 (coaster_circus2).")]
    public CoasterSlot slot2;

    [Tooltip("Vị trí đặt Puzzle3 (coaster_circus3).")]
    public CoasterSlot slot3;

    [Header("Chest Target")]
    [Tooltip("Rương sẽ tự động mở khi cả 3 puzzle được đặt đúng.")]
    public ChestInteraction targetChest;

    [Header("Feedback (Tùy chọn)")]
    [Tooltip("Âm thanh phát ra khi giải xong câu đố.")]
    public AudioSource solveSound;

    private bool solved = false;

    void Update()
    {
        if (solved) return;

        if (slot1 != null && slot1.IsCorrectPuzzlePlaced() &&
            slot2 != null && slot2.IsCorrectPuzzlePlaced() &&
            slot3 != null && slot3.IsCorrectPuzzlePlaced())
        {
            solved = true;
            OnAllPuzzlesSolved();
        }
    }

    private void OnAllPuzzlesSolved()
    {
        Debug.Log("[PuzzleCoasterSolver] Tất cả puzzle đã đặt đúng vị trí! Mở rương...");

        if (targetChest != null)
        {
            targetChest.OpenChest();
        }
        else
        {
            Debug.LogWarning("[PuzzleCoasterSolver] Chưa gán targetChest!");
        }

        if (solveSound != null)
        {
            solveSound.Play();
        }
    }
}
