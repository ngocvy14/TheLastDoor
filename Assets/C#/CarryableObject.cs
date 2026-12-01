using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class CarryableObject : MonoBehaviour
{
    [Header("Carry Settings")]
    [Tooltip("Khoảng cách tối đa của vật trước camera khi đang cầm.")]
    [Min(0.1f)]
    [SerializeField] private float holdDistance = 1.5f;

    [Tooltip("Khoảng cách tối thiểu từ camera đến vật để camera không lọt vào mesh.")]
    [Min(0.1f)]
    [SerializeField] private float minimumCameraDistance = 0.5f;

    [Tooltip("Độ lệch vị trí theo hệ trục của camera.")]
    [SerializeField] private Vector3 localHoldOffset;

    [Tooltip("Độ lệch góc xoay theo hệ trục của camera.")]
    [SerializeField] private Vector3 localHoldEulerAngles;

    [Header("Obstacle Avoidance")]
    [Tooltip("Các layer vật cản. Layer Player và Pickup sẽ tự động bị bỏ qua.")]
    [SerializeField] private LayerMask obstacleLayers = ~0;

    [Tooltip("Bán kính bù cho kích thước vật cầm. Để 0 để tự tính theo collider.")]
    [Min(0f)]
    [SerializeField] private float obstacleClearanceRadius;

    [Tooltip("Khoảng hở thêm với vật cản (mét).")]
    [Min(0f)]
    [SerializeField] private float obstaclePadding = 0.03f;

    [Header("Collision")]
    [Tooltip("Giới hạn vận tốc đẩy truyền sang vật khác khi đang cầm (m/s).")]
    [Min(0f)]
    [SerializeField] private float maxCollisionPushSpeed = 1f;

    private Rigidbody body;
    private Transform originalParent;
    private Transform holdCamera;
    private Collider[] playerCollidersIgnoredWhileHeld = System.Array.Empty<Collider>();
    private Collider[] itemCollidersIgnoredWhileHeld = System.Array.Empty<Collider>();
    private bool isHeld;
    private float activeClearanceRadius;
    private int activeObstacleMask;
    private RigidbodyConstraints originalConstraints;
    private RigidbodyInterpolation originalInterpolation;
    private CollisionDetectionMode originalCollisionDetectionMode;

    public bool IsMovementBlockedByObstacle { get; private set; }
    public Vector3 ObstructionNormal { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    public bool BeginCarry(Camera playerCamera)
    {
        if (isHeld || playerCamera == null || body == null || !isActiveAndEnabled)
            return false;

        if (!ValidatePickupLayers())
            return false;

        Transform cameraTransform = playerCamera.transform;
        if (cameraTransform == transform || cameraTransform.IsChildOf(transform))
            return false;

        originalParent = transform.parent;
        holdCamera = cameraTransform;
        IgnorePlayerCollisions(playerCamera);
        originalConstraints = body.constraints;
        originalInterpolation = body.interpolation;
        originalCollisionDetectionMode = body.collisionDetectionMode;
        activeClearanceRadius = GetClearanceRadius();
        activeObstacleMask = GetObstacleMask();

        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        body.useGravity = false;
        body.isKinematic = true;
        body.constraints = RigidbodyConstraints.None;
        body.interpolation = RigidbodyInterpolation.None;

        transform.SetParent(cameraTransform, true);
        transform.localRotation = Quaternion.Euler(localHoldEulerAngles);
        isHeld = true;
        UpdateHeldPosition();
        return true;
    }

    private void LateUpdate()
    {
        if (!isHeld)
            return;

        if (holdCamera == null)
        {
            Drop();
            return;
        }

        UpdateHeldPosition();
    }

    private void UpdateHeldPosition()
    {
        float minimumDistance = Mathf.Max(
            minimumCameraDistance,
            activeClearanceRadius + obstaclePadding);
        float safeDistance = Mathf.Max(holdDistance, minimumDistance);
        IsMovementBlockedByObstacle = false;
        ObstructionNormal = Vector3.zero;
        Ray ray = new Ray(holdCamera.position, holdCamera.forward);
        float rayDistance = safeDistance + activeClearanceRadius + obstaclePadding;

        if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                rayDistance,
                activeObstacleMask,
                QueryTriggerInteraction.Ignore))
        {
            float obstacleLimitedDistance =
                hit.distance - activeClearanceRadius - obstaclePadding;

            if (obstacleLimitedDistance < minimumDistance)
            {
                IsMovementBlockedByObstacle = true;
                ObstructionNormal = hit.normal;
                safeDistance = minimumDistance;
            }
            else
            {
                safeDistance = Mathf.Min(holdDistance, obstacleLimitedDistance);
            }
        }

        transform.localPosition = Vector3.forward * safeDistance + localHoldOffset;
        transform.localRotation = Quaternion.Euler(localHoldEulerAngles);
    }

    public void Drop()
    {
        if (!isHeld || body == null)
            return;

        isHeld = false;
        IsMovementBlockedByObstacle = false;
        ObstructionNormal = Vector3.zero;
        transform.SetParent(originalParent, true);
        originalParent = null;
        holdCamera = null;

        body.isKinematic = false;
        body.useGravity = true;
        body.constraints = originalConstraints;
        body.interpolation = originalInterpolation;
        body.collisionDetectionMode = originalCollisionDetectionMode;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        RestorePlayerCollisions();
    }

    private void IgnorePlayerCollisions(Camera playerCamera)
    {
        Rigidbody playerBody = playerCamera.GetComponentInParent<Rigidbody>();
        Transform playerRoot = playerBody != null
            ? playerBody.transform
            : playerCamera.transform.root;
        playerCollidersIgnoredWhileHeld = playerRoot.GetComponentsInChildren<Collider>(true);
        itemCollidersIgnoredWhileHeld = GetComponentsInChildren<Collider>(true);

        foreach (Collider playerCollider in playerCollidersIgnoredWhileHeld)
        {
            if (playerCollider == null || !playerCollider.enabled || !playerCollider.gameObject.activeInHierarchy)
                continue;

            foreach (Collider itemCollider in itemCollidersIgnoredWhileHeld)
            {
                if (itemCollider != null
                    && itemCollider.enabled
                    && itemCollider.gameObject.activeInHierarchy)
                {
                    Physics.IgnoreCollision(playerCollider, itemCollider, true);
                }
            }
        }
    }

    private void RestorePlayerCollisions()
    {
        foreach (Collider playerCollider in playerCollidersIgnoredWhileHeld)
        {
            if (playerCollider == null || !playerCollider.enabled || !playerCollider.gameObject.activeInHierarchy)
                continue;

            foreach (Collider itemCollider in itemCollidersIgnoredWhileHeld)
            {
                if (itemCollider != null
                    && itemCollider.enabled
                    && itemCollider.gameObject.activeInHierarchy)
                {
                    Physics.IgnoreCollision(playerCollider, itemCollider, false);
                }
            }
        }

        playerCollidersIgnoredWhileHeld = System.Array.Empty<Collider>();
        itemCollidersIgnoredWhileHeld = System.Array.Empty<Collider>();
    }

    private float GetClearanceRadius()
    {
        if (obstacleClearanceRadius > 0f)
            return obstacleClearanceRadius;

        float radius = 0f;
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider itemCollider in colliders)
        {
            if (itemCollider == null || !itemCollider.enabled || itemCollider.isTrigger)
                continue;

            Bounds bounds = itemCollider.bounds;
            float itemRadius = Vector3.Distance(bounds.center, transform.position)
                + bounds.extents.magnitude;
            radius = Mathf.Max(radius, itemRadius);
        }

        return Mathf.Max(radius, 0.05f);
    }

    private int GetObstacleMask()
    {
        int mask = obstacleLayers.value;
        int pickupLayer = LayerMask.NameToLayer("Pickup");
        int playerLayer = LayerMask.NameToLayer("Player");

        if (pickupLayer >= 0)
            mask &= ~(1 << pickupLayer);
        if (playerLayer >= 0)
            mask &= ~(1 << playerLayer);

        return mask;
    }

    private bool ValidatePickupLayers()
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        int pickupLayer = LayerMask.NameToLayer("Pickup");
        if (playerLayer < 0 || pickupLayer < 0)
        {
            Debug.LogError(
                "[CarryableObject] Tạo hai layer 'Player' và 'Pickup' trong Tags and Layers trước khi nhặt đồ.",
                this);
            return false;
        }

        if (Physics.GetIgnoreLayerCollision(playerLayer, pickupLayer))
        {
            Debug.LogError(
                "[CarryableObject] Bật va chạm giữa layer Player và Pickup trong Physics Layer Collision Matrix.",
                this);
            return false;
        }

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider itemCollider in colliders)
        {
            if (itemCollider != null && itemCollider.gameObject.layer != pickupLayer)
            {
                Debug.LogError(
                    $"[CarryableObject] Collider '{itemCollider.name}' phải được gán layer Pickup.",
                    itemCollider);
                return false;
            }
        }

        return true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        LimitCollisionPush(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        LimitCollisionPush(collision);
    }

    private void LimitCollisionPush(Collision collision)
    {
        if (!isHeld
            || collision.contactCount == 0
            || collision.rigidbody == null
            || collision.rigidbody.isKinematic)
        {
            return;
        }

        Rigidbody hitBody = collision.rigidbody;
        Vector3 awayFromContact = hitBody.worldCenterOfMass - collision.GetContact(0).point;
        if (awayFromContact.sqrMagnitude <= 0.0001f)
            return;

        awayFromContact.Normalize();
        float outwardSpeed = Vector3.Dot(hitBody.linearVelocity, awayFromContact);
        float pushSpeedLimit = Mathf.Max(0f, maxCollisionPushSpeed);
        if (outwardSpeed > pushSpeedLimit)
            hitBody.linearVelocity -= awayFromContact * (outwardSpeed - pushSpeedLimit);
    }

    private void OnDisable()
    {
        Drop();
    }
}
