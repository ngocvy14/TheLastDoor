using UnityEngine;

[DisallowMultipleComponent]
public class Interactor : MonoBehaviour
{
    [Header("Settings & Keybinds")]
    [Tooltip("Khoảng cách tối đa để tương tác (mét).")]
    public float interactDistance = 3.0f;

    [Tooltip("Bán kính hỗ trợ ngắm (mét). Mặc định 0.05m (5cm) để bao trùm thoải mái toàn bộ thân và các góc cạnh của chìa khóa.")]
    [Range(0f, 0.15f)]
    public float aimAssistRadius = 0.05f;

    [Tooltip("Phím bấm để nhặt vật phẩm / chìa khóa (mặc định F).")]
    public KeyCode pickupKey = KeyCode.F;

    [Tooltip("Phím bấm để tương tác với cửa, rương, cơ quan (mặc định E).")]
    public KeyCode interactKey = KeyCode.E;

    [Tooltip("LayerMask các vật thể có thể tương tác (mặc định tương tác mọi layer).")]
    public LayerMask interactLayer = ~0;

    // Tag-based detection đã bị loại bỏ để tránh lỗi "Tag is not defined".
    // Hệ thống tự động nhận diện chìa khóa qua Component KeyItem hoặc tên đối tượng chứa "key".

    [Header("References (Tự động nhận diện)")]
    [Tooltip("Camera chính dùng để bắn Raycast từ tâm màn hình.")]
    public Camera playerCamera;

    [Tooltip("Túi đồ của người chơi.")]
    public PlayerInventory inventory;

    [Header("UI Canvas (Tùy chọn)")]
    [Tooltip("Text UI hiển thị gợi ý (ví dụ: [F] Nhặt Chìa khóa).")]
    public UnityEngine.UI.Text promptText;

    [Tooltip("Text UI hiển thị thông báo phản hồi (ví dụ: Đã nhặt chìa khóa!).")]
    public UnityEngine.UI.Text feedbackText;

    [Header("Reticle UI (Tùy chọn)")]
    [Tooltip("Image tâm ngắm ở giữa màn hình. Nếu để trống, reticle được vẽ bằng OnGUI.")]
    public UnityEngine.UI.Image reticleImage;

    [Tooltip("Icon tâm tròn khi không nhìn vào vật thể tương tác.")]
    public Sprite dotIcon;

    [Tooltip("Icon bàn tay khi nhìn vào vật thể tương tác.")]
    public Sprite handIcon;

    [Tooltip("Kích thước reticle tính bằng pixel.")]
    [Min(1f)]
    public float reticleSize = 24f;

    [Header("OnGUI HUD Tự Động (Tiện lợi không cần Canvas)")]
    [Tooltip("Tự động vẽ tâm ngắm và chữ gợi ý/thông báo lên màn hình nếu chưa gắn Canvas.")]
    public bool useOnGui = true;

    // Trạng thái hiện tại
    private string currentPrompt = string.Empty;
    private string currentFeedback = string.Empty;
    private float feedbackTimer = 0f;
    private CoasterSlot[] coasterSlots = System.Array.Empty<CoasterSlot>();
    private CabinetDoorInteraction[] cabinetInteractions = System.Array.Empty<CabinetDoorInteraction>();
    private GameObject heldPuzzle;
    private bool isLookingAtInteractable;

    private struct InteractionTarget
    {
        public KeyItem keyItem;
        public DraggableChair chair;
        public DoorScript.Door door;
        public ChestInteraction chest;
        public IInteractable interactable;
        public CoasterSlot puzzleSlot;
        public CoasterSlot coasterSlot;
        public RaycastHit hit;
    }

    void Awake()
    {
        FindReferences();
        coasterSlots = FindObjectsByType<CoasterSlot>(FindObjectsSortMode.None);
        cabinetInteractions = FindObjectsByType<CabinetDoorInteraction>(FindObjectsSortMode.None);
    }

    void Reset()
    {
        FindReferences();
    }

    void FindReferences()
    {
        if (playerCamera == null)
        {
            playerCamera = GetComponent<Camera>() 
                           ?? GetComponentInChildren<Camera>() 
                           ?? Camera.main 
                           ?? FindFirstObjectByType<Camera>();
        }

        if (inventory == null)
        {
            inventory = GetComponent<PlayerInventory>() 
                        ?? GetComponentInParent<PlayerInventory>() 
                        ?? GetComponentInChildren<PlayerInventory>()
                        ?? FindFirstObjectByType<PlayerInventory>();
        }
    }

    void Update()
    {
        currentPrompt = string.Empty;
        isLookingAtInteractable = false;

        // Tự động tìm lại Camera hoặc Inventory nếu chưa có
        if (playerCamera == null)
        {
            playerCamera = GetComponent<Camera>() 
                           ?? GetComponentInChildren<Camera>() 
                           ?? Camera.main 
                           ?? FindFirstObjectByType<Camera>();
        }

        if (inventory == null)
        {
            inventory = GetComponent<PlayerInventory>() 
                        ?? GetComponentInParent<PlayerInventory>() 
                        ?? GetComponentInChildren<PlayerInventory>()
                        ?? FindFirstObjectByType<PlayerInventory>();
        }

        // Cập nhật bộ đếm thời gian thông báo
        if (feedbackTimer > 0f)
        {
            feedbackTimer -= Time.deltaTime;
            if (feedbackTimer <= 0f)
            {
                currentFeedback = string.Empty;
            }
        }

        // ƯU TIÊN 0: Nếu đang giữ chuột kéo ngăn kéo, tiếp tục xử lý kéo ngăn kéo

        else
        {
            // Tạo tia Ray từ tâm màn hình Camera
            Ray ray;
            if (playerCamera != null)
            {
                ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            }
            else
            {
                ray = new Ray(transform.position, transform.forward);
            }

            InteractionTarget target = FindTarget(ray);
            KeyItem targetKeyItem = target.keyItem;
            DraggableChair targetChair = target.chair;
            DoorScript.Door targetDoor = target.door;
            ChestInteraction targetChest = target.chest;
            IInteractable targetInteractable = target.interactable;
            CoasterSlot targetPuzzleSlot = target.puzzleSlot;
            CoasterSlot targetCoasterSlot = target.coasterSlot;
            RaycastHit targetHit = target.hit;

            CabinetDoorInteraction targetCabinet = FindNearestCabinet();

            isLookingAtInteractable =
                (targetKeyItem != null && targetKeyItem.pickupOnInteract)
                || (targetChair != null && targetChair.canBeDragged)
                || targetInteractable != null
                || targetPuzzleSlot != null
                || targetDoor != null
                || targetChest != null
                || (targetCabinet != null
                    && targetKeyItem == null
                    && targetChair == null
                    && targetInteractable == null
                    && targetPuzzleSlot == null
                    && targetDoor == null
                    && targetChest == null
                    && (targetCoasterSlot == null
                        || heldPuzzle == null
                        || !targetCoasterSlot.CanPlacePuzzle(heldPuzzle)))
                || (targetCoasterSlot != null
                    && heldPuzzle != null
                    && targetCoasterSlot.CanPlacePuzzle(heldPuzzle));

            // --- XỬ LÝ TƯƠNG TÁC ---

            // 1. XỬ LÝ GHẾ KÉO ĐƯỢC
            if (targetChair != null && targetChair.canBeDragged)
            {
                currentPrompt = "Giữ chuột trái để kéo ghế";

                if (Input.GetMouseButtonDown(0))
                {
                    targetChair.BeginDrag(playerCamera, transform, targetHit.distance, targetHit.point);
                }
            }
            // 2. XỬ LÝ CHÌA KHÓA (Phím F)
            else if (targetKeyItem != null && targetKeyItem.pickupOnInteract)
            {
                currentPrompt = $"[{pickupKey}] Nhặt {targetKeyItem.keyName}";

                if (Input.GetKeyDown(pickupKey))
                {
                    targetKeyItem.Collect(inventory);
                    ShowFeedback($"Đã nhặt {targetKeyItem.keyName}!");
                }
            }
            // Giấy dùng cùng raycast và chuột trái, còn component giấy chỉ xử lý trạng thái nhặt/ráp.
            else if (targetInteractable != null
                     && targetInteractable.TryGetInteraction(
                         targetHit.transform,
                         out string interactionPrompt,
                         out InteractionInputType interactionInput))
            {
                currentPrompt = interactionPrompt;

                if (IsInteractionInputPressed(interactionInput))
                    targetInteractable.Interact(targetHit.transform);
            }
            // Nhặt puzzle được gán cho coaster bằng phím F.
            else if (targetPuzzleSlot != null && heldPuzzle == null)
            {
                currentPrompt = $"[{pickupKey}] để nhặt vật phẩm";

                if (Input.GetKeyDown(pickupKey))
                {
                    heldPuzzle = targetPuzzleSlot.requiredPuzzle;
                    heldPuzzle.SetActive(false);
                    ShowFeedback("Đã nhặt vật phẩm!");
                }
            }
            // Đặt puzzle vào đúng coaster bằng phím E.
            else if (targetCoasterSlot != null && heldPuzzle != null
                     && targetCoasterSlot.CanPlacePuzzle(heldPuzzle))
            {
                currentPrompt = $"[{interactKey}] để đặt vật phẩm";

                if (Input.GetKeyDown(interactKey)
                    && targetCoasterSlot.TryPlacePuzzle(heldPuzzle))
                {
                    heldPuzzle = null;
                    ShowFeedback("Đã đặt vật phẩm!");
                }
            }
            // 3. XỬ LÝ CỬA (Phím E)
            else if (targetDoor != null)
            {
                bool isKnob = targetHit.transform != null && targetDoor.IsKnob(targetHit.transform);

                // Kiểm tra chìa khóa theo nhiều ID (giống logic trong Door.Interact)
                bool playerHasKey = inventory != null
                    && (inventory.HasKey(targetDoor.requiredKeyId)
                        || inventory.HasKey("Key")
                        || inventory.hasKey);

                if (targetDoor.isLocked)
                {
                    if (isKnob)
                    {
                        // Người chơi đang nhìn vào ổ khóa → hiện prompt rõ ràng
                        currentPrompt = playerHasKey
                            ? $"[{interactKey}] Dùng chìa khóa mở cửa"
                            : $"[{interactKey}] Ổ khóa (Cần chìa khóa)";
                    }
                    else if (targetDoor.requireKnobInteraction)
                    {
                        // Cần phải nhìn vào đúng Knob
                        currentPrompt = "Cửa đang khóa";
                    }
                    else
                    {
                        currentPrompt = playerHasKey
                            ? $"[{interactKey}] Dùng chìa khóa mở cửa"
                            : "Cửa đang khóa (Cần chìa khóa)";
                    }
                }
                else
                {
                    // Cửa đã mở khóa → chỉ cho mở, không cho đóng
                    currentPrompt = targetDoor.open
                        ? ""
                        : $"[{interactKey}] Mở cửa";
                }

                if (Input.GetKeyDown(interactKey))
                {
                    targetDoor.Interact(inventory, isKnob, out string msg);
                    ShowFeedback(msg);
                }
            }
            // 4. XỬ LÝ RƯƠNG (Phím E)
            else if (targetChest != null)
            {
                currentPrompt = targetChest.IsOpen
                    ? "Rương đã mở"
                    : $"[{interactKey}] Nhập mật khẩu";
                if (Input.GetKeyDown(interactKey))
                {
                    targetChest.ShowPasswordPanel();
                }
            }
            // Tủ dùng vùng khoảng cách; Interactor vẫn là nơi duy nhất đọc input và hiện prompt.
            else if (targetCabinet != null
                     && targetCabinet.TryGetInteraction(null, out string cabinetPrompt, out InteractionInputType cabinetInput))
            {
                currentPrompt = cabinetPrompt;

                if (IsInteractionInputPressed(cabinetInput))
                    targetCabinet.Interact(null);
            }
        }

        // Cập nhật Text UI Canvas nếu có
        if (promptText != null)
        {
            promptText.gameObject.SetActive(!string.IsNullOrEmpty(currentPrompt));
            promptText.text = currentPrompt;
        }

        if (feedbackText != null)
        {
            feedbackText.gameObject.SetActive(!string.IsNullOrEmpty(currentFeedback));
            feedbackText.text = currentFeedback;
        }

        UpdateReticle();
    }

    private InteractionTarget FindTarget(Ray ray)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            interactDistance,
            interactLayer,
            QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (TryResolveHit(hit, out InteractionTarget target))
                return target;
        }

        // Chỉ dùng SphereCast hỗ trợ khi Raycast thường không tìm thấy mục tiêu.
        if (aimAssistRadius <= 0.005f)
            return default;

        RaycastHit[] sphereHits = Physics.SphereCastAll(
            ray,
            aimAssistRadius,
            interactDistance,
            interactLayer,
            QueryTriggerInteraction.Collide);
        System.Array.Sort(sphereHits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in sphereHits)
        {
            if (TryResolveHit(hit, out InteractionTarget target))
                return target;
        }

        return default;
    }

    private bool TryResolveHit(RaycastHit hit, out InteractionTarget target)
    {
        target = default;
        Transform hitTransform = hit.transform;

        // Giữ nguyên thứ tự ưu tiên tương tác hiện tại.
        if (IsKeyObject(hitTransform))
        {
            target.keyItem = hitTransform.GetComponent<KeyItem>()
                             ?? hitTransform.GetComponentInParent<KeyItem>()
                             ?? hitTransform.GetComponentInChildren<KeyItem>()
                             ?? hitTransform.gameObject.AddComponent<KeyItem>();
        }

        if (target.keyItem != null)
        {
            target.hit = hit;
            return true;
        }

        IInteractable interactable = hitTransform.GetComponent<IInteractable>()
                                     ?? hitTransform.GetComponentInParent<IInteractable>()
                                     ?? hitTransform.GetComponentInChildren<IInteractable>();
        if (interactable != null
            && interactable.TryGetInteraction(hitTransform, out _, out _))
        {
            target.interactable = interactable;
            target.hit = hit;
            return true;
        }

        DraggableChair chair = hitTransform.GetComponent<DraggableChair>()
                               ?? hitTransform.GetComponentInParent<DraggableChair>();
        if (chair != null)
        {
            target.chair = chair;
            target.hit = hit;
            return true;
        }

        CoasterSlot puzzleSlot = heldPuzzle == null ? FindPuzzleSlot(hitTransform) : null;
        if (puzzleSlot != null)
        {
            target.puzzleSlot = puzzleSlot;
            target.hit = hit;
            return true;
        }

        DoorScript.Door door = hitTransform.GetComponent<DoorScript.Door>()
                               ?? hitTransform.GetComponentInParent<DoorScript.Door>();
        if (door != null)
        {
            target.door = door;
            target.hit = hit;
            return true;
        }

        ChestInteraction chest = hitTransform.GetComponent<ChestInteraction>()
                                 ?? hitTransform.GetComponentInParent<ChestInteraction>();
        if (chest != null)
        {
            target.chest = chest;
            target.hit = hit;
            return true;
        }

        CoasterSlot coasterSlot = hitTransform.GetComponent<CoasterSlot>()
                                  ?? hitTransform.GetComponentInParent<CoasterSlot>();
        if (coasterSlot != null)
        {
            target.coasterSlot = coasterSlot;
            target.hit = hit;
            return true;
        }

        return false;
    }

    private void UpdateReticle()
    {
        if (reticleImage == null)
        {
            return;
        }

        Sprite currentIcon = isLookingAtInteractable && handIcon != null
            ? handIcon
            : dotIcon;

        reticleImage.sprite = currentIcon;
        reticleImage.preserveAspect = true;
        RectTransform rectTransform = reticleImage.rectTransform;
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = Vector2.one * reticleSize;
        reticleImage.enabled = currentIcon != null;
    }

    private CoasterSlot FindPuzzleSlot(Transform target)
    {
        foreach (CoasterSlot slot in coasterSlots)
        {
            if (slot == null || slot.requiredPuzzle == null || slot.IsCorrectPuzzlePlaced())
            {
                continue;
            }

            Transform puzzleTransform = slot.requiredPuzzle.transform;
            if (target == puzzleTransform || target.IsChildOf(puzzleTransform))
            {
                return slot;
            }
        }

        return null;
    }

    private CabinetDoorInteraction FindNearestCabinet()
    {
        CabinetDoorInteraction nearestCabinet = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (CabinetDoorInteraction cabinet in cabinetInteractions)
        {
            if (cabinet == null
                || !cabinet.isActiveAndEnabled
                || !cabinet.TryGetInteractionDistance(out float distance)
                || distance >= nearestDistance)
            {
                continue;
            }

            nearestCabinet = cabinet;
            nearestDistance = distance;
        }

        return nearestCabinet;
    }

    private bool IsInteractionInputPressed(InteractionInputType inputType)
    {
        switch (inputType)
        {
            case InteractionInputType.LeftMouse:
                return Input.GetMouseButtonDown(0);
            case InteractionInputType.PickupKey:
                return Input.GetKeyDown(pickupKey);
            case InteractionInputType.InteractKey:
                return Input.GetKeyDown(interactKey);
            default:
                return false;
        }
    }

    public void ShowFeedback(string msg, float duration = 2.5f)
    {
        currentFeedback = msg;
        feedbackTimer = duration;
        Debug.Log($"[Interactor] {msg}");
    }

    void OnGUI()
    {
        if (!useOnGui) return;

        float centerX = Screen.width * 0.5f;
        float centerY = Screen.height * 0.5f;

        // Dùng Sprite qua Image nếu có; nếu không thì vẽ reticle bằng OnGUI.
        if (reticleImage == null || !reticleImage.enabled)
        {
            DrawReticleOnGUI(centerX, centerY);
        }

        // Vẽ gợi ý tương tác (Prompt)
        if (promptText == null && !string.IsNullOrEmpty(currentPrompt))
        {
            GUIStyle promptStyle = new GUIStyle();
            promptStyle.alignment = TextAnchor.MiddleCenter;
            promptStyle.fontSize = 20;
            promptStyle.fontStyle = FontStyle.Bold;
            promptStyle.normal.textColor = Color.yellow;

            GUIStyle shadowStyle = new GUIStyle(promptStyle);
            shadowStyle.normal.textColor = Color.black;
            GUI.Label(new Rect(centerX - 249, centerY + 26, 500, 32), currentPrompt, shadowStyle);
            GUI.Label(new Rect(centerX - 250, centerY + 25, 500, 32), currentPrompt, promptStyle);
        }

        // Vẽ thông báo phản hồi (Feedback)
        if (feedbackText == null && !string.IsNullOrEmpty(currentFeedback))
        {
            GUIStyle feedbackStyle = new GUIStyle();
            feedbackStyle.alignment = TextAnchor.MiddleCenter;
            feedbackStyle.fontSize = 22;
            feedbackStyle.fontStyle = FontStyle.Bold;
            feedbackStyle.normal.textColor = currentFeedback.Contains("Đã") ? Color.green : new Color(1f, 0.4f, 0.4f);

            GUIStyle shadowStyle = new GUIStyle(feedbackStyle);
            shadowStyle.normal.textColor = Color.black;
            GUI.Label(new Rect(centerX - 249, centerY - 84, 500, 35), currentFeedback, shadowStyle);
            GUI.Label(new Rect(centerX - 250, centerY - 85, 500, 35), currentFeedback, feedbackStyle);
        }
    }

    private void DrawReticleOnGUI(float centerX, float centerY)
    {
        Sprite currentIcon = isLookingAtInteractable && handIcon != null
            ? handIcon
            : dotIcon;
        Rect destination = new Rect(
            centerX - reticleSize * 0.5f,
            centerY - reticleSize * 0.5f,
            reticleSize,
            reticleSize);

        if (currentIcon != null)
        {
            Rect textureRect = currentIcon.textureRect;
            Rect textureCoordinates = new Rect(
                textureRect.x / currentIcon.texture.width,
                textureRect.y / currentIcon.texture.height,
                textureRect.width / currentIcon.texture.width,
                textureRect.height / currentIcon.texture.height);
            Color previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(destination, currentIcon.texture, textureCoordinates, true);
            GUI.color = previousColor;
            return;
        }

        GUIStyle dotStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12
        };
        dotStyle.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
        GUI.Label(new Rect(centerX - 8f, centerY - 8f, 16f, 16f), "•", dotStyle);
    }

    /// <summary>
    /// Kiểm tra xem Transform có phải là vật phẩm chìa khóa không.
    /// Nhận diện theo Component KeyItem hoặc tên GameObject chứa "key".
    /// KHÔNG dùng CompareTag để tránh lỗi "Tag is not defined".
    /// </summary>
    public bool IsKeyObject(Transform t)
    {
        if (t == null) return false;

        // 1. Kiểm tra Component KeyItem (ưu tiên cao nhất)
        if (t.GetComponent<KeyItem>() != null
            || t.GetComponentInParent<KeyItem>() != null
            || t.GetComponentInChildren<KeyItem>() != null)
            return true;

        // 2. Kiểm tra Tên đối tượng hoặc tên root chứa "key" (không phân biệt hoa thường)
        string objName  = t.name.ToLowerInvariant();
        string rootName = (t.root != null) ? t.root.name.ToLowerInvariant() : string.Empty;
        if (objName.Contains("key") || rootName.Contains("key"))
            return true;

        return false;
    }
}
