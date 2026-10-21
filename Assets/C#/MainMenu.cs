using UnityEngine;

public class MainMenu : MonoBehaviour
{
    private Animator animator;

    [Header("Cấu hình Animation")]
    [Tooltip("Tên chính xác của State/Clip Animation trong Animator Window")]
    public string animStateName = "Take 001";

    [Tooltip("Độ nhạy khi kéo chuột (giá trị từ 0.5 đến 2.0)")]
    public float dragSensitivity = 1.0f;

    private bool isDragging = false;
    private float currentProgress = 0f; // Mốc thời gian Animation (0.0: Đóng - 1.0: Mở hết)
    private Vector3 lastMousePos;

    void Start()
    {
        // Tự động tìm Animator trên Object cha (drawer1) hoặc chính object này
        animator = GetComponentInParent<Animator>();
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (animator != null)
        {
            // Thiết lập trạng thái ban đầu: Dừng animation ở mốc 0 (đóng tủ)
            animator.Play(animStateName, 0, 0f);
            animator.speed = 0f;
        }
        else
        {
            Debug.LogError("Chưa tìm thấy component Animator trên Object cha hoặc Object hiện tại!");
        }
    }

    void OnMouseDown()
    {
        // Khi người chơi nhấp giữ chuột trái vào ngăn kéo
        isDragging = true;
        lastMousePos = Input.mousePosition;
    }

    void OnMouseUp()
    {
        // Khi thả chuột trái ra
        isDragging = false;
    }

    void Update()
    {
        if (isDragging && animator != null)
        {
            // Lấy khoảng cách di chuyển của chuột
            Vector3 deltaMouse = Input.mousePosition - lastMousePos;

            // Kéo chuột lên/phải để mở, xuống/trái để đóng
            float deltaProgress = (deltaMouse.y + deltaMouse.x) * dragSensitivity * Time.deltaTime;

            // Cập nhật và khóa mốc tiến độ Animation trong khoảng từ 0.0 đến 1.0
            currentProgress = Mathf.Clamp01(currentProgress + deltaProgress);

            // Cho Animation dừng đúng mốc thời gian tương ứng với độ kéo chuột
            animator.Play(animStateName, 0, currentProgress);

            lastMousePos = Input.mousePosition;
        }
    }
}