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

            KeyItem targetKeyItem = null;
            DraggableChair targetChair = null;
            DoorScript.Door targetDoor = null;
            ChestInteraction targetChest = null;
            PaperPuzzleInteraction targetPaper = null;
            CoasterSlot targetPuzzleSlot = null;
            CoasterSlot targetCoasterSlot = null;
            RaycastHit targetHit = default;

            // BƯỚC 1: Bắn tia RaycastAll từ tâm màn hình (tìm vật thể tương tác trên bề mặt bàn/sàn)
            RaycastHit[] hits = Physics.RaycastAll(ray, interactDistance, interactLayer, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var h in hits)
            {
                // ƯU TIÊN 1: Nhận diện chìa khóa theo Tag 'keyitem', Component hoặc Tên
                if (IsKeyObject(h.transform))
                {
                    targetKeyItem = h.transform.GetComponent<KeyItem>() 
                                    ?? h.transform.GetComponentInParent<KeyItem>() 
                                    ?? h.transform.GetComponentInChildren<KeyItem>()
                                    ?? h.transform.gameObject.AddComponent<KeyItem>();
                    targetHit = h;
                    break;
                }

                PaperPuzzleInteraction paper = h.transform.GetComponent<PaperPuzzleInteraction>()
                                               ?? h.transform.GetComponentInParent<PaperPuzzleInteraction>()
                                               ?? h.transform.GetComponentInChildren<PaperPuzzleInteraction>();
                if (paper != null && paper.TryGetInteractionPrompt(h.transform, out _))
                {
                    targetPaper = paper;
                    targetHit = h;
                    break;
                }

                DraggableChair chair = h.transform.GetComponent<DraggableChair>()
                                       ?? h.transform.GetComponentInParent<DraggableChair>();
                if (chair != null)
                {
                    targetChair = chair;
                    targetHit = h;
                    break;
                }

                CoasterSlot puzzleSlot = heldPuzzle == null ? FindPuzzleSlot(h.transform) : null;
                if (puzzleSlot != null)
                {
                    targetPuzzleSlot = puzzleSlot;
                    targetHit = h;
                    break;
                }

                DoorScript.Door d = h.transform.GetComponent<DoorScript.Door>() 
                                   ?? h.transform.GetComponentInParent<DoorScript.Door>();
                if (d != null)
                {
                    targetDoor = d;
                    targetHit = h;
                    break;
                }

                ChestInteraction c = h.transform.GetComponent<ChestInteraction>() 
                                     ?? h.transform.GetComponentInParent<ChestInteraction>();
                if (c != null)
                {
                    targetChest = c;
                    targetHit = h;
                    break;
                }

                CoasterSlot coasterSlot = h.transform.GetComponent<CoasterSlot>()
                                          ?? h.transform.GetComponentInParent<CoasterSlot>();
                if (coasterSlot != null)
                {
                    targetCoasterSlot = coasterSlot;
                    targetHit = h;
                    break;
                }

            }

            // BƯỚC 2: Nếu tâm ngắm trúng vào lỗ tròn/khe hẹp của chìa khóa, dùng SphereCast nhỏ (5cm) hỗ trợ
            if (targetKeyItem == null && targetPaper == null && targetPuzzleSlot == null && targetDoor == null
                && targetChair == null && targetChest == null && targetCoasterSlot == null
                && aimAssistRadius > 0.005f)
            {
                RaycastHit[] sphereHits = Physics.SphereCastAll(ray, aimAssistRadius, interactDistance, interactLayer, QueryTriggerInteraction.Collide);
                System.Array.Sort(sphereHits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (var sh in sphereHits)
                {
                    if (IsKeyObject(sh.transform))
                    {
                        targetKeyItem = sh.transform.GetComponent<KeyItem>() 
                                        ?? sh.transform.GetComponentInParent<KeyItem>() 
                                        ?? sh.transform.GetComponentInChildren<KeyItem>()
                                        ?? sh.transform.gameObject.AddComponent<KeyItem>();
                        targetHit = sh;
                        break;
                    }

                    PaperPuzzleInteraction paper = sh.transform.GetComponent<PaperPuzzleInteraction>()
                                                   ?? sh.transform.GetComponentInParent<PaperPuzzleInteraction>()
                                                   ?? sh.transform.GetComponentInChildren<PaperPuzzleInteraction>();
                    if (paper != null && paper.TryGetInteractionPrompt(sh.transform, out _))
                    {
                        targetPaper = paper;
                        targetHit = sh;
                        break;
                    }

                    DraggableChair chair = sh.transform.GetComponent<DraggableChair>()
                                           ?? sh.transform.GetComponentInParent<DraggableChair>();
                    if (chair != null)
                    {
                        targetChair = chair;
                        targetHit = sh;
                        break;
                    }

                    CoasterSlot puzzleSlot = heldPuzzle == null ? FindPuzzleSlot(sh.transform) : null;
                    if (puzzleSlot != null)
                    {
                        targetPuzzleSlot = puzzleSlot;
                        targetHit = sh;
                        break;
                    }

                    DoorScript.Door d = sh.transform.GetComponent<DoorScript.Door>() 
                                       ?? sh.transform.GetComponentInParent<DoorScript.Door>();
                    if (d != null)
                    {
                        targetDoor = d;
                        targetHit = sh;
                        break;
                    }

                    ChestInteraction c = sh.transform.GetComponent<ChestInteraction>() 
                                         ?? sh.transform.GetComponentInParent<ChestInteraction>();
                    if (c != null)
                    {
                        targetChest = c;
                        targetHit = sh;
                        break;
                    }

                    CoasterSlot coasterSlot = sh.transform.GetComponent<CoasterSlot>()
                                              ?? sh.transform.GetComponentInParent<CoasterSlot>();
                    if (coasterSlot != null)
                    {
                        targetCoasterSlot = coasterSlot;
                        targetHit = sh;
                        break;
                    }

                }
            }

            CabinetDoorInteraction targetCabinet = FindNearestCabinet();

            isLookingAtInteractable =
                (targetKeyItem != null && targetKeyItem.pickupOnInteract)
                || (targetChair != null && targetChair.canBeDragged)
                || targetPaper != null
                || targetPuzzleSlot != null
                || targetDoor != null
                || targetChest != null
                || (targetCabinet != null
                    && targetKeyItem == null
                    && targetChair == null
                    && targetPaper == null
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
            else if (targetPaper != null
                     && targetPaper.TryGetInteractionPrompt(targetHit.transform, out string paperPrompt))
            {
                currentPrompt = paperPrompt;

                if (Input.GetMouseButtonDown(0))
                    targetPaper.Interact(targetHit.transform);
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
                     && targetCabinet.TryGetInteractionPrompt(out _, out string cabinetPrompt))
            {
                currentPrompt = cabinetPrompt;

                if (Input.GetMouseButtonDown(0))
                    targetCabinet.Interact();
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
                || !cabinet.TryGetInteractionPrompt(out float distance, out _)
                || distance >= nearestDistance)
            {
                continue;
            }

            nearestCabinet = cabinet;
            nearestDistance = distance;
        }

        return nearestCabinet;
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
