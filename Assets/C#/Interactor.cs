using UnityEngine;
using UnityEngine.Serialization;
using TMPro;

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

    [Tooltip("TextMeshPro hiển thị thông báo phản hồi. Gán nếu feedback dùng TextMeshPro.")]
    [SerializeField] private TMP_Text feedbackTMPText;

    [Header("Action Prompt UI")]
    [Tooltip("Panel Pnl_ActionPrompt dùng cho prompt Puzzle và GheTuongTac1.")]
    [SerializeField] private GameObject actionPromptPanel;

    [Tooltip("DraggableChair của GheTuongTac1. Nên gán trực tiếp để nhận diện đúng ghế.")]
    [SerializeField] private DraggableChair actionPromptChair;

    [Tooltip("TextMeshPro trong Pnl_ActionPrompt. Chỉ gán nếu dùng TextMeshPro.")]
    [SerializeField] private TMP_Text actionPromptTMPText;

    [Tooltip("Text UI thường trong Pnl_ActionPrompt. Chỉ gán nếu không dùng TextMeshPro.")]
    [SerializeField] private UnityEngine.UI.Text actionPromptLegacyText;

    [Header("Lock Prompt UI")]
    [Tooltip("Panel Pnl_LockPrompt; được ẩn khi bắt đầu game.")]
    [SerializeField] private GameObject lockPromptPanel;

    [Tooltip("TextMeshPro bên trong Pnl_LockPrompt.")]
    [SerializeField] private TMP_Text lockPromptTMPText;

    [Tooltip("Text UI thường trong Pnl_LockPrompt nếu không dùng TextMeshPro.")]
    [SerializeField] private UnityEngine.UI.Text lockPromptLegacyText;

    [Header("Reticle UI (Tùy chọn)")]
    [Tooltip("Image tâm ngắm ở giữa màn hình. Nếu để trống, reticle được vẽ bằng OnGUI.")]
    public UnityEngine.UI.Image reticleImage;

    [Tooltip("Icon tâm tròn khi không nhìn vào vật thể tương tác.")]
    public Sprite dotIcon;

    [Tooltip("Icon bàn tay khi nhìn vào vật thể tương tác.")]
    public Sprite handIcon;

    [Tooltip("Kích thước DOT khi không nhìn vào vật thể tương tác, tính bằng pixel.")]
    [Min(1f)]
    [FormerlySerializedAs("reticleSize")]
    public float dotReticleSize = 16f;

    [Tooltip("Kích thước HAND khi nhìn vào vật thể có thể tương tác, tính bằng pixel.")]
    [Min(1f)]
    public float handReticleSize = 32f;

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
    private CarryableObject heldCarryable;
    private bool isLookingAtInteractable;
    private bool isPuzzleActionPromptVisible;
    private string puzzleActionPrompt = string.Empty;
    private string puzzleActionFeedback = string.Empty;
    private float puzzleActionFeedbackTimer;
    private Color puzzleActionFeedbackColor = Color.green;
    private Color actionPromptTMPDefaultColor = Color.white;
    private Color actionPromptLegacyDefaultColor = Color.white;
    private bool isLockPromptVisible;
    private string lockPromptMessage = string.Empty;
    private float lockPromptFeedbackTimer;

    private struct InteractionTarget
    {
        public DraggableChair chair;
        public CarryableObject carryable;
        public DoorScript.Door door;
        public IInteractable interactable;
        public RaycastHit hit;
    }

    void Awake()
    {
        FindReferences();
        ResolveLockPromptReferences();
        coasterSlots = FindObjectsByType<CoasterSlot>(FindObjectsSortMode.None);
        cabinetInteractions = FindObjectsByType<CabinetDoorInteraction>(FindObjectsSortMode.None);

        if (actionPromptPanel == null)
        {
            Debug.LogWarning(
                "[Interactor] Chưa gán Pnl_ActionPrompt. Kéo panel vào Action Prompt UI trong Inspector.",
                this);
        }

        if (actionPromptTMPText == null && actionPromptLegacyText == null)
        {
            Debug.LogWarning(
                "[Interactor] Chưa gán Text trong Pnl_ActionPrompt. Kéo TextMeshPro vào Action Prompt TMP Text.",
                this);
        }

        if (lockPromptPanel == null)
        {
            Debug.LogWarning(
                "[Interactor] Chưa gán Pnl_LockPrompt. Kéo panel vào Lock Prompt UI trong Inspector.",
                this);
        }

        if (lockPromptTMPText == null && lockPromptLegacyText == null)
        {
            Debug.LogWarning(
                "[Interactor] Chưa gán Text trong Pnl_LockPrompt. Kéo TextMeshPro vào Lock Prompt TMP Text.",
                this);
        }

        if (actionPromptTMPText != null)
            actionPromptTMPDefaultColor = actionPromptTMPText.color;
        if (actionPromptLegacyText != null)
            actionPromptLegacyDefaultColor = actionPromptLegacyText.color;

        SetLockPromptVisible(false);

        SetPuzzleActionPromptVisible(false);
    }

    private void ResolveLockPromptReferences()
    {
        if (lockPromptPanel == null)
        {
            Transform[] sceneTransforms = FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (Transform sceneTransform in sceneTransforms)
            {
                if (sceneTransform.name == "Pnl_LockPrompt")
                {
                    lockPromptPanel = sceneTransform.gameObject;
                    break;
                }
            }
        }

        if (lockPromptPanel == null)
            return;

        if (lockPromptTMPText == null)
            lockPromptTMPText = lockPromptPanel.GetComponentInChildren<TMP_Text>(true);

        if (lockPromptLegacyText == null)
            lockPromptLegacyText = lockPromptPanel.GetComponentInChildren<UnityEngine.UI.Text>(true);
    }

    void Reset()
    {
        FindReferences();
    }

    private void OnDisable()
    {
        SetPuzzleActionPromptVisible(false);
        SetLockPromptVisible(false);

        if (heldCarryable != null)
        {
            heldCarryable.Drop();
            heldCarryable = null;
        }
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
        if (puzzleActionFeedbackTimer > 0f)
        {
            puzzleActionFeedbackTimer = Mathf.Max(0f, puzzleActionFeedbackTimer - Time.deltaTime);
            if (puzzleActionFeedbackTimer <= 0f)
                puzzleActionFeedback = string.Empty;
        }

        if (lockPromptFeedbackTimer > 0f)
        {
            lockPromptFeedbackTimer = Mathf.Max(0f, lockPromptFeedbackTimer - Time.deltaTime);
            if (lockPromptFeedbackTimer <= 0f)
                lockPromptMessage = string.Empty;
        }

        currentPrompt = string.Empty;
        puzzleActionPrompt = string.Empty;
        isPuzzleActionPromptVisible = false;
        isLockPromptVisible = false;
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

        if (heldCarryable != null)
        {
            if (Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0))
            {
                heldCarryable.Drop();
                heldCarryable = null;
            }
            else
            {
                currentPrompt = "Nhả chuột trái để thả đồ vật";
                isLookingAtInteractable = true;
            }
        }

        // Không chạy các tương tác khác trong khi đang cầm đồ vật.
        if (heldCarryable == null)
        {
            // Xử lý mục tiêu mỗi frame, không phụ thuộc feedback đang hiển thị.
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
            DraggableChair targetChair = target.chair;
            CarryableObject targetCarryable = target.carryable;
            DoorScript.Door targetDoor = target.door;
            IInteractable targetInteractable = target.interactable;
            RaycastHit targetHit = target.hit;
            InteractionContext interactionContext = CreateInteractionContext(targetHit.transform);

            CabinetDoorInteraction targetCabinet = FindNearestCabinet();
            bool hasTargetInteraction = targetInteractable != null
                && targetInteractable.TryGetInteraction(
                    interactionContext,
                    out _,
                    out _);

            isLookingAtInteractable =
                (targetChair != null && targetChair.canBeDragged)
                || targetCarryable != null
                || hasTargetInteraction
                || targetDoor != null
                || (targetCabinet != null
                    && targetChair == null
                    && !hasTargetInteraction
                    && targetDoor == null);

            // --- XỬ LÝ TƯƠNG TÁC ---

            // 1. XỬ LÝ GHẾ KÉO ĐƯỢC
            if (targetChair != null && targetChair.canBeDragged)
            {
                currentPrompt = "HOLD [LEFT CLICK] + MOVE TO DRAG CHAIR";
                if (IsActionPromptChair(targetChair))
                {
                    puzzleActionPrompt = currentPrompt + "\nUSE [SPACE] TO CLIMB";
                    isPuzzleActionPromptVisible = true;
                }

                if (Input.GetMouseButtonDown(0))
                {
                    targetChair.BeginDrag(playerCamera, transform, targetHit.distance, targetHit.point);
                }
            }
            // Tương tác dùng chung lấy prompt, input và hành động từ IInteractable.
            else if (targetInteractable != null
                     && targetInteractable.TryGetInteraction(
                         interactionContext,
                         out string interactionPrompt,
                         out InteractionInputType interactionInput))
            {
                currentPrompt = FormatInteractionPrompt(interactionPrompt, interactionInput);
                if (targetInteractable is CoasterSlot || targetInteractable is KeyItem)
                {
                    puzzleActionPrompt = currentPrompt;
                    isPuzzleActionPromptVisible = true;
                }

                if (IsInteractionInputPressed(interactionInput))
                    ExecuteInteraction(targetInteractable, interactionContext);
            }
            // 3. XỬ LÝ ĐỒ CÓ THỂ CẦM
            else if (targetCarryable != null)
            {
                currentPrompt = "Giữ chuột trái để cầm";

                if (Input.GetMouseButtonDown(0) && targetCarryable.BeginCarry(playerCamera))
                    heldCarryable = targetCarryable;
            }
            // 4. XỬ LÝ CỬA (Phím E)
            else if (targetDoor != null)
            {
                bool isKnob = targetHit.transform != null && targetDoor.IsKnob(targetHit.transform);

                // Kiểm tra chìa khóa theo nhiều ID (giống logic trong Door.Interact)
                bool playerHasKey = inventory != null
                    && inventory.HasExactKey(targetDoor.requiredKeyId);

                if (targetDoor.isLocked)
                {
                    if (isKnob)
                    {
                        if (playerHasKey)
                        {
                            lockPromptFeedbackTimer = 0f;
                            lockPromptMessage = string.Empty;
                            currentPrompt = $"[{interactKey}] Dùng chìa khóa mở cửa";
                        }
                        else
                        {
                            currentPrompt = string.Empty;
                            lockPromptMessage = "IT'S LOCKED";
                            isLockPromptVisible = true;
                        }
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

                bool canOpenDoor = !targetDoor.open
                    && (!targetDoor.isLocked || playerHasKey)
                    && (!targetDoor.isLocked || !targetDoor.requireKnobInteraction || isKnob);
                if (canOpenDoor)
                {
                    currentPrompt = string.Empty;
                    puzzleActionPrompt = $"PRESS [{interactKey}] TO OPEN DOOR";
                    isPuzzleActionPromptVisible = true;
                }

                if (Input.GetKeyDown(interactKey))
                {
                    bool opened = targetDoor.Interact(inventory, isKnob, out string msg);
                    if (targetDoor.isLocked && !playerHasKey)
                    {
                        lockPromptMessage = msg;
                        lockPromptFeedbackTimer = 2.5f;
                        isLockPromptVisible = true;
                    }
                    else if (opened)
                    {
                        ShowActionPromptFeedback("THE DOOR IS OPEN!", Color.green);
                    }
                    else
                    {
                        ShowFeedback(msg);
                    }
                }
            }
            // Tủ dùng vùng khoảng cách; Interactor vẫn là nơi duy nhất đọc input và hiện prompt.
            else if (targetCabinet != null
                     && targetCabinet.TryGetInteraction(
                         CreateInteractionContext(null),
                         out string cabinetPrompt,
                         out InteractionInputType cabinetInput))
            {
                currentPrompt = FormatInteractionPrompt(cabinetPrompt, cabinetInput);

                if (IsInteractionInputPressed(cabinetInput))
                    ExecuteInteraction(targetCabinet, CreateInteractionContext(null));
            }
        }

        bool showPuzzleFeedback = puzzleActionFeedbackTimer > 0f
            && !string.IsNullOrEmpty(puzzleActionFeedback);
        if (showPuzzleFeedback)
        {
            puzzleActionPrompt = puzzleActionFeedback;
            isPuzzleActionPromptVisible = true;
        }

        if (lockPromptFeedbackTimer > 0f && !string.IsNullOrEmpty(lockPromptMessage))
        {
            isLockPromptVisible = true;
        }

        // Cập nhật Text UI Canvas nếu có
        if (promptText != null)
        {
            bool showRegularPrompt = !string.IsNullOrEmpty(currentPrompt)
                && !isPuzzleActionPromptVisible
                && !isLockPromptVisible;
            promptText.gameObject.SetActive(showRegularPrompt);
            promptText.text = currentPrompt;
        }

        UpdatePuzzleActionPromptUI();
        UpdateLockPromptUI();

        if (feedbackText != null)
        {
            bool showFeedback = !string.IsNullOrEmpty(currentFeedback);
            feedbackText.gameObject.SetActive(showFeedback);
            feedbackText.text = currentFeedback;
            feedbackText.color = GetFeedbackColor();
        }

        if (feedbackTMPText != null)
        {
            bool showFeedback = !string.IsNullOrEmpty(currentFeedback);
            feedbackTMPText.gameObject.SetActive(showFeedback);
            feedbackTMPText.text = currentFeedback;
            feedbackTMPText.color = GetFeedbackColor();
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
            if (TryResolveHit(hit, out InteractionTarget target, false, false))
                return target;
        }

        return default;
    }

    private bool TryResolveHit(
        RaycastHit hit,
        out InteractionTarget target,
        bool allowDoor = true,
        bool allowAimAssist = true)
    {
        target = default;
        Transform hitTransform = hit.transform;
        InteractionContext context = CreateInteractionContext(hitTransform);

        // Giữ nguyên thứ tự ưu tiên tương tác hiện tại.
        if (!allowAimAssist && IsKeyObject(hitTransform))
        {
            return false;
        }

        if (IsKeyObject(hitTransform))
        {
            KeyItem keyItem = hitTransform.GetComponent<KeyItem>()
                              ?? hitTransform.GetComponentInParent<KeyItem>()
                              ?? hitTransform.GetComponentInChildren<KeyItem>()
                              ?? hitTransform.gameObject.AddComponent<KeyItem>();

            if (keyItem != null)
            {
                target.interactable = keyItem;
                target.hit = hit;
                return true;
            }
        }

        IInteractable interactable = hitTransform.GetComponent<PaperPuzzleInteraction>()
                                     ?? hitTransform.GetComponentInParent<PaperPuzzleInteraction>()
                                     ?? hitTransform.GetComponentInChildren<PaperPuzzleInteraction>();
        if (interactable != null
            && interactable.TryGetInteraction(context, out _, out _))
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
        if (puzzleSlot != null
            && puzzleSlot.TryGetInteraction(context, out _, out _))
        {
            target.interactable = puzzleSlot;
            target.hit = hit;
            return true;
        }

        DoorScript.Door door = hitTransform.GetComponent<DoorScript.Door>()
                               ?? hitTransform.GetComponentInParent<DoorScript.Door>();
        if (allowDoor
            && door != null
            && door.IsKnob(hitTransform))
        {
            target.door = door;
            target.hit = hit;
            return true;
        }

        ChestInteraction chest = hitTransform.GetComponent<ChestInteraction>()
                                 ?? hitTransform.GetComponentInParent<ChestInteraction>();
        if (chest != null)
        {
            if (chest.TryGetInteraction(context, out _, out _))
            {
                target.interactable = chest;
                target.hit = hit;
                return true;
            }
        }

        CoasterSlot coasterSlot = hitTransform.GetComponent<CoasterSlot>()
                                  ?? hitTransform.GetComponentInParent<CoasterSlot>();
        if (coasterSlot != null
            && coasterSlot.TryGetInteraction(context, out _, out _))
        {
            target.interactable = coasterSlot;
            target.hit = hit;
            return true;
        }

        CarryableObject carryable = hitTransform.GetComponent<CarryableObject>()
                                    ?? hitTransform.GetComponentInParent<CarryableObject>();
        if (carryable != null && carryable.isActiveAndEnabled)
        {
            target.carryable = carryable;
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
        rectTransform.sizeDelta = Vector2.one * GetCurrentReticleSize();
        reticleImage.enabled = currentIcon != null;
    }

    private float GetCurrentReticleSize()
    {
        return isLookingAtInteractable && handIcon != null
            ? handReticleSize
            : dotReticleSize;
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

    private InteractionContext CreateInteractionContext(Transform hitTransform)
    {
        return new InteractionContext(hitTransform, inventory, heldPuzzle);
    }

    public bool TryGetCarryObstruction(out Vector3 obstructionNormal)
    {
        if (heldCarryable != null && heldCarryable.IsMovementBlockedByObstacle)
        {
            obstructionNormal = heldCarryable.ObstructionNormal;
            return true;
        }

        obstructionNormal = Vector3.zero;
        return false;
    }

    private void ExecuteInteraction(IInteractable interactable, InteractionContext context)
    {
        InteractionResult result = interactable.Interact(context);

        if (result.HasHeldItemChange)
        {
            heldPuzzle = result.HeldItem;
            if (heldPuzzle != null)
                heldPuzzle.SetActive(false);
        }

        if (!string.IsNullOrEmpty(result.Feedback))
        {
            if (interactable is CoasterSlot || interactable is KeyItem)
            {
                ShowActionPromptFeedback(result.Feedback, Color.green);
            }
            else
            {
                ShowFeedback(result.Feedback);
            }
        }
    }

    public void ShowActionPromptFeedback(string message, Color color, float duration = 2.5f)
    {
        puzzleActionFeedback = message;
        puzzleActionFeedbackTimer = duration;
        puzzleActionFeedbackColor = color;
    }

    private void UpdatePuzzleActionPromptUI()
    {
        SetPuzzleActionPromptVisible(isPuzzleActionPromptVisible);
        bool showSuccessFeedback = puzzleActionFeedbackTimer > 0f
            && !string.IsNullOrEmpty(puzzleActionFeedback)
            && puzzleActionPrompt == puzzleActionFeedback;

        if (actionPromptTMPText != null)
        {
            actionPromptTMPText.text = puzzleActionPrompt;
            actionPromptTMPText.gameObject.SetActive(isPuzzleActionPromptVisible);
            actionPromptTMPText.color = showSuccessFeedback
                ? puzzleActionFeedbackColor
                : actionPromptTMPDefaultColor;
        }

        if (actionPromptLegacyText != null)
        {
            actionPromptLegacyText.text = puzzleActionPrompt;
            actionPromptLegacyText.gameObject.SetActive(isPuzzleActionPromptVisible);
            actionPromptLegacyText.color = showSuccessFeedback
                ? puzzleActionFeedbackColor
                : actionPromptLegacyDefaultColor;
        }
    }

    private void UpdateLockPromptUI()
    {
        SetLockPromptVisible(isLockPromptVisible);

        if (lockPromptTMPText != null)
        {
            lockPromptTMPText.text = lockPromptMessage;
            lockPromptTMPText.gameObject.SetActive(isLockPromptVisible);
        }

        if (lockPromptLegacyText != null)
        {
            lockPromptLegacyText.text = lockPromptMessage;
            lockPromptLegacyText.gameObject.SetActive(isLockPromptVisible);
        }
    }

    private void SetPuzzleActionPromptVisible(bool isVisible)
    {
        if (actionPromptPanel != null && actionPromptPanel.activeSelf != isVisible)
        {
            actionPromptPanel.SetActive(isVisible);
        }
    }

    private void SetLockPromptVisible(bool isVisible)
    {
        if (lockPromptPanel != null && lockPromptPanel.activeSelf != isVisible)
        {
            lockPromptPanel.SetActive(isVisible);
        }
    }

    private bool IsActionPromptChair(DraggableChair chair)
    {
        if (chair == null)
            return false;

        if (actionPromptChair != null)
            return chair == actionPromptChair;

        Transform current = chair.transform;
        while (current != null)
        {
            if (current.name == "GheTuongTac1")
                return true;

            current = current.parent;
        }

        return false;
    }

    private string FormatInteractionPrompt(string prompt, InteractionInputType inputType)
    {
        switch (inputType)
        {
            case InteractionInputType.LeftMouse:
                return $"[LEFT CLICK] {prompt}";
            case InteractionInputType.PickupKey:
                return $"[{pickupKey}] {prompt}";
            case InteractionInputType.InteractKey:
                return $"[{interactKey}] {prompt}";
            default:
                return prompt;
        }
    }

    public void ShowFeedback(string msg, float duration = 2.5f)
    {
        currentFeedback = msg;
        feedbackTimer = duration;
        Color feedbackColor = GetFeedbackColor();

        if (feedbackText != null)
        {
            feedbackText.color = feedbackColor;
        }

        if (feedbackTMPText != null)
        {
            feedbackTMPText.color = feedbackColor;
        }

        Debug.Log($"[Interactor] {msg}");
    }

    private Color GetFeedbackColor()
    {
        return currentFeedback.Contains("Đã")
            ? Color.green
            : new Color(1f, 0.4f, 0.4f);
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
        if (promptText == null
            && !isPuzzleActionPromptVisible
            && !isLockPromptVisible
            && !string.IsNullOrEmpty(currentPrompt))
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
        if (feedbackText == null
            && feedbackTMPText == null
            && !string.IsNullOrEmpty(currentFeedback))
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
        float currentReticleSize = GetCurrentReticleSize();
        Rect destination = new Rect(
            centerX - currentReticleSize * 0.5f,
            centerY - currentReticleSize * 0.5f,
            currentReticleSize,
            currentReticleSize);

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
    /// Nhận diện theo Component KeyItem hoặc tên GameObject chứa "key"/"clef".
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

        // 2. Kiểm tra Tên đối tượng hoặc tên root chứa "key"/"clef"
        string objName  = t.name.ToLowerInvariant();
        string rootName = (t.root != null) ? t.root.name.ToLowerInvariant() : string.Empty;
        if (objName.Contains("key")
            || rootName.Contains("key")
            || objName.Contains("clef")
            || rootName.Contains("clef"))
            return true;

        return false;
    }
}
