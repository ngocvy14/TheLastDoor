using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PaperPuzzleInteraction : MonoBehaviour
{
    [Header("Tham chiếu")]
    [Tooltip("Camera nhìn của người chơi.")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("Mảnh giấy người chơi có thể nhặt.")]
    [SerializeField] private GameObject pickupPaper;

    [Tooltip("Mảnh giấy cố định dùng làm vị trí ráp.")]
    [SerializeField] private GameObject fixedPaper;

    [Tooltip("Mảnh giấy xuất hiện sau khi ráp thành công.")]
    [SerializeField] private GameObject placedPaper;

    [Tooltip("Text UI riêng để hiện hướng dẫn tương tác.")]
    [SerializeField] private Text promptText;

    [Header("Thiết lập tương tác")]
    [Tooltip("Khoảng cách tối đa để nhìn thấy và tương tác với giấy.")]
    [SerializeField, Min(0.1f)] private float interactDistance = 3f;

    [Tooltip("Các Layer được phép tương tác.")]
    [SerializeField] private LayerMask interactLayers = ~0;

    [Header("Âm thanh giấy")]
    [Tooltip("AudioSource phát âm thanh, có thể để trống nếu chưa cần âm thanh.")]
    [SerializeField] private AudioSource audioSource;

    [Tooltip("Âm thanh sột soạt giấy. Có thể gán sau.")]
    [SerializeField] private AudioClip paperRustleClip;

    private bool hasPickedUpPaper;
    private bool hasCompletedPuzzle;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera == null)
            Debug.LogError("[PaperPuzzleInteraction] Chưa gán Camera của người chơi.", this);

        if (pickupPaper == null)
            Debug.LogError("[PaperPuzzleInteraction] Chưa gán Giay_Phai_Pickup.", this);

        if (fixedPaper == null)
            Debug.LogError("[PaperPuzzleInteraction] Chưa gán Giay_Trai.", this);

        if (placedPaper == null)
            Debug.LogError("[PaperPuzzleInteraction] Chưa gán Giay_Phai_Placed.", this);

        if (placedPaper != null)
            placedPaper.SetActive(false);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        AnPrompt();
    }

    private void Update()
    {
        if (hasCompletedPuzzle)
        {
            AnPrompt();
            return;
        }

        if (playerCamera == null || pickupPaper == null
            || fixedPaper == null || placedPaper == null)
        {
            AnPrompt();
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f));

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                interactDistance,
                interactLayers,
                QueryTriggerInteraction.Collide))
        {
            AnPrompt();
            return;
        }

        // Chưa nhặt giấy: chỉ cho nhặt khi đang nhìn vào Giay_Phai_Pickup.
        if (!hasPickedUpPaper && LaVatTheHoacVatTheCon(hit.transform, pickupPaper))
        {
            HienPrompt("Chuột trái để nhặt mảnh giấy");

            if (Input.GetMouseButtonDown(0))
                NhatGiay();

            return;
        }

        // Đã nhặt giấy: chỉ cho ráp khi đang nhìn vào Giay_Trai.
        if (hasPickedUpPaper && LaVatTheHoacVatTheCon(hit.transform, fixedPaper))
        {
            HienPrompt("Chuột trái để ráp mảnh giấy");

            if (Input.GetMouseButtonDown(0))
                RapGiay();

            return;
        }

        AnPrompt();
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
        AnPrompt();
    }

    private void PhatAmThanhGiay()
    {
        if (audioSource != null && paperRustleClip != null)
            audioSource.PlayOneShot(paperRustleClip);
    }

    private bool LaVatTheHoacVatTheCon(Transform vatCham, GameObject vatMucTieu)
    {
        return vatCham == vatMucTieu.transform
            || vatCham.IsChildOf(vatMucTieu.transform);
    }

    private void HienPrompt(string noiDung)
    {
        if (promptText == null)
            return;

        promptText.text = noiDung;
        promptText.gameObject.SetActive(true);
    }

    private void AnPrompt()
    {
        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }
}