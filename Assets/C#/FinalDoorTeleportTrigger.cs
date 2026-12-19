using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class FinalDoorTeleportTrigger : MonoBehaviour
{
    [SerializeField] private DoorScript.Door finalDoor;
    [SerializeField] private Transform destinationPoint;

    private bool hasTeleported;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        if (finalDoor == null)
        {
            Debug.LogError("[FinalDoorTeleportTrigger] Gán Door component của FinalDoor vào Inspector.", this);
        }

        if (destinationPoint == null)
        {
            Debug.LogError("[FinalDoorTeleportTrigger] Gán Destination Point vào Inspector.", this);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryTeleport(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryTeleport(other);
    }

    private void TryTeleport(Collider other)
    {
        if (hasTeleported || finalDoor == null || !finalDoor.open || destinationPoint == null)
            return;

        CharacterController characterController = other.GetComponentInParent<CharacterController>();
        PlayerInventory inventory = other.GetComponentInParent<PlayerInventory>();

        Transform playerRoot = characterController != null
            ? characterController.transform
            : inventory != null
                ? inventory.transform
                : FindTaggedPlayer(other.transform);

        if (playerRoot == null)
            return;

        Vector3 destination = destinationPoint.position;
        Rigidbody attachedBody = other.attachedRigidbody;
        if (attachedBody != null)
        {
            attachedBody.linearVelocity = Vector3.zero;
            attachedBody.angularVelocity = Vector3.zero;
        }

        Rigidbody rootBody = playerRoot.GetComponent<Rigidbody>();
        if (rootBody != null)
        {
            rootBody.linearVelocity = Vector3.zero;
            rootBody.angularVelocity = Vector3.zero;
            rootBody.position = destination;
        }

        if (characterController != null)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            playerRoot.position = destination;
            characterController.enabled = wasEnabled;
        }
        else
        {
            playerRoot.position = destination;
        }

        hasTeleported = true;
        Debug.Log("[FinalDoorTeleportTrigger] Player teleported to the destination point.", this);
    }

    private static Transform FindTaggedPlayer(Transform current)
    {
        while (current != null)
        {
            if (current.CompareTag("Player"))
                return current;

            current = current.parent;
        }

        return null;
    }
}
