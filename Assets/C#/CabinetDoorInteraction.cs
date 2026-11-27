using UnityEngine;

[DisallowMultipleComponent]
public class CabinetDoorInteraction : MonoBehaviour, IInteractable
{
    [Header("Tham chiếu")]
    [Tooltip("Transform gốc của người chơi.")]
    [SerializeField] private Transform player;

    [Tooltip("Collider trên cánh tủ, dùng để đo khoảng cách.")]
    [SerializeField] private Collider doorCollider;

    [Header("Thiết lập mở cửa")]
    [Tooltip("Khoảng cách tối đa để người chơi mở tủ.")]
    [SerializeField, Min(0.1f)] private float interactDistance = 2.5f;

    [Tooltip("Góc xoay tương đối theo trục local. Đổi 90 thành -90 nếu cửa mở ngược chiều.")]
    [SerializeField] private Vector3 localOpenEuler = new Vector3(0f, 90f, 0f);

    [Tooltip("Tốc độ xoay cửa, tính bằng độ mỗi giây.")]
    [SerializeField, Min(1f)] private float openSpeed = 180f;

    [Header("Âm thanh")]
    [Tooltip("AudioSource phát âm thanh mở cửa. Nếu để trống, script tìm AudioSource trên cùng GameObject.")]
    [SerializeField] private AudioSource audioSource;

    [Tooltip("Clip âm thanh phát khi bắt đầu mở cửa.")]
    [SerializeField] private AudioClip openDoorSound;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isOpening;
    private bool isOpen;

    private void Awake()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(localOpenEuler);

        if (doorCollider == null)
            doorCollider = GetComponent<Collider>()
                ?? GetComponentInChildren<Collider>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (player == null)
            Debug.LogError("[CabinetDoorInteraction] Chưa gán Player.", this);

        if (doorCollider == null)
            Debug.LogError("[CabinetDoorInteraction] Chưa gán Collider của cánh tủ.", this);
    }

    private void Update()
    {
        CapNhatChuyenDong();
    }

    public bool TryGetInteractionDistance(out float distance)
    {
        distance = float.PositiveInfinity;

        if (player == null || doorCollider == null || isOpen || isOpening)
            return false;

        // Đo khoảng cách từ người chơi đến bề mặt Collider của cánh tủ.
        Vector3 diemGanNhat = doorCollider.ClosestPoint(player.position);
        distance = Vector3.Distance(player.position, diemGanNhat);

        return distance <= interactDistance;
    }

    public bool TryGetInteraction(
        InteractionContext context,
        out string prompt,
        out InteractionInputType inputType)
    {
        inputType = InteractionInputType.LeftMouse;

        // Tủ vẫn tương tác theo khoảng cách, không yêu cầu tâm ngắm trúng collider.
        if (context.HitTransform != null)
        {
            prompt = string.Empty;
            return false;
        }

        if (!TryGetInteractionDistance(out _))
        {
            prompt = string.Empty;
            return false;
        }

        prompt = "Chuột trái để mở tủ";
        return true;
    }

    public InteractionResult Interact(InteractionContext context)
    {
        if (isOpen || isOpening)
            return new InteractionResult(null);

        isOpening = true;
        PhatAmThanhMoCua();
        return new InteractionResult(null);
    }

    private void CapNhatChuyenDong()
    {
        if (!isOpening)
            return;

        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            openRotation,
            openSpeed * Time.deltaTime);

        if (Quaternion.Angle(transform.localRotation, openRotation) < 0.1f)
        {
            transform.localRotation = openRotation;
            isOpening = false;
            isOpen = true;
        }
    }

    private void PhatAmThanhMoCua()
    {
        if (openDoorSound == null)
            return;

        if (audioSource == null)
        {
            Debug.LogWarning(
                "[CabinetDoorInteraction] Đã gán âm thanh nhưng chưa có AudioSource.",
                this);
            return;
        }

        audioSource.PlayOneShot(openDoorSound);
    }
}