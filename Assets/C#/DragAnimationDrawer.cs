using UnityEngine;

[DisallowMultipleComponent]
public class DragAnimationDrawer : MonoBehaviour
{
    public enum DrawerPart
    {
        None,
        Top,
        Bottom
    }

    public enum DragAxis
    {
        [Tooltip("Kéo chuột Lên / Xuống.")]
        MouseY,
        [Tooltip("Kéo chuột Trái / Phải.")]
        MouseX,
        [Tooltip("Kết hợp cả hai trục chuột.")]
        Both
    }

    [Header("Drawer References (Tự động tìm kiếm nếu để trống)")]
    [Tooltip("Animator điều khiển ngăn kéo (nằm trên đối tượng này hoặc con).")]
    public Animator animator;

    [Tooltip("Transform của Ngăn Trên (NganTren).")]
    public Transform nganTren;

    [Tooltip("Transform của Ngăn Dưới (NganDuoi).")]
    public Transform nganDuoi;

    [Header("Drag & Movement Settings")]
    [Tooltip("Trục rê chuột để kéo ngăn kéo.")]
    public DragAxis dragAxis = DragAxis.MouseY;

    [Tooltip("Độ nhạy khi rê chuột (số càng lớn kéo càng nhanh).")]
    [Range(0.01f, 0.5f)]
    public float dragSensitivity = 0.08f;

    [Tooltip("Đảo chiều kéo chuột (mặc định: kéo chuột xuống/về sau = mở ngăn kéo ra).")]
    public bool invertDrag = false;

    [Header("Animation Settings")]
    [Tooltip("Tên State hoặc Clip trong Animator cho Ngăn Kéo Trên (ví dụ: 'Take 001' hoặc 'NganTren').")]
    public string topAnimationName = "Take 001";

    [Tooltip("Tên State hoặc Clip trong Animator cho Ngăn Kéo Dưới (ví dụ: 'Take 001' hoặc 'NganDuoi').")]
    public string bottomAnimationName = "Take 001";

    [Tooltip("Layer Index của Animator cho Ngăn Trên (mặc định 0).")]
    public int topLayerIndex = 0;

    [Tooltip("Layer Index của Animator cho Ngăn Dưới (mặc định 0).")]
    public int bottomLayerIndex = 0;

    [Tooltip("Scrub animation theo Normalized Time (Play state từ 0.0 đến 1.0).")]
    public bool driveStateNormalizedTime = true;

    [Header("UI Prompt")]
    [Tooltip("Câu nhắc hiển thị khi rê tâm ngắm vào ngăn kéo.")]
    public string promptText = "Nhấn và rê chuột trái để kéo ngăn kéo";

    [Header("Current Progress (0 = Đóng hoàn toàn, 1 = Mở hết cỡ)")]
    [Range(0f, 1f)] public float topProgress = 0f;
    [Range(0f, 1f)] public float bottomProgress = 0f;

    public bool IsDragging { get; private set; } = false;
    public DrawerPart CurrentDraggingPart { get; private set; } = DrawerPart.None;

    private Vector3 lastMousePos;

    void Awake()
    {
        FindReferences();
        EnsureCollider(nganTren);
        EnsureCollider(nganDuoi);
    }

    void Start()
    {
        FindReferences();
        EnsureCollider(nganTren);
        EnsureCollider(nganDuoi);

        // Tự động nhận diện tên State / Clip thực tế trong Animator nếu cấu hình chưa khớp
        ResolveAnimationStates();

        // Dừng auto-play animation khi vừa Play game và đưa về vị trí đóng (0)
        if (animator != null)
        {
            animator.speed = 0f;
            ResetToClosed();
        }
    }

    void Reset()
    {
        FindReferences();
        EnsureCollider(nganTren);
        EnsureCollider(nganDuoi);
    }

    public void FindReferences()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>() 
                       ?? GetComponentInParent<Animator>() 
                       ?? GetComponentInChildren<Animator>();
        }

        if (nganTren == null)
        {
            nganTren = FindChildRecursive(transform, "ngantren", "tren", "top");
        }

        if (nganDuoi == null)
        {
            nganDuoi = FindChildRecursive(transform, "nganduoi", "duoi", "bottom");
        }
    }

    private Transform FindChildRecursive(Transform parent, params string[] keywords)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child == parent) continue;
            string childName = child.name.ToLowerInvariant();
            foreach (string kw in keywords)
            {
                if (childName.Contains(kw))
                {
                    return child;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Đảm bảo ngăn kéo có Collider để tia Raycast của Interactor có thể bắt trúng.
    /// Nếu chưa có, tự động tạo BoxCollider vừa vặn với kích thước của MeshRenderer.
    /// </summary>
    private void EnsureCollider(Transform target)
    {
        if (target == null) return;

        Collider col = target.GetComponent<Collider>() ?? target.GetComponentInChildren<Collider>();
        if (col == null)
        {
            Renderer rend = target.GetComponent<Renderer>() ?? target.GetComponentInChildren<Renderer>();
            BoxCollider box = target.gameObject.AddComponent<BoxCollider>();
            if (rend != null)
            {
                box.center = target.InverseTransformPoint(rend.bounds.center);
                box.size = rend.bounds.size;
            }
            else
            {
                box.size = new Vector3(0.5f, 0.2f, 0.5f);
            }
            Debug.Log($"[DragAnimationDrawer] Đã tự động tạo BoxCollider cho '{target.name}'.");
        }
    }

    /// <summary>
    /// Tự động kiểm tra và nhận diện tên State / Clip có trong Controller của Animator.
    /// Tránh lỗi do gõ sai tên hoặc tên mặc định "Take 001" của file FBX/GLB.
    /// </summary>
    private void ResolveAnimationStates()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        var clips = animator.runtimeAnimatorController.animationClips;
        if (clips != null && clips.Length > 0)
        {
            bool topValid = HasState(topLayerIndex, topAnimationName) || HasFloatParameter(topAnimationName);
            if (!topValid)
            {
                string detectedName = clips[0].name;
                foreach (var c in clips)
                {
                    if (c.name.Contains("Take") || c.name.ToLower().Contains("open") || c.name.ToLower().Contains("ngan"))
                    {
                        detectedName = c.name;
                        break;
                    }
                }
                Debug.Log($"[DragAnimationDrawer] Tự động liên kết Animation Clip '{detectedName}' cho ngăn kéo.");
                topAnimationName = detectedName;
            }

            bool bottomValid = HasState(bottomLayerIndex, bottomAnimationName) || HasFloatParameter(bottomAnimationName);
            if (!bottomValid)
            {
                bottomAnimationName = topAnimationName;
            }
        }
    }

    /// <summary>
    /// Đặt ngăn kéo về trạng thái đóng hoàn toàn (progress = 0) và dừng animation.
    /// </summary>
    public void ResetToClosed()
    {
        if (animator == null) return;

        topProgress = 0f;
        bottomProgress = 0f;
        animator.speed = 0f;

        if (!string.IsNullOrEmpty(topAnimationName))
        {
            animator.Play(topAnimationName, topLayerIndex, 0f);
        }
        if (!string.IsNullOrEmpty(bottomAnimationName) && bottomAnimationName != topAnimationName)
        {
            animator.Play(bottomAnimationName, bottomLayerIndex, 0f);
        }
        animator.Update(0f);
    }

    /// <summary>
    /// Bắt đầu kéo ngăn kéo khi người chơi nhấn chuột trái vào ngăn kéo.
    /// </summary>
    public bool TryStartDrag(Transform hitTransform)
    {
        DrawerPart part = IdentifyDrawerPart(hitTransform);
        if (part == DrawerPart.None) return false;

        CurrentDraggingPart = part;
        IsDragging = true;
        lastMousePos = Input.mousePosition;

        if (animator != null)
        {
            animator.speed = 0f;
        }

        return true;
    }

    /// <summary>
    /// Cập nhật tiến độ kéo ngăn kéo mỗi frame khi người chơi đang giữ chuột trái.
    /// </summary>
    public void UpdateDrag()
    {
        if (!IsDragging) return;

        // Nếu thả chuột trái -> dừng kéo
        if (!Input.GetMouseButton(0))
        {
            EndDrag();
            return;
        }

        // Lấy delta chuyển động của chuột
        float mouseDelta = 0f;
        float axisY = Input.GetAxis("Mouse Y");
        float axisX = Input.GetAxis("Mouse X");

        if (dragAxis == DragAxis.MouseY || dragAxis == DragAxis.Both)
        {
            mouseDelta += axisY;
        }
        if (dragAxis == DragAxis.MouseX || dragAxis == DragAxis.Both)
        {
            mouseDelta += axisX;
        }

        // Fallback nếu chuột ở chế độ tự do (không lock) hoặc GetAxis = 0
        if (Mathf.Abs(axisY) < 0.0001f && Mathf.Abs(axisX) < 0.0001f)
        {
            Vector3 mouseDeltaPos = Input.mousePosition - lastMousePos;
            if (dragAxis == DragAxis.MouseY || dragAxis == DragAxis.Both)
            {
                mouseDelta += mouseDeltaPos.y * 0.02f;
            }
            if (dragAxis == DragAxis.MouseX || dragAxis == DragAxis.Both)
            {
                mouseDelta += mouseDeltaPos.x * 0.02f;
            }
        }
        lastMousePos = Input.mousePosition;

        // Mặc định: Kéo chuột xuống/về phía sau (mouseDelta < 0) -> tăng độ mở ngăn kéo
        float delta = (invertDrag ? mouseDelta : -mouseDelta) * dragSensitivity;

        if (CurrentDraggingPart == DrawerPart.Top)
        {
            topProgress = Mathf.Clamp01(topProgress + delta);
            ApplyAnimation(DrawerPart.Top, topProgress);
        }
        else if (CurrentDraggingPart == DrawerPart.Bottom)
        {
            bottomProgress = Mathf.Clamp01(bottomProgress + delta);
            ApplyAnimation(DrawerPart.Bottom, bottomProgress);
        }
    }

    /// <summary>
    /// Kết thúc kéo, lưu lại trạng thái mở hiện tại.
    /// </summary>
    public void EndDrag()
    {
        IsDragging = false;
        CurrentDraggingPart = DrawerPart.None;
    }

    /// <summary>
    /// Áp dụng tiến độ (0.0 đến 1.0) vào Animator.
    /// Hỗ trợ cả Float Parameter lẫn Scrub Normalized Time của Animation State.
    /// </summary>
    public void ApplyAnimation(DrawerPart part, float progress)
    {
        if (animator == null) return;

        string animName = (part == DrawerPart.Top) ? topAnimationName : bottomAnimationName;
        int layer = (part == DrawerPart.Top) ? topLayerIndex : bottomLayerIndex;

        if (string.IsNullOrEmpty(animName)) return;

        // 1. Cập nhật Float Parameter nếu Animator có tham số Float này
        if (HasFloatParameter(animName))
        {
            animator.SetFloat(animName, progress);
        }

        // 2. Scrub Normalized Time của Animation State
        if (driveStateNormalizedTime)
        {
            animator.speed = 0f;
            animator.Play(animName, layer, progress);
            animator.Update(0f);
        }
    }

    private bool HasState(int layer, string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName)) return false;
        int hash = Animator.StringToHash(stateName);
        return animator.HasState(layer, hash);
    }

    private bool HasFloatParameter(string paramName)
    {
        if (animator == null || string.IsNullOrEmpty(paramName)) return false;
        foreach (var p in animator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Float && p.name == paramName)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Nhận diện xem người chơi đang ngắm vào Ngăn Trên hay Ngăn Dưới.
    /// </summary>
    public DrawerPart IdentifyDrawerPart(Transform hitTransform)
    {
        if (hitTransform == null) return DrawerPart.None;

        // 1. So sánh trực tiếp với Transform NganTren & NganDuoi
        if (nganTren != null && (hitTransform == nganTren || hitTransform.IsChildOf(nganTren)))
        {
            return DrawerPart.Top;
        }

        if (nganDuoi != null && (hitTransform == nganDuoi || hitTransform.IsChildOf(nganDuoi)))
        {
            return DrawerPart.Bottom;
        }

        // 2. Nhận diện theo tên của GameObject được Raycast trúng
        string hitName = hitTransform.name.ToLowerInvariant();
        if (hitName.Contains("ngantren") || hitName.Contains("ngan_tren") || hitName.Contains("tren") || hitName.Contains("top"))
        {
            return DrawerPart.Top;
        }
        if (hitName.Contains("nganduoi") || hitName.Contains("ngan_duoi") || hitName.Contains("duoi") || hitName.Contains("bottom"))
        {
            return DrawerPart.Bottom;
        }

        // 3. Nếu gắn trực tiếp script lên một trong hai ngăn kéo
        string selfName = gameObject.name.ToLowerInvariant();
        if (selfName.Contains("tren") || selfName.Contains("top"))
        {
            return DrawerPart.Top;
        }
        if (selfName.Contains("duoi") || selfName.Contains("bottom"))
        {
            return DrawerPart.Bottom;
        }

        return DrawerPart.Top;
    }

    void OnDisable()
    {
        if (IsDragging)
        {
            EndDrag();
        }
    }
}
