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
    [Tooltip("Cho phép nhặt bằng cách nhìn vào và bấm phím F (hoặc phím được cài trong Interactor).")]
    public bool pickupOnInteract = true;

    [Tooltip("Cho phép nhặt tự động khi người chơi đi chạm vào (Trigger).")]
    public bool pickupOnTrigger = true;

    [Tooltip("Hủy đối tượng sau khi nhặt. Nếu bỏ chọn thì chỉ SetActive(false).")]
    public bool destroyOnPickup = false;

    [Header("Audio")]
    [Tooltip("Âm thanh khi nhặt chìa khóa.")]
    public AudioClip pickupSound;

    [Header("Visual Effects (Tùy chọn)")]
    [Tooltip("Tự động xoay tròn nhẹ để dễ nhìn.")]
    public bool rotateEffect = false;
    public float rotateSpeed = 60f;

    private bool isCollected = false;

    void Awake()
    {
        EnsureCollider();
    }

    void Start()
    {
        EnsureCollider();
    }

    /// <summary>
    /// Đảm bảo chìa khóa luôn có Collider bao trọn toàn bộ mô hình (từ đầu khoá, thân khoá đến răng khoá)
    /// </summary>
    public void EnsureCollider()
    {
        // 1. Thêm MeshCollider (convex) trực tiếp trên từng MeshFilter để bao trọn 100% hình dáng 3D
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
        foreach (var mf in meshFilters)
        {
            if (mf != null && mf.sharedMesh != null)
            {
                MeshCollider mc = mf.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.convex = true;
                mc.isTrigger = true;
            }
        }

        // 2. Tính toán BoxCollider bao bọc trọn vẹn toàn bộ các Renderer của chìa khóa
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds totalBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                totalBounds.Encapsulate(renderers[i].bounds);
            }

            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) box = gameObject.AddComponent<BoxCollider>();

            box.center = transform.InverseTransformPoint(totalBounds.center);

            // Kích thước bao trọn toàn bộ chiều dài, rộng, cao của chìa khóa
            Vector3 worldSize = totalBounds.size;
            Vector3 scale = transform.lossyScale;
            float sx = Mathf.Max(0.08f, worldSize.x / Mathf.Max(0.001f, Mathf.Abs(scale.x)));
            float sy = Mathf.Max(0.06f, worldSize.y / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
            float sz = Mathf.Max(0.08f, worldSize.z / Mathf.Max(0.001f, Mathf.Abs(scale.z)));

            box.size = new Vector3(sx, sy, sz);
            box.isTrigger = true;
        }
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

        // Phát âm thanh tại vị trí nhặt
        if (pickupSound != null)
        {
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
        inputType = InteractionInputType.PickupKey;

        if (!pickupOnInteract || isCollected)
            return false;

        prompt = $"Nhặt {keyName}";
        return true;
    }

    public InteractionResult Interact(InteractionContext context)
    {
        if (!TryGetInteraction(context, out _, out _))
            return new InteractionResult(null);

        Collect(context.Inventory);
        return new InteractionResult($"Đã nhặt {keyName}!");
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
