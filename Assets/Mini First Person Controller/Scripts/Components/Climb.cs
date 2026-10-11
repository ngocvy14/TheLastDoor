using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class Climb : MonoBehaviour
{
    public enum ClimbTrigger
    {
        JumpOrCustomKey, // Mặc định: Bấm Space HOẶC bấm E đều leo được
        CustomKeyOnly,   // Chỉ dùng phím riêng (mặc định E)
        JumpButtonOnly,  // Chỉ dùng phím Jump (mặc định Space)
        AutoWhenMoving,  // Tự động leo khi đi tới sát vật cản
        All              // Space, E, hoặc đi tới đều leo được
    }

    [Header("Trigger Settings")]
    [Tooltip("Cách thức kích hoạt leo lên vật cản.")]
    public ClimbTrigger trigger = ClimbTrigger.JumpOrCustomKey;

    [Tooltip("Phím kích hoạt nếu dùng CustomKey (mặc định E).")]
    public KeyCode customClimbKey = KeyCode.E;

    [Tooltip("Tag đánh dấu các vật thể luôn có thể leo (mặc định 'CoTheTreo'). Vật thể có tag này sẽ được ưu tiên và nới rộng độ cao tối đa lên 2.5m.")]
    public string climbableTag = "CoTheTreo";

    [Tooltip("Cho phép leo khi đang ở trên không (sau khi nhảy lên mép).")]
    public bool allowMidAirClimb = true;

    [Header("Climb Limits")]
    [Tooltip("Độ cao tối thiểu của vật cản để leo (mét) - ghế thấp từ 0.15m.")]
    [Range(0.1f, 1f)]
    public float minClimbHeight = 0.15f;

    [Tooltip("Độ cao tối đa của vật cản có thể leo (mét) - ví dụ ghế cao, bàn, bục gỗ.")]
    [Range(0.5f, 3.0f)]
    public float maxClimbHeight = 1.6f;

    [Tooltip("Khoảng cách tối đa từ nhân vật tới vật cản để nhận diện leo.")]
    [Range(0.3f, 2.5f)]
    public float reachDistance = 1.2f;

    [Tooltip("Thời gian hoàn thành một lần leo (giây). Khuyên dùng từ 0.6s - 0.9s để có cảm giác leo thật nhất.")]
    [Range(0.2f, 2.5f)]
    public float climbDuration = 0.7f;

    [Tooltip("Tỷ lệ thời gian kéo người lên theo chiều dọc (0.55 = 55% thời gian đầu kéo người lên, 45% thời gian sau bước chân tới).")]
    [Range(0.3f, 0.8f)]
    public float pullUpRatio = 0.55f;

    [Tooltip("Độ nhấc người vượt qua mép vật cản (mét) trong lúc kéo lên để tạo cảm giác rướn người và tránh vấp mép.")]
    [Range(0.0f, 0.25f)]
    public float crestHeight = 0.08f;

    [Header("Layers & Debug")]
    [Tooltip("Layer của các vật cản có thể leo (mặc định kiểm tra mọi layer trừ Player/Ignore Raycast).")]
    public LayerMask obstacleLayers = ~0;

    [Tooltip("In thông báo hướng dẫn vào Console khi bấm phím để dễ dàng kiểm tra.")]
    public bool showDebugLogs = true;

    [Header("Audio (Tùy chọn)")]
    public AudioSource audioSource;
    public AudioClip climbSound;

    [Header("References (Tự động nhận diện)")]
    public FirstPersonMovement movement;
    public Jump jump;
    public GroundCheck groundCheck;
    public Rigidbody rb;
    public CapsuleCollider playerCollider;

    /// <summary> Đang trong quá trình leo </summary>
    public bool IsClimbing { get; private set; }

    /// <summary> Sự kiện bắt đầu và kết thúc leo </summary>
    public event System.Action ClimbStart;
    public event System.Action ClimbEnd;

    // Biến lưu vị trí đích tạm thời để vẽ Gizmos
    private Vector3 debugTargetPosition;
    private bool debugHasTarget;
    private Vector3 debugBoxCenter;
    private Vector3 debugBoxSize;
    private Quaternion debugBoxRot;

    void Reset()
    {
        FindReferences();
    }

    void Awake()
    {
        FindReferences();
    }

    void FindReferences()
    {
        if (!movement) movement = GetComponent<FirstPersonMovement>() ?? GetComponentInParent<FirstPersonMovement>() ?? GetComponentInChildren<FirstPersonMovement>();
        if (!jump) jump = GetComponent<Jump>() ?? GetComponentInParent<Jump>() ?? GetComponentInChildren<Jump>();
        if (!groundCheck) groundCheck = (transform.parent ?? transform).GetComponentInChildren<GroundCheck>();
        if (!rb) rb = GetComponent<Rigidbody>() ?? GetComponentInParent<Rigidbody>() ?? GetComponentInChildren<Rigidbody>();
        if (!playerCollider) playerCollider = GetComponent<CapsuleCollider>() ?? GetComponentInParent<CapsuleCollider>() ?? GetComponentInChildren<CapsuleCollider>();
        if (!audioSource) audioSource = GetComponentInChildren<AudioSource>();
    }

    void Update()
    {
        if (IsClimbing) return;

        // Kiểm tra điều kiện ở trên không
        if (!allowMidAirClimb && groundCheck != null && !groundCheck.isGrounded)
        {
            debugHasTarget = false;
            return;
        }

        // Kiểm tra xem phía trước có vật cản leo được không
        bool canClimb = TryDetectObstacle(out Vector3 targetPosition, out string debugReason);
        debugHasTarget = canClimb;
        debugTargetPosition = targetPosition;

        // Kiểm tra input của người chơi
        bool jumpPressed = Input.GetButtonDown("Jump");
        bool customKeyPressed = Input.GetKeyDown(customClimbKey);
        bool movingForward = Input.GetAxisRaw("Vertical") > 0.5f;

        bool isAttemptingClimb = false;
        switch (trigger)
        {
            case ClimbTrigger.JumpOrCustomKey:
                isAttemptingClimb = jumpPressed || customKeyPressed;
                break;
            case ClimbTrigger.CustomKeyOnly:
                isAttemptingClimb = customKeyPressed;
                break;
            case ClimbTrigger.JumpButtonOnly:
                isAttemptingClimb = jumpPressed;
                break;
            case ClimbTrigger.AutoWhenMoving:
                isAttemptingClimb = movingForward;
                break;
            case ClimbTrigger.All:
                isAttemptingClimb = jumpPressed || customKeyPressed || movingForward;
                break;
        }

        // Nếu người chơi chủ động bấm phím nhưng chưa leo được -> in log hướng dẫn
        if ((customKeyPressed || jumpPressed) && !canClimb && showDebugLogs)
        {
            Debug.LogWarning($"[Climb] Bạn bấm phím leo nhưng không thể leo vì: {debugReason}");
        }

        if (isAttemptingClimb && canClimb)
        {
            StartCoroutine(ClimbRoutine(targetPosition));
        }
    }

    /// <summary>
    /// Quét tìm bề mặt vật cản (ghế, bàn, bục) và kiểm tra vị trí tiếp đất an toàn
    /// </summary>
    public bool TryDetectObstacle(out Vector3 targetPosition, out string failReason)
    {
        targetPosition = Vector3.zero;
        failReason = string.Empty;

        // Vị trí chân của người chơi
        Vector3 feetPos = transform.position;
        if (playerCollider != null)
        {
            feetPos = new Vector3(transform.position.x, playerCollider.bounds.min.y, transform.position.z);
        }

        float radius = playerCollider != null ? playerCollider.radius : 0.3f;
        float height = playerCollider != null ? playerCollider.height : 1.8f;

        // Hướng nhìn ngang phẳng của người chơi
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (flatForward.sqrMagnitude < 0.001f)
            flatForward = transform.forward;

        // --- PHƯƠNG PHÁP 1: VÙNG QUÉT KHỐI HỘP (OverlapBox) ---
        float boxLength = reachDistance;
        float boxHeight = Mathf.Max(maxClimbHeight, 2.5f);
        float boxWidth = Mathf.Max(radius * 2f, 0.7f);

        Vector3 boxCenter = feetPos + flatForward * (boxLength * 0.5f) + Vector3.up * (boxHeight * 0.5f);
        Vector3 halfExtents = new Vector3(boxWidth * 0.5f, boxHeight * 0.5f, boxLength * 0.5f);
        Quaternion boxRotation = Quaternion.LookRotation(flatForward);

        debugBoxCenter = boxCenter;
        debugBoxSize = halfExtents * 2f;
        debugBoxRot = boxRotation;

        Collider[] nearbyColliders = Physics.OverlapBox(boxCenter, halfExtents, boxRotation, obstacleLayers, QueryTriggerInteraction.Ignore);

        Collider bestObstacle = null;
        float bestDistance = float.MaxValue;
        bool bestIsTagged = false;

        Collider nearestRejected = null;
        float rejectedHeight = 0f;
        float nearestRejectedDist = float.MaxValue;

        foreach (var col in nearbyColliders)
        {
            if (IsPlayerCollider(col)) continue;

            bool isTagged = IsClimbableTag(col);

            // Giới hạn độ cao: nếu có tag CoTheTreo thì nới rộng lên 2.5m
            float allowedMin = isTagged ? 0.05f : minClimbHeight;
            float allowedMax = isTagged ? Mathf.Max(maxClimbHeight, 2.5f) : maxClimbHeight;

            // Đỉnh của Collider
            float topY = col.bounds.max.y;
            float obstacleHeight = topY - feetPos.y;

            float dist = Vector3.Distance(feetPos, col.ClosestPoint(feetPos));

            if (obstacleHeight >= allowedMin && obstacleHeight <= allowedMax)
            {
                // Ưu tiên vật thể có Tag CoTheTreo hoặc gần hơn
                if (!bestIsTagged && isTagged)
                {
                    bestObstacle = col;
                    bestDistance = dist;
                    bestIsTagged = true;
                }
                else if ((isTagged == bestIsTagged) && dist < bestDistance)
                {
                    bestDistance = dist;
                    bestObstacle = col;
                }
            }
            else
            {
                if (dist < nearestRejectedDist)
                {
                    nearestRejectedDist = dist;
                    nearestRejected = col;
                    rejectedHeight = obstacleHeight;
                }
            }
        }

        // --- PHƯƠNG PHÁP 2 (Bổ trợ): BẮN TIA TỪ TÂM NGƯỜI CHƠI ---
        if (bestObstacle == null)
        {
            float[] checkHeights = new float[] { 0.15f, 0.25f, 0.35f, 0.45f, 0.6f, 0.8f, 1.1f, 1.4f };
            foreach (float h in checkHeights)
            {
                Vector3 rayOrigin = feetPos + Vector3.up * h;
                RaycastHit[] hits = Physics.RaycastAll(rayOrigin, flatForward, reachDistance, obstacleLayers, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (var hit in hits)
                {
                    if (IsPlayerCollider(hit.collider)) continue;

                    bool isTagged = IsClimbableTag(hit.collider);
                    float allowedMin = isTagged ? 0.05f : minClimbHeight;
                    float allowedMax = isTagged ? Mathf.Max(maxClimbHeight, 2.5f) : maxClimbHeight;

                    float topY = hit.collider.bounds.max.y;
                    float obsH = topY - feetPos.y;
                    if (obsH >= allowedMin && obsH <= allowedMax)
                    {
                        bestObstacle = hit.collider;
                        break;
                    }
                }

                if (bestObstacle != null) break;
            }
        }

        if (bestObstacle == null)
        {
            if (nearestRejected != null)
            {
                failReason = $"Đã phát hiện '{nearestRejected.name}' nhưng độ cao của Collider là {rejectedHeight:F2}m (nằm ngoài giới hạn [{minClimbHeight:F2}m - {maxClimbHeight:F2}m]). Hãy kéo mặt trên của Box Collider hạ xuống thấp hơn hoặc tăng Max Climb Height!";
            }
            else
            {
                failReason = $"Không tìm thấy vật cản nào phù hợp phía trước trong phạm vi {reachDistance}m.";
            }
            return false;
        }

        // --- XÁC ĐỊNH ĐIỂM TIẾP ĐẤT TRÊN MẶT GHẾ ---
        float seatTopY = bestObstacle.bounds.max.y;

        // Vị trí ngang: ưu tiên điểm đặt chân nằm trên mặt ngồi
        Vector3 seatCenter = bestObstacle.bounds.center;
        Vector3 landingPos = new Vector3(seatCenter.x, seatTopY + 0.02f, seatCenter.z);

        // Giới hạn cự ly nhảy không quá xa người chơi
        Vector3 playerToLanding = landingPos - feetPos;
        playerToLanding.y = 0;
        if (playerToLanding.magnitude > reachDistance * 0.8f)
        {
            landingPos = feetPos + flatForward * (reachDistance * 0.5f);
            landingPos.y = seatTopY + 0.02f;
        }

        // Thử bắn tia xuống tại vị trí landingPos để lấy đúng bề mặt chính xác nếu có thể
        Vector3 rayDownStart = new Vector3(landingPos.x, seatTopY + 0.2f, landingPos.z);
        if (Physics.Raycast(rayDownStart, Vector3.down, out RaycastHit downHit, 0.5f, obstacleLayers, QueryTriggerInteraction.Ignore))
        {
            if (!IsPlayerCollider(downHit.collider))
            {
                landingPos.y = downHit.point.y + 0.02f;
            }
        }

        // Kiểm tra xem phía trên điểm tiếp đất có đủ không gian đứng không (không bị vướng trần/tường)
        Vector3 p1 = landingPos + Vector3.up * (radius + 0.05f);
        Vector3 p2 = landingPos + Vector3.up * Mathf.Max(radius + 0.1f, height - radius);

        Collider[] overlaps = Physics.OverlapCapsule(p1, p2, radius * 0.7f, obstacleLayers, QueryTriggerInteraction.Ignore);
        foreach (var col in overlaps)
        {
            if (!IsPlayerCollider(col) && !IsSameObstacle(col, bestObstacle))
            {
                failReason = $"Không đủ chỗ đứng trên ghế (bị vướng bởi '{col.name}').";
                return false;
            }
        }

        float feetToPivotY = transform.position.y - feetPos.y;
        targetPosition = new Vector3(landingPos.x, landingPos.y + feetToPivotY, landingPos.z);
        return true;
    }

    private bool IsClimbableTag(Collider col)
    {
        if (string.IsNullOrEmpty(climbableTag)) return false;
        return col.CompareTag(climbableTag) || (col.transform.root != null && col.transform.root.CompareTag(climbableTag));
    }

    private IEnumerator ClimbRoutine(Vector3 targetPosition)
    {
        IsClimbing = true;
        ClimbStart?.Invoke();

        if (climbSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(climbSound);
        }

        bool prevMovement = movement != null && movement.enabled;
        bool prevJump = jump != null && jump.enabled;
        bool prevKinematic = rb != null && rb.isKinematic;

        // Vô hiệu hóa di chuyển và nhảy trong lúc leo để không bị giật vật lý
        if (movement != null) movement.enabled = false;
        if (jump != null) jump.enabled = false;

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
#endif
            rb.isKinematic = true;
        }

        Vector3 startPos = transform.position;

        // Phân chia 2 giai đoạn chuyển động:
        // Giai đoạn 1: Kéo người lên theo phương thẳng đứng sát mép vật cản (Pull Up)
        // Giai đoạn 2: Bước chân chồm lên bề mặt và tiếp đất ổn định (Step Onto Surface)
        float phase1Duration = Mathf.Max(0.02f, climbDuration * pullUpRatio);
        float phase2Duration = Mathf.Max(0.02f, climbDuration * (1f - pullUpRatio));

        // Điểm chuyển tiếp (Midpoint):
        // Trục Y: nhấc người lên ngang mặt bục + crestHeight
        float peakY = Mathf.Max(startPos.y, targetPosition.y) + crestHeight;

        // Trục XZ: người áp sát mép (tiến khoảng 25% cự ly ngang tới điểm đích)
        Vector3 startHorizontal = new Vector3(startPos.x, 0f, startPos.z);
        Vector3 targetHorizontal = new Vector3(targetPosition.x, 0f, targetPosition.z);
        Vector3 midHorizontal = Vector3.Lerp(startHorizontal, targetHorizontal, 0.25f);
        Vector3 midPos = new Vector3(midHorizontal.x, peakY, midHorizontal.z);

        // --- GIAI ĐOẠN 1: KÉO NGƯỜI LÊN (PULL UP) ---
        float elapsed = 0f;
        while (elapsed < phase1Duration)
        {
            float t = elapsed / phase1Duration;
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(startPos, midPos, smooth);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = midPos;

        // --- GIAI ĐOẠN 2: BƯỚC / CHỒM LÊN BỀ MẶT (STEP OVER) ---
        elapsed = 0f;
        while (elapsed < phase2Duration)
        {
            float t = elapsed / phase2Duration;
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(midPos, targetPosition, smooth);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPosition;

        // Khôi phục trạng thái vật lý và điều khiển
        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.isKinematic = prevKinematic;
        }

        if (movement != null) movement.enabled = prevMovement;
        if (jump != null) jump.enabled = prevJump;

        IsClimbing = false;
        ClimbEnd?.Invoke();
    }

    private bool IsPlayerCollider(Collider col)
    {
        if (col == null) return false;
        return col == playerCollider || col.transform.IsChildOf(transform) || col.transform == transform;
    }

    private bool IsSameObstacle(Collider col, Collider obstacleCol)
    {
        if (col == null) return false;
        if (obstacleCol != null && (col == obstacleCol || col.transform.IsChildOf(obstacleCol.transform) || col.transform.root == obstacleCol.transform.root))
            return true;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        // Vẽ vùng quét OverlapBox trong Scene view
        Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.4f);
        if (debugBoxSize != Vector3.zero)
        {
            Matrix4x4 oldMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(debugBoxCenter, debugBoxRot, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, debugBoxSize);
            Gizmos.matrix = oldMatrix;
        }

        if (debugHasTarget)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(debugTargetPosition, 0.15f);
        }
    }
}
