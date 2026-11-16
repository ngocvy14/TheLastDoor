using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class DraggableChair : MonoBehaviour
{
    [Tooltip("Cho phép kéo ghế bằng chuột trái.")]
    public bool canBeDragged = true;

    private const float collisionPadding = 0.02f;
    private readonly RaycastHit[] collisionHits = new RaycastHit[32];
    private readonly List<CollisionPair> ignoredCollisionPairs = new List<CollisionPair>();
    private Rigidbody rb;
    private Collider[] chairColliders;
    private Transform playerTransform;
    private Transform playerRoot;
    private RigidbodyConstraints originalConstraints;
    private bool originalUseGravity;
    private bool isDragging;
    private float dragHeight;
    private Vector3 offset;

    private struct CollisionPair
    {
        public Collider chair;
        public Collider player;
        public bool wasIgnored;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        chairColliders = GetComponentsInChildren<Collider>();
        originalConstraints = rb.constraints;
        originalUseGravity = rb.useGravity;

        rb.constraints = originalConstraints | RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.isKinematic = true;
    }

    public bool BeginDrag(Camera camera, Transform viewTransform, float hitDistance, Vector3 hitPoint)
    {
        if (!canBeDragged || isDragging)
        {
            return false;
        }

        playerTransform = viewTransform != null
            ? viewTransform.root
            : (camera != null ? camera.transform.root : null);
        if (playerTransform == null)
        {
            return false;
        }

        playerRoot = playerTransform.root;
        offset = Vector3.ProjectOnPlane(rb.position - playerTransform.position, Vector3.up);
        dragHeight = rb.position.y;
        IgnorePlayerCollisions();

        rb.constraints = originalConstraints
            | RigidbodyConstraints.FreezeRotation
            | RigidbodyConstraints.FreezePositionY;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        isDragging = true;
        return true;
    }

    private void Update()
    {
        if (isDragging && (Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0)))
        {
            EndDrag();
        }
    }

    private void FixedUpdate()
    {
        if (!isDragging || playerTransform == null)
        {
            return;
        }

        Vector3 targetPosition = playerTransform.position + offset;
        targetPosition.y = dragHeight;
        Vector3 safePosition = GetCollisionLimitedPosition(targetPosition);
        Vector3 movement = safePosition - rb.position;
        movement.y = 0f;

        rb.linearVelocity = movement / Time.fixedDeltaTime;
    }

    private Vector3 GetCollisionLimitedPosition(Vector3 desiredPosition)
    {
        Vector3 currentPosition = rb.position;
        Vector3 movement = desiredPosition - currentPosition;
        movement.y = 0f;
        float distance = movement.magnitude;
        if (distance <= 0.0001f)
        {
            return new Vector3(currentPosition.x, dragHeight, currentPosition.z);
        }

        Vector3 direction = movement / distance;
        Bounds bounds = GetChairBounds();
        int hitCount = Physics.BoxCastNonAlloc(
            bounds.center,
            bounds.extents,
            direction,
            collisionHits,
            Quaternion.identity,
            distance + collisionPadding,
            ~0,
            QueryTriggerInteraction.Ignore);

        float allowedDistance = distance;
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = collisionHits[i].collider;
            if (hitCollider == null || IsChairCollider(hitCollider) || IsPlayerCollider(hitCollider))
            {
                continue;
            }

            if (Mathf.Abs(collisionHits[i].normal.y) > 0.5f)
            {
                continue;
            }

            float hitDistance = collisionHits[i].distance;
            if (hitDistance > 0f)
            {
                allowedDistance = Mathf.Min(allowedDistance, hitDistance - collisionPadding);
            }
        }

        Vector3 safePosition = currentPosition + direction * Mathf.Max(0f, allowedDistance);
        safePosition.y = dragHeight;
        return safePosition;
    }

    private Bounds GetChairBounds()
    {
        bool hasBounds = false;
        Bounds bounds = default;

        foreach (Collider chairCollider in chairColliders)
        {
            if (chairCollider == null || !chairCollider.enabled || chairCollider.isTrigger)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = chairCollider.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(chairCollider.bounds);
            }
        }

        return hasBounds
            ? bounds
            : new Bounds(rb.position, Vector3.one * 0.25f);
    }

    private bool IsChairCollider(Collider collider)
    {
        Transform colliderTransform = collider.transform;
        return colliderTransform == transform || colliderTransform.IsChildOf(transform);
    }

    private bool IsPlayerCollider(Collider collider)
    {
        return playerRoot != null
            && (collider.transform == playerRoot || collider.transform.IsChildOf(playerRoot));
    }

    private void IgnorePlayerCollisions()
    {
        ignoredCollisionPairs.Clear();
        Collider[] playerColliders = playerRoot.GetComponentsInChildren<Collider>();

        foreach (Collider chairCollider in chairColliders)
        {
            if (chairCollider == null || !chairCollider.enabled || chairCollider.isTrigger)
            {
                continue;
            }

            foreach (Collider playerCollider in playerColliders)
            {
                if (playerCollider == null
                    || !playerCollider.enabled
                    || playerCollider.isTrigger
                    || IsChairCollider(playerCollider))
                {
                    continue;
                }

                bool wasIgnored = Physics.GetIgnoreCollision(chairCollider, playerCollider);
                ignoredCollisionPairs.Add(new CollisionPair
                {
                    chair = chairCollider,
                    player = playerCollider,
                    wasIgnored = wasIgnored
                });
                Physics.IgnoreCollision(chairCollider, playerCollider, true);
            }
        }
    }

    private void RestorePlayerCollisions()
    {
        foreach (CollisionPair pair in ignoredCollisionPairs)
        {
            if (pair.chair != null && pair.player != null)
            {
                Physics.IgnoreCollision(pair.chair, pair.player, pair.wasIgnored);
            }
        }

        ignoredCollisionPairs.Clear();
    }

    private void EndDrag()
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.constraints = originalConstraints | RigidbodyConstraints.FreezeRotation;
        rb.useGravity = originalUseGravity;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.isKinematic = true;

        RestorePlayerCollisions();
        playerTransform = null;
        playerRoot = null;
    }

    private void OnDisable()
    {
        EndDrag();
    }
}
