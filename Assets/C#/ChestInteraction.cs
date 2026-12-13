using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using TMPro;

public class ChestInteraction : MonoBehaviour, IInteractable
{
    [Header("Password UI")]
    [SerializeField] private string correctCode = "1905";
    [SerializeField] private GameObject passwordPanel;
    [SerializeField] private TMP_InputField passwordInput;
    [FormerlySerializedAs("feedbackText")]
    [SerializeField] private TMP_Text errorMessage;
    [SerializeField] private TMP_Text placeholderText;
    [SerializeField, Min(0.1f)] private float placeholderBlinkSpeed = 2f;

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
    private Color placeholderBaseColor;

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
        prompt = "TO ENTER CHEST CODE";
        inputType = InteractionInputType.LeftMouse;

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

        if (passwordInput != null)
        {
            passwordInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            passwordInput.characterLimit = 4;
            passwordInput.lineType = TMP_InputField.LineType.SingleLine;
            passwordInput.onValueChanged.AddListener(OnPasswordValueChanged);

            if (placeholderText == null)
            {
                placeholderText = passwordInput.placeholder as TMP_Text;
            }
        }

        if (placeholderText != null)
        {
            placeholderBaseColor = placeholderText.color;
        }

        if (errorMessage != null)
        {
            errorMessage.gameObject.SetActive(false);
        }

        FindExistingReward();
    }

    private void OnDestroy()
    {
        if (passwordInput != null)
        {
            passwordInput.onValueChanged.RemoveListener(OnPasswordValueChanged);
        }
    }

    private void Update()
    {
        if (passwordPanel == null
            || !passwordPanel.activeSelf
            || passwordInput == null
            || placeholderText == null)
        {
            return;
        }

        float alpha = string.IsNullOrEmpty(passwordInput.text)
            ? Mathf.PingPong(Time.unscaledTime * placeholderBlinkSpeed, 1f)
            : 0f;
        SetPlaceholderAlpha(alpha);
    }

    private void OnPasswordValueChanged(string value)
    {
        if (!string.IsNullOrEmpty(value) && errorMessage != null)
        {
            errorMessage.gameObject.SetActive(false);
        }

        if (!string.IsNullOrEmpty(value))
        {
            SetPlaceholderAlpha(0f);
        }
    }

    private void SetPlaceholderAlpha(float alpha)
    {
        if (placeholderText == null)
        {
            return;
        }

        Color color = placeholderBaseColor;
        color.a *= alpha;
        placeholderText.color = color;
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
        if (errorMessage != null)
        {
            errorMessage.gameObject.SetActive(false);
        }

        previousCursorLockMode = Cursor.lockState;
        previousCursorVisibility = Cursor.visible;
        DisablePlayerControls();

        passwordPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        FocusPasswordInput();
    }

    public void SubmitPassword()
    {
        if (passwordPanel == null || !passwordPanel.activeSelf || passwordInput == null)
        {
            return;
        }

        if (!string.Equals(passwordInput.text, correctCode, System.StringComparison.Ordinal))
        {
            if (errorMessage != null)
            {
                errorMessage.text = "MẬT KHẨU KHÔNG ĐÚNG";
                errorMessage.gameObject.SetActive(true);
            }

            passwordInput.text = string.Empty;
            FocusPasswordInput();
            return;
        }

        if (rewardPrefab == null && existingRewardInstance == null)
        {
            Debug.LogError("[ChestInteraction] Hãy gán Reward Prefab hoặc đặt sẵn KeyItem tại Reward Spawn Point.", this);
            return;
        }

        if (existingRewardInstance == null && rewardSpawnPoint == null)
        {
            Debug.LogError("[ChestInteraction] Hãy gán Reward Spawn Point để tạo phần thưởng.", this);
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
                if (rewardSpawnPoint != null)
                {
                    existingRewardInstance.transform.position = rewardSpawnPoint.position;
                    existingRewardInstance.transform.rotation = rewardSpawnPoint.rotation;
                }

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

    private void FocusPasswordInput()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(passwordInput.gameObject);
        }

        passwordInput.Select();
        passwordInput.ActivateInputField();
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