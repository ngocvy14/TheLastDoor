using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DoorScript
{
    [RequireComponent(typeof(AudioSource))]
    public class Door : MonoBehaviour
    {
        [Header("Door State")]
        [Tooltip("Trạng thái cửa mở hoặc đóng. Mặc định là đóng (false).")]
        public bool open = false;

        [Tooltip("Tốc độ xoay mở/đóng cửa.")]
        public float smooth = 0.3f;

        [Tooltip("Góc xoay khi cửa mở (độ).")]
        public float DoorOpenAngle = 90.0f;

        [Tooltip("Góc xoay khi cửa đóng (độ).")]
        public float DoorCloseAngle = 0.0f;

        [Header("Audio")]
        public AudioSource asource;
        public AudioClip openDoor, closeDoor;

        [Header("Lock & Key Settings")]
        [Tooltip("Cửa có bị khóa mặc định hay không. Mặc định là true (đóng và khóa).")]
        public bool isLocked = true;

        [Tooltip("Có yêu cầu chìa khóa để mở khóa cửa không.")]
        public bool requireKey = true;

        [Tooltip("Mã định danh hoặc tag của chìa khóa cần để mở cửa. Mặc định là 'keyitem' hoặc 'Key'.")]
        public string requiredKeyId = "keyitem";

        [Tooltip("Chỉ cho phép mở khóa khi tương tác đúng vào Knob (ổ khóa). Nếu bỏ chọn thì tương tác vào cả cánh cửa cũng được.")]
        public bool requireKnobInteraction = true;

        [Tooltip("GameObject Knob (ổ khóa/tay nắm). Nếu để trống, script sẽ tự động tìm object con tên 'Knob'.")]
        public Transform knob;

        [Tooltip("Khoảng cách tối đa để tương tác.")]
        public float interactDistance = 2.5f;

        [Header("Lock Sounds (Tùy chọn)")]
        [Tooltip("Âm thanh khi thử vặn cửa mà bị khóa (tiếng lạch cạch).")]
        public AudioClip lockedSound;

        [Tooltip("Âm thanh khi tra chìa mở khóa (tiếng cạch).")]
        public AudioClip unlockSound;

        void Start()
        {
            if (asource == null) asource = GetComponent<AudioSource>();

            // Đảm bảo cửa đóng mặc định
            open = false;

            // Tự động tìm và cấu hình Knob
            FindAndSetupKnob();
        }

        public void FindAndSetupKnob()
        {
            if (knob == null)
            {
                knob = transform.Find("Knob");
                if (knob == null)
                {
                    foreach (Transform child in GetComponentsInChildren<Transform>(true))
                    {
                        if (child != transform && child.name.ToLower().Contains("knob"))
                        {
                            knob = child;
                            break;
                        }
                    }
                }
            }

            // Đảm bảo Knob có Collider để Raycast có thể bắt trúng ổ khóa
            if (knob != null && knob.GetComponent<Collider>() == null)
            {
                SphereCollider sc = knob.gameObject.AddComponent<SphereCollider>();
                sc.radius = 0.15f;
                sc.isTrigger = false;
            }
        }

        void Update()
        {
            if (open)
            {
                var target = Quaternion.Euler(0, DoorOpenAngle, 0);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * 5 * smooth);
            }
            else
            {
                var target1 = Quaternion.Euler(0, DoorCloseAngle, 0);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, target1, Time.deltaTime * 5 * smooth);
            }
        }

        /// <summary>
        /// Chỉ mở cửa (không cho đóng lại)
        /// </summary>
        public void OpenDoor()
        {
            if (!open)
            {
                open = true;
                if (asource != null && openDoor != null)
                {
                    asource.clip = openDoor;
                    asource.Play();
                }
            }
        }

        /// <summary>
        /// Kiểm tra xem Transform có phải là Knob (ổ khóa) không
        /// </summary>
        public bool IsKnob(Transform hitTransform)
        {
            if (hitTransform == null) return false;
            if (knob != null && (hitTransform == knob || hitTransform.IsChildOf(knob))) return true;
            if (hitTransform.name.ToLower().Contains("knob")) return true;
            return false;
        }

        /// <summary>
        /// Tương tác với cửa có kiểm tra chìa khóa và ổ khóa Knob
        /// </summary>
        public bool Interact(PlayerInventory player, bool isHittingKnob, out string message)
        {
            if (isLocked)
            {
                // Nếu bắt buộc phải tương tác vào Knob mà người chơi lại bấm vào chỗ khác trên cánh cửa
                if (requireKnobInteraction && !isHittingKnob)
                {
                    message = "Cửa đang bị khóa!";
                    return false;
                }

                bool hasKey = (player != null && (player.HasKey(requiredKeyId) || player.HasKey("keyitem") || player.HasKey("Key") || player.hasKey));

                if (hasKey)
                {
                    // Dùng chìa khóa mở khóa
                    if (player != null) player.UseKey(requiredKeyId);
                    isLocked = false;

                    if (unlockSound != null && asource != null)
                    {
                        asource.PlayOneShot(unlockSound);
                    }

                    // Tự động mở cửa ra luôn
                    if (!open)
                    {
                        OpenDoor();
                    }

                    message = "Đã dùng chìa khóa mở cửa!";
                    return true;
                }
                else
                {
                    // Không có chìa khóa
                    if (lockedSound != null && asource != null)
                    {
                        asource.PlayOneShot(lockedSound);
                    }

                    message = "Cửa đã bị khóa! Bạn cần tìm chìa khóa.";
                    return false;
                }
            }
            else
            {
                // Cửa đã mở khóa -> Chỉ cho phép mở, không cho đóng
                if (open)
                {
                    message = "Cửa đã mở rồi.";
                    return false;
                }

                OpenDoor();
                message = "Đã mở cửa.";
                return true;
            }
        }
    }
}