using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class CrawlPromptZone : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Pnl_Interact. Nếu để trống, script sẽ tự tìm object có tên Pnl_Interact.")]
    [SerializeField] private GameObject interactionPanel;

    [Tooltip("Người chơi. Nếu để trống, script tự nhận CharacterController.")]
    [SerializeField] private Transform playerTransform;

    private readonly HashSet<Collider> playerCollidersInZone = new HashSet<Collider>();
    private Collider zoneCollider;

    private void Awake()
    {
        zoneCollider = GetComponent<Collider>();
        zoneCollider.isTrigger = true;

        if (interactionPanel == null)
        {
            interactionPanel = FindInteractionPanel();
        }

        if (playerTransform == null)
        {
            CharacterController playerController = FindFirstObjectByType<CharacterController>();
            if (playerController != null)
            {
                playerTransform = playerController.transform;
            }
        }

        SetPanelActive(false);
    }

    private void Reset()
    {
        Collider colliderComponent = GetComponent<Collider>();
        colliderComponent.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerCollidersInZone.Add(other);
        SetPanelActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerCollidersInZone.Remove(other);
        if (playerCollidersInZone.Count == 0)
        {
            SetPanelActive(false);
        }
    }

    private bool IsPlayer(Collider other)
    {
        if (playerTransform != null)
        {
            if (other.transform == playerTransform ||
                other.transform.IsChildOf(playerTransform) ||
                playerTransform.IsChildOf(other.transform))
            {
                return true;
            }
        }

        return other.GetComponentInParent<CharacterController>() != null;
    }

    private void SetPanelActive(bool isActive)
    {
        if (interactionPanel == null)
        {
            interactionPanel = FindInteractionPanel();
        }

        if (interactionPanel == null)
        {
            Debug.LogWarning(
                "[CrawlPromptZone] Không tìm thấy Pnl_Interact trong scene. Hãy gắn panel vào Interaction Panel.",
                this);
            return;
        }

        if (interactionPanel.activeSelf != isActive)
        {
            interactionPanel.SetActive(isActive);
        }
    }

    private static GameObject FindInteractionPanel()
    {
        Transform[] transforms = FindObjectsByType<Transform>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == "Pnl_Interact")
            {
                return transforms[i].gameObject;
            }
        }

        return null;
    }

    private void OnDisable()
    {
        playerCollidersInZone.Clear();
        SetPanelActive(false);
    }
}
