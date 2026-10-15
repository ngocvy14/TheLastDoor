using UnityEngine;

public class DoorInteraction : MonoBehaviour
{
    [Header("Door Reference")]
    public DoorScript.Door targetDoor;

    [Tooltip("Khoảng cách tối đa từ người chơi tới ổ khóa để cho phép tương tác.")]
    public float interactDistance = 2.0f;

    [Tooltip("Phím tương tác (mặc định E).")]
    public KeyCode interactKey = KeyCode.E;

    void Start()
    {
        if (targetDoor == null)
        {
            targetDoor = GetComponent<DoorScript.Door>() 
                         ?? GetComponentInParent<DoorScript.Door>() 
                         ?? GetComponentInChildren<DoorScript.Door>();
        }
    }

    public bool TryInteract(PlayerInventory player, out string message)
    {
        if (targetDoor == null)
        {
            message = "Chưa gán Door reference!";
            return false;
        }

        return targetDoor.Interact(player, true, out message);
    }
}
