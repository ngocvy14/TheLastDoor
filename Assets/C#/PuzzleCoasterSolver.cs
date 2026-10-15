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

    [Tooltip("Tên state mở sách trong Animator Controller.")]
    public string openStateName = "Base Layer.Book_Open";

    [Header("Feedback (Tùy chọn)")]
    [Tooltip("Âm thanh phát ra khi giải xong câu đố.")]
    public AudioSource solveSound;

    private bool solved = false;

    private void Awake()
    {
        CoasterSlot[] slots = FindObjectsByType<CoasterSlot>(FindObjectsSortMode.None);
        slot1 = slot1 != null ? slot1 : FindSlot(slots, "coaster_circus");
        slot2 = slot2 != null ? slot2 : FindSlot(slots, "coaster_circus2");
        slot3 = slot3 != null ? slot3 : FindSlot(slots, "coaster_circus3");

        puzzleBookAnimator = puzzleBookAnimator != null
            ? puzzleBookAnimator
            : FindPuzzleBookAnimator();

        if (slot1 == null || slot2 == null || slot3 == null)
        {
            Debug.LogWarning(
                "[PuzzleCoasterSolver] Không tìm thấy đủ CoasterSlot. Hãy gán slot1, slot2, slot3 hoặc đặt tên object lần lượt coaster_circus, coaster_circus2, coaster_circus3.",
                this);
        }
        else
        {
            Debug.Log(
                $"[PuzzleCoasterSolver] Đã kết nối 3 coaster. PuzzleBook Animator: {(puzzleBookAnimator != null ? puzzleBookAnimator.name : "chưa tìm thấy")}.",
                this);
        }
    }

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

    private static CoasterSlot FindSlot(CoasterSlot[] slots, string objectName)
    {
        foreach (CoasterSlot slot in slots)
        {
            if (slot != null && slot.gameObject.name == objectName)
            {
                return slot;
            }
        }

        return null;
    }

    private static Animator FindPuzzleBookAnimator()
    {
        Animator[] animators = FindObjectsByType<Animator>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (Animator animator in animators)
        {
            RuntimeAnimatorController controller = animator.runtimeAnimatorController;
            if (controller != null
                && (controller.name == "sach"
                    || System.Array.Exists(controller.animationClips, clip => clip.name == "Book_Open")))
            {
                return animator;
            }
        }

        Transform[] sceneTransforms =
            FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Transform sceneTransform in sceneTransforms)
        {
            if (sceneTransform.name != "PuzzleBook"
                && sceneTransform.name != "BibleFront_Bible_0"
                && sceneTransform.name != "BibleFront")
            {
                continue;
            }

            Animator animator = sceneTransform.GetComponent<Animator>()
                ?? sceneTransform.GetComponentInChildren<Animator>(true)
                ?? sceneTransform.GetComponentInParent<Animator>();

            if (animator != null)
            {
                return animator;
            }
        }

        return null;
    }

    private void OnAllPuzzlesSolved()
    {
        Debug.Log("[PuzzleCoasterSolver] Tất cả puzzle đã đặt đúng vị trí! Mở PuzzleBook...");

        if (puzzleBookAnimator == null)
        {
            Debug.LogError(
                "[PuzzleCoasterSolver] Không tìm thấy Animator của PuzzleBook/BibleFront_Bible_0 hoặc Animator dùng controller sach. Hãy gán Puzzle Book Animator trong Inspector.",
                this);
        }
        else
        {
            int openStateHash = Animator.StringToHash(openStateName);
            if (!puzzleBookAnimator.HasState(0, openStateHash)
                && openStateName != "Book_Open")
            {
                openStateHash = Animator.StringToHash("Book_Open");
            }

            if (!puzzleBookAnimator.HasState(0, openStateHash))
            {
                Debug.LogError(
                    $"[PuzzleCoasterSolver] Animator '{puzzleBookAnimator.name}' không có state mở sách '{openStateName}' hoặc 'Book_Open'.",
                    puzzleBookAnimator);
            }
            else
            {
                puzzleBookAnimator.enabled = true;
                puzzleBookAnimator.Play(openStateHash, 0, 0f);
                Debug.Log(
                    $"[PuzzleCoasterSolver] Đã phát state mở sách '{openStateName}' trên Animator '{puzzleBookAnimator.name}' (controller: {puzzleBookAnimator.runtimeAnimatorController.name}).",
                    puzzleBookAnimator);
            }
        }

        if (solveSound != null)
        {
            solveSound.Play();
        }
    }
}
