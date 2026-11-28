using UnityEngine;
using TMPro;

public class ChestInteraction : MonoBehaviour, IInteractable
{
    [Header("Password UI")]
    [SerializeField] private string correctPassword = "12345";
    [SerializeField] private GameObject passwordPanel;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Reward")]
    [SerializeField] private GameObject rewardPrefab;
    [SerializeField] private Transform rewardSpawnPoint;

    [Header("Player Controls")]
    [Tooltip("Gán Interactor và các script di chuyển/nhìn để tạm dừng khi panel đang mở.")]
    [SerializeField] private Behaviour[] playerControlsToDisable;

    private Animator animator;
    private bool isOpen;
    private bool rewardSpawned;
    private bool[] previousControlStates;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisibility;
    private GameObject existingRewardInstance;

    public bool IsOpen => isOpen;

    public bool TryGetInteraction(
        InteractionContext context,
        out string prompt,
        out InteractionInputType inputType)
    {
        if (isOpen)
        {
            prompt = string.Empty;
            inputType = InteractionInputType.None;
            return false;
        }
        else
        {
            prompt = "Nhập mật khẩu";
            inputType = InteractionInputType.InteractKey;
        }

        return true;
    }

    public InteractionResult Interact(InteractionContext context)
    {
        ShowPasswordPanel();
        return new InteractionResult(null);
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (passwordPanel != null)
        {
            passwordPanel.SetActive(false);
        }

        FindExistingReward();
    }

    private void FindExistingReward()
    {
        if (rewardSpawnPoint == null)
        {
            return;
        }

        if (rewardPrefab != null)
        {
            Transform[] transforms = rewardSpawnPoint.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in transforms)
            {
                if (child.name.StartsWith(rewardPrefab.name, System.StringComparison.OrdinalIgnoreCase))
                {
                    existingRewardInstance = child.gameObject;
                    existingRewardInstance.SetActive(false);
                    return;
                }
            }
        }

        KeyItem existingKey = rewardSpawnPoint.GetComponentInChildren<KeyItem>(true);
        if (existingKey != null)
        {
            existingRewardInstance = existingKey.gameObject;
            existingRewardInstance.SetActive(false);
        }
    }

    public void OpenChest()
    {
        if (isOpen)
        {
            return;
        }

        if (animator == null)
        {
            Debug.LogError("[ChestInteraction] Không tìm thấy Animator trên rương.", this);
            return;
        }

        isOpen = true;
        animator.SetBool("isOpen", true);
    }

    public void CloseChest()
    {
        if (!isOpen)
        {
            return;
        }

        isOpen = false;
        if (animator != null)
        {
            animator.SetBool("isOpen", false);
        }
    }

    public void ShowPasswordPanel()
    {
        if (isOpen || (passwordPanel != null && passwordPanel.activeSelf))
        {
            return;
        }

        if (passwordPanel == null || passwordInput == null)
        {
            Debug.LogError("[ChestInteraction] Hãy gán Password Panel và Password Input trong Inspector.", this);
            return;
        }

        passwordInput.text = string.Empty;
        if (feedbackText != null)
        {
            feedbackText.text = string.Empty;
        }

        previousCursorLockMode = Cursor.lockState;
        previousCursorVisibility = Cursor.visible;
        DisablePlayerControls();

        passwordPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    public void SubmitPassword()
    {
        if (passwordPanel == null || !passwordPanel.activeSelf || passwordInput == null)
        {
            return;
        }

        if (!string.Equals(passwordInput.text.Trim(), correctPassword, System.StringComparison.Ordinal))
        {
            if (feedbackText != null)
            {
                feedbackText.text = "Mật khẩu không đúng!";
            }
            return;
        }

        if (rewardPrefab == null || rewardSpawnPoint == null)
        {
            Debug.LogError("[ChestInteraction] Hãy gán Reward Prefab và Reward Spawn Point trong Inspector.", this);
            if (feedbackText != null)
            {
                feedbackText.text = "Rương chưa được thiết lập vật phẩm.";
            }
            return;
        }

        if (animator == null)
        {
            Debug.LogError("[ChestInteraction] Không tìm thấy Animator trên rương.", this);
            return;
        }

        OpenChest();
        if (!rewardSpawned)
        {
            if (existingRewardInstance != null)
            {
                existingRewardInstance.transform.position = rewardSpawnPoint.position;
                existingRewardInstance.transform.rotation = rewardSpawnPoint.rotation;
                existingRewardInstance.SetActive(true);
            }
            else
            {
                Instantiate(rewardPrefab, rewardSpawnPoint.position, rewardSpawnPoint.rotation);
            }
            rewardSpawned = true;
        }

        ClosePasswordPanel();
    }

    public void ClosePasswordPanel()
    {
        if (passwordPanel == null || !passwordPanel.activeSelf)
        {
            return;
        }

        passwordPanel.SetActive(false);
        RestorePlayerControls();
        Cursor.lockState = previousCursorLockMode;
        Cursor.visible = previousCursorVisibility;
    }

    private void DisablePlayerControls()
    {
        if (playerControlsToDisable == null)
        {
            return;
        }

        previousControlStates = new bool[playerControlsToDisable.Length];
        for (int i = 0; i < playerControlsToDisable.Length; i++)
        {
            Behaviour control = playerControlsToDisable[i];
            if (control == null)
            {
                continue;
            }

            previousControlStates[i] = control.enabled;
            control.enabled = false;
        }
    }

    private void RestorePlayerControls()
    {
        if (playerControlsToDisable == null || previousControlStates == null)
        {
            return;
        }

        for (int i = 0; i < playerControlsToDisable.Length; i++)
        {
            if (playerControlsToDisable[i] != null)
            {
                playerControlsToDisable[i].enabled = previousControlStates[i];
            }
        }

        previousControlStates = null;
    }
}