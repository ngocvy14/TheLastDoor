using UnityEngine;

[DisallowMultipleComponent]
public class KeyItem : MonoBehaviour, IInteractable
{
    [Header("Key Info")]
    [Tooltip("Mã định danh chìa khóa (phải khớp với Required Key Id của cửa, mặc định 'keyitem' hoặc 'Key').")]
    public string keyId = "keyitem";

    [Tooltip("Tag của chìa khóa (mặc định 'keyitem').")]
    public string keyItemTag = "keyitem";

    [Tooltip("Tên hiển thị của chìa khóa khi nhìn vào.")]
    public string keyName = "Chìa khóa";

    [Header("Pickup Settings")]
    [Tooltip("Cho phép nhặt bằng cách nhìn vào và bấm chuột trái.")]
    public bool pickupOnInteract = true;

    [Tooltip("Cho phép nhặt tự động khi người chơi đi chạm vào (Trigger).")]
    public bool pickupOnTrigger = true;

    [Tooltip("Hủy đối tượng sau khi nhặt. Nếu bỏ chọn thì chỉ SetActive(false).")]
    public bool destroyOnPickup = false;

    [Header("Audio")]
    [Tooltip("AudioSource phát khi nhặt. Nên đặt trên Player hoặc object không bị tắt khi nhặt chìa.")]
    [SerializeField] private AudioSource pickupAudioSource;

    [Tooltip("Âm thanh khi nhặt chìa khóa.")]
    public AudioClip pickupSound;

    [Header("Visual Effects (Tùy chọn)")]
    [Tooltip("Tự động xoay tròn nhẹ để dễ nhìn.")]
    public bool rotateEffect = false;
    public float rotateSpeed = 60f;

    private bool isCollected = false;
    private Transform initialParent;
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private Vector3 initialLocalScale;
    private bool initialTransformCaptured;

    void Awake()
    {
        initialParent = transform.parent;
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
        initialLocalScale = transform.localScale;
        initialTransformCaptured = true;

        EnsureCollider();

        Transform current = transform;
        while (current != null)
        {
            if (current.name == "Key")
            {
                pickupOnTrigger = false;
                break;
            }

            current = current.parent;
        }
    }

    public bool ResetForReplay(PlayerInventory inventory)
    {
        if (destroyOnPickup)
        {
            Debug.LogError(
                $"[KeyItem] '{name}' đang bật Destroy On Pickup nên không thể phục hồi sau khi nhặt. Hãy tắt tùy chọn này cho Clef.",
                this);
            return false;
        }

        if (inventory != null)
        {
            inventory.RemoveKey(keyId);
            inventory.RemoveKey(keyItemTag);

            if (!string.IsNullOrEmpty(gameObject.tag) && gameObject.tag != "Untagged")
                inventory.RemoveKey(gameObject.tag);
        }

        if (initialTransformCaptured)
        {
            transform.SetParent(initialParent, false);
            transform.localPosition = initialLocalPosition;
            transform.localRotation = initialLocalRotation;
            transform.localScale = initialLocalScale;
        }

        isCollected = false;
        gameObject.SetActive(true);
        return true;
    }

    void Start()
    {
        // Không gọi lại EnsureCollider để không ghi đè BoxCollider đã chỉnh trong prefab.
    }

    /// <summary>
    /// Đảm bảo chìa khóa luôn có Collider bao trọn toàn bộ mô hình (từ đầu khoá, thân khoá đến răng khoá)
    /// </summary>
    public void EnsureCollider()
    {
        // Chỉ tự tạo collider khi prefab chưa có collider nào.
        // Khi đã có BoxCollider trong Inspector, không ghi đè Center/Size của nó.
        if (GetComponent<Collider>() != null
            || GetComponentInChildren<Collider>() != null)
        {
            return;
        }

        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
    }

    void Update()
    {
        if (rotateEffect)
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }
    }

    /// <summary>
    /// Nhặt chìa khóa
    /// </summary>
    public void Collect(PlayerInventory inventory)
    {
        if (isCollected) return;

        // Nếu inventory truyền vào bị null, tự động tìm PlayerInventory trong scene
        if (inventory == null)
        {
            inventory = FindFirstObjectByType<PlayerInventory>();
            if (inventory == null)
            {
                // Thử tìm trên đối tượng có tag Player
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    inventory = player.AddComponent<PlayerInventory>();
                }
            }
        }

        if (inventory != null)
        {
            inventory.AddKey(keyId);
            if (!string.IsNullOrEmpty(keyItemTag))
            {
                inventory.AddKey(keyItemTag);
            }
            if (!string.IsNullOrEmpty(gameObject.tag) && gameObject.tag != "Untagged")
            {
                inventory.AddKey(gameObject.tag);
            }
        }

        isCollected = true;

        if (pickupAudioSource != null && pickupAudioSource.clip != null)
        {
            pickupAudioSource.Play();
        }
        else if (pickupSound != null)
        {
            // Giữ tương thích với các KeyItem vẫn dùng AudioClip cũ.
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        }

        Debug.Log($"[KeyItem] Đã thu thập thành công: {keyName} ('{keyId}')");

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    public bool TryGetInteraction(
        InteractionContext context,
        out string prompt,
        out InteractionInputType inputType)
    {
        prompt = string.Empty;
        inputType = InteractionInputType.LeftMouse;

        if (!pickupOnInteract || isCollected)
            return false;

        prompt = "TO PICK UP THE KEY";
        return true;
    }

    public InteractionResult Interact(InteractionContext context)
    {
        if (!TryGetInteraction(context, out _, out _))
            return new InteractionResult(null);

        Collect(context.Inventory);
        return new InteractionResult("THE KEY HAS BEEN PICKED UP!");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!pickupOnTrigger || isCollected) return;

        PlayerInventory inventory = other.GetComponent<PlayerInventory>() 
                                    ?? other.GetComponentInParent<PlayerInventory>() 
                                    ?? other.GetComponentInChildren<PlayerInventory>();

        if (inventory != null)
        {
            Collect(inventory);
        }
    }
}
