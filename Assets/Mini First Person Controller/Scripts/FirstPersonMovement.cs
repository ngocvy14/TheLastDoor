using System.Collections.Generic;
using UnityEngine;

public class FirstPersonMovement : MonoBehaviour
{
    public float speed = 5;

    [Header("Running")]
    public bool canRun = true;
    public bool IsRunning { get; private set; }
    public float runSpeed = 9;
    public KeyCode runningKey = KeyCode.LeftShift;

    new Rigidbody rigidbody;
    Interactor interactor;
    /// <summary> Functions to override movement speed. Will use the last added override. </summary>
    public List<System.Func<float>> speedOverrides = new List<System.Func<float>>();



    void Awake()
    {
        // Get the rigidbody on this.
        rigidbody = GetComponent<Rigidbody>();
        interactor = GetComponent<Interactor>()
                     ?? GetComponentInParent<Interactor>()
                     ?? GetComponentInChildren<Interactor>();
    }

    void FixedUpdate()
    {
        // Update IsRunning from input.
        IsRunning = canRun && Input.GetKey(runningKey);

        // Get targetMovingSpeed.
        float targetMovingSpeed = IsRunning ? runSpeed : speed;
        if (speedOverrides.Count > 0)
        {
            targetMovingSpeed = speedOverrides[speedOverrides.Count - 1]();
        }

        // Get targetVelocity from input.
        Vector2 targetVelocity =new Vector2( Input.GetAxis("Horizontal") * targetMovingSpeed, Input.GetAxis("Vertical") * targetMovingSpeed);

        // Avoid moving into an obstacle when the held item has reached its safe minimum distance.
        Vector3 horizontalVelocity = transform.rotation
            * new Vector3(targetVelocity.x, 0f, targetVelocity.y);

        if (interactor != null
            && interactor.TryGetCarryObstruction(out Vector3 obstructionNormal))
        {
            Vector3 horizontalNormal = Vector3.ProjectOnPlane(obstructionNormal, Vector3.up);
            if (horizontalNormal.sqrMagnitude > 0.0001f)
            {
                horizontalNormal.Normalize();
                float velocityIntoObstacle = Vector3.Dot(horizontalVelocity, horizontalNormal);
                if (velocityIntoObstacle < 0f)
                    horizontalVelocity -= horizontalNormal * velocityIntoObstacle;
            }
        }

        rigidbody.linearVelocity = new Vector3(
            horizontalVelocity.x,
            rigidbody.linearVelocity.y,
            horizontalVelocity.z);
    }
}