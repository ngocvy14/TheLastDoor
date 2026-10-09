using UnityEngine;

public class ChestInteraction : MonoBehaviour
{
    private Animator animator;
    private bool isOpen = false;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    // Hàm gọi khi giải xong câu đố hoặc tương tác mở rương
    public void OpenChest()
    {
        if (!isOpen)
        {
            isOpen = true;
            animator.SetBool("isOpen", true);
        }
    }

    // Hàm gọi khi muốn đóng rương lại
    public void CloseChest()
    {
        if (isOpen)
        {
            isOpen = false;
            animator.SetBool("isOpen", false);
        }
    }

    // Hàm đảo ngược trạng thái (đang đóng thành mở, đang mở thành đóng)
    public void ToggleChest()
    {
        isOpen = !isOpen;
        animator.SetBool("isOpen", isOpen);
    }
}