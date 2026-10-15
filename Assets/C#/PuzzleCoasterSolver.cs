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

    [Header("Puzzle Book")]
    [Tooltip("Animator của PuzzleBook, sẽ mở khi cả 3 puzzle được đặt đúng.")]
    public Animator puzzleBookAnimator;

    [Tooltip("Tên tham số Bool hoặc Trigger trong Animator dùng để mở PuzzleBook.")]
    public string openParameter = "isOpen";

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
        Debug.Log("[PuzzleCoasterSolver] Tất cả puzzle đã đặt đúng vị trí! Mở PuzzleBook...");

        if (puzzleBookAnimator == null)
        {
            Debug.LogWarning("[PuzzleCoasterSolver] Chưa gán Animator của PuzzleBook!");
        }
        else
        {
            bool parameterFound = false;
            foreach (AnimatorControllerParameter parameter in puzzleBookAnimator.parameters)
            {
                if (parameter.name != openParameter)
                {
                    continue;
                }

                parameterFound = true;
                if (parameter.type == AnimatorControllerParameterType.Bool)
                {
                    puzzleBookAnimator.SetBool(openParameter, true);
                }
                else if (parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    puzzleBookAnimator.SetTrigger(openParameter);
                }
                else
                {
                    Debug.LogWarning(
                        $"[PuzzleCoasterSolver] Tham số Animator '{openParameter}' phải có kiểu Bool hoặc Trigger.");
                }

                break;
            }

            if (!parameterFound)
            {
                Debug.LogWarning(
                    $"[PuzzleCoasterSolver] Không tìm thấy tham số Bool hoặc Trigger '{openParameter}' trong Animator của PuzzleBook!");
            }
        }

        if (solveSound != null)
        {
            solveSound.Play();
        }
    }
}
