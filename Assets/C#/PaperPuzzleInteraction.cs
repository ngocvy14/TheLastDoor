using UnityEngine;

[DisallowMultipleComponent]
public class PaperPuzzleInteraction : MonoBehaviour, IInteractable
{
    [Header("Tham chiếu")]
    [Tooltip("Mảnh giấy người chơi có thể nhặt.")]
    [SerializeField] private GameObject pickupPaper;

    [Tooltip("Mảnh giấy cố định dùng làm vị trí ráp.")]
    [SerializeField] private GameObject fixedPaper;

    [Tooltip("Mảnh giấy xuất hiện sau khi ráp thành công.")]
    [SerializeField] private GameObject placedPaper;

    [Header("Âm thanh giấy")]
    [Tooltip("AudioSource phát âm thanh, có thể để trống nếu chưa cần âm thanh.")]
    [SerializeField] private AudioSource audioSource;

    [Tooltip("Âm thanh sột soạt giấy. Có thể gán sau.")]
    [SerializeField] private AudioClip paperRustleClip;

    private bool hasPickedUpPaper;
    private bool hasCompletedPuzzle;

    private void Awake()
    {
        if (pickupPaper == null)
            Debug.LogError("[PaperPuzzleInteraction] Chưa gán Giay_Phai_Pickup.", this);

        if (fixedPaper == null)
            Debug.LogError("[PaperPuzzleInteraction] Chưa gán Giay_Trai.", this);

        if (placedPaper == null)
            Debug.LogError("[PaperPuzzleInteraction] Chưa gán Giay_Phai_Placed.", this);
        else
            placedPaper.SetActive(false);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    public bool TryGetInteraction(
        InteractionContext context,
        out string prompt,
        out InteractionInputType inputType)
    {
        prompt = string.Empty;
        inputType = InteractionInputType.LeftMouse;

        Transform hitTransform = context.HitTransform;
        if (hasCompletedPuzzle || hitTransform == null)
            return false;

        if (!hasPickedUpPaper && LaVatTheHoacVatTheCon(hitTransform, pickupPaper))
            prompt = "Chuột trái để nhặt mảnh giấy";
        else if (hasPickedUpPaper && LaVatTheHoacVatTheCon(hitTransform, fixedPaper))
            prompt = "Chuột trái để ráp mảnh giấy vào";

        return !string.IsNullOrEmpty(prompt);
    }

    public InteractionResult Interact(InteractionContext context)
    {
        if (!TryGetInteraction(context, out _, out _))
            return new InteractionResult(null);

        if (!hasPickedUpPaper)
            NhatGiay();
        else
            RapGiay();

        return new InteractionResult(null);
    }

    private void NhatGiay()
    {
        hasPickedUpPaper = true;
        pickupPaper.SetActive(false);
        PhatAmThanhGiay();
    }

    private void RapGiay()
    {
        hasCompletedPuzzle = true;
        placedPaper.SetActive(true);
        PhatAmThanhGiay();
    }

    private void PhatAmThanhGiay()
    {
        if (audioSource != null && paperRustleClip != null)
            audioSource.PlayOneShot(paperRustleClip);
    }

    private static bool LaVatTheHoacVatTheCon(Transform vatCham, GameObject vatMucTieu)
    {
        return vatMucTieu != null
            && (vatCham == vatMucTieu.transform
                || vatCham.IsChildOf(vatMucTieu.transform));
    }
}
