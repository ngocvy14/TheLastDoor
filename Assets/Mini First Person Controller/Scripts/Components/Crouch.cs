using UnityEngine;

public class Crouch : MonoBehaviour
{
    public KeyCode key = KeyCode.LeftControl;

    [Header("Crawl Movement")]
    [Tooltip("Movement to slow down while crawling.")]
    public FirstPersonMovement movement;
    [Tooltip("Movement speed while crawling.")]
    public float movementSpeed = 1.5f;

    [Header("Crawl Camera")]
    [Tooltip("Camera to lower while crawling.")]
    public Transform headToLower;
    [HideInInspector]
    public float? defaultHeadYLocalPosition;
    public float crouchYHeadPosition = 1;
    [Tooltip("Camera transition speed when entering or leaving crawl mode.")]
    public float cameraTransitionSpeed = 4f;
    
    [Tooltip("Collider to lower when crouched.")]
    public CapsuleCollider colliderToLower;
    [HideInInspector]
    public float? defaultColliderHeight;
    Vector3 defaultColliderCenter;

    public bool IsCrouched { get; private set; }
    public event System.Action CrouchStart, CrouchEnd;


    void Reset()
    {
        // Try to get components.
        movement = GetComponentInParent<FirstPersonMovement>();
        headToLower = movement.GetComponentInChildren<Camera>().transform;
        colliderToLower = movement.GetComponentInChildren<CapsuleCollider>();
    }

    void LateUpdate()
    {
        bool toggledCrawl = Input.GetKeyDown(key);

        if (toggledCrawl)
        {
            IsCrouched = !IsCrouched;
            SetSpeedOverrideActive(IsCrouched);

            if (IsCrouched)
            {
                CrouchStart?.Invoke();
            }
            else
            {
                CrouchEnd?.Invoke();
            }
        }

        if (headToLower && !defaultHeadYLocalPosition.HasValue)
        {
            defaultHeadYLocalPosition = headToLower.localPosition.y;
        }

        if (colliderToLower && !defaultColliderHeight.HasValue)
        {
            defaultColliderHeight = colliderToLower.height;
            defaultColliderCenter = colliderToLower.center;
        }

        if (IsCrouched)
        {
            if (colliderToLower)
            {
                float loweringAmount = defaultHeadYLocalPosition.HasValue
                    ? Mathf.Max(0f, defaultHeadYLocalPosition.Value - crouchYHeadPosition)
                    : defaultColliderHeight.Value * 0.5f;
                float minimumHeight = colliderToLower.radius * 2f;
                float targetHeight = Mathf.Max(defaultColliderHeight.Value - loweringAmount, minimumHeight);
                colliderToLower.height = targetHeight;

                Vector3 center = defaultColliderCenter;
                center.y += (targetHeight - defaultColliderHeight.Value) * 0.5f;
                colliderToLower.center = center;
            }
        }
        else if (toggledCrawl)
        {
            if (colliderToLower)
            {
                colliderToLower.height = defaultColliderHeight.Value;
                colliderToLower.center = defaultColliderCenter;
            }
        }

        if (headToLower && defaultHeadYLocalPosition.HasValue)
        {
            Vector3 localPosition = headToLower.localPosition;
            float targetY = IsCrouched ? crouchYHeadPosition : defaultHeadYLocalPosition.Value;
            localPosition.y = Mathf.MoveTowards(
                localPosition.y,
                targetY,
                Mathf.Max(0f, cameraTransitionSpeed) * Time.deltaTime);
            headToLower.localPosition = localPosition;
        }
    }


    #region Speed override.
    void SetSpeedOverrideActive(bool state)
    {
        // Stop if there is no movement component.
        if(!movement)
        {
            return;
        }

        // Update SpeedOverride.
        if (state)
        {
            // Try to add the SpeedOverride to the movement component.
            if (!movement.speedOverrides.Contains(SpeedOverride))
            {
                movement.speedOverrides.Add(SpeedOverride);
            }
        }
        else
        {
            // Try to remove the SpeedOverride from the movement component.
            if (movement.speedOverrides.Contains(SpeedOverride))
            {
                movement.speedOverrides.Remove(SpeedOverride);
            }
        }
    }

    float SpeedOverride() => movementSpeed;
    #endregion
}
