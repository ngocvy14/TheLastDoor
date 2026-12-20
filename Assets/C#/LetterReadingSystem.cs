using UnityEngine;

public class LetterReadingSystem : MonoBehaviour
{
    private const string LetterObjectName = "ThuTay";
    private const float DefaultInteractDistance = 3f;

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Interactor interactor;
    [SerializeField] private GameObject readPromptUI;
    [SerializeField] private GameObject letterPanel;
    [SerializeField] private GameObject crosshairObject;
    [SerializeField] private LetterCloseScareEvent letterCloseScareEvent;

    [Header("Player Controls")]
    [Tooltip("Gán các script di chuyển và xoay camera cần tạm khóa khi đọc thư.")]
    [SerializeField] private Behaviour[] playerControlsToDisable;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource pageTurnAudio;

    private bool isReading;
    private bool[] previousControlStates;
    private GameObject reticleObject;
    private bool previousReticleActiveState;
    private bool reticleStateSaved;
    private bool previousInteractorEnabled;
    private bool interactorStateSaved;

    private void Awake()
    {
        if (interactor == null)
        {
            interactor = FindFirstObjectByType<Interactor>();
        }

        if (letterCloseScareEvent == null)
        {
            letterCloseScareEvent = GetComponent<LetterCloseScareEvent>();
        }

        if (letterCloseScareEvent == null)
        {
            Debug.LogWarning(
                "[LetterReadingSystem] Hãy gán hoặc thêm LetterCloseScareEvent để chạy sự kiện khi đóng thư.",
                this);
        }

        if (playerCamera == null && interactor != null)
        {
            playerCamera = interactor.playerCamera;
        }

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (playerCamera == null)
        {
            Debug.LogError("[LetterReadingSystem] Không tìm thấy Camera của người chơi.", this);
        }

        if (readPromptUI == null)
        {
            Debug.LogError("[LetterReadingSystem] Hãy gán ReadPrompt_UI trong Inspector.", this);
        }
        else
        {
            readPromptUI.SetActive(false);
        }

        if (letterPanel == null)
        {
            Debug.LogError("[LetterReadingSystem] Hãy gán Pnl_Letter trong Inspector.", this);
        }
        else
        {
            letterPanel.SetActive(false);
        }

        if (playerControlsToDisable == null || playerControlsToDisable.Length == 0)
        {
            Debug.LogWarning(
                "[LetterReadingSystem] Hãy gán các script di chuyển và xoay camera cần khóa khi đọc thư.",
                this);
        }
    }

    private void Update()
    {
        if (isReading)
        {
            if (Input.GetMouseButtonDown(0))
            {
                CloseLetter();
            }

            return;
        }

        bool lookingAtLetter = IsLookingAtLetter();
        if (readPromptUI != null)
        {
            readPromptUI.SetActive(lookingAtLetter);
        }

        if (lookingAtLetter && Input.GetMouseButtonDown(0))
        {
            OpenLetter();
        }
    }

    private bool IsLookingAtLetter()
    {
        if (playerCamera == null)
        {
            return false;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float distance = interactor != null
            ? interactor.interactDistance
            : DefaultInteractDistance;
        int layerMask = interactor != null ? interactor.interactLayer : ~0;

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                distance,
                layerMask,
                QueryTriggerInteraction.Collide))
        {
            return false;
        }

        for (Transform target = hit.collider.transform; target != null; target = target.parent)
        {
            if (target.name == LetterObjectName)
            {
                return true;
            }
        }

        return false;
    }

    private void OpenLetter()
    {
        if (letterPanel == null)
        {
            return;
        }

        isReading = true;
        if (readPromptUI != null)
        {
            readPromptUI.SetActive(false);
        }

        DisablePlayerControls();
        DisableInteractor();
        HideReticle();
        letterPanel.SetActive(true);
        PlayPageTurnAudio();
    }

    private void CloseLetter()
    {
        isReading = false;
        if (letterPanel != null)
        {
            letterPanel.SetActive(false);
        }

        RestorePlayerControls();
        RestoreInteractor();
        RestoreReticle();
        PlayPageTurnAudio();
        if (letterCloseScareEvent != null)
        {
            letterCloseScareEvent.TriggerOnce();
        }
    }

    private void HideReticle()
    {
        reticleObject = crosshairObject;
        if (reticleObject == null && interactor != null && interactor.reticleImage != null)
        {
            reticleObject = interactor.reticleImage.gameObject;
        }

        if (reticleObject == null)
        {
            return;
        }

        previousReticleActiveState = reticleObject.activeSelf;
        reticleStateSaved = true;
        reticleObject.SetActive(false);
    }

    private void RestoreReticle()
    {
        if (!reticleStateSaved || reticleObject == null)
        {
            return;
        }

        reticleObject.SetActive(previousReticleActiveState);
        reticleObject = null;
        reticleStateSaved = false;
    }

    private void DisableInteractor()
    {
        if (interactor == null)
        {
            return;
        }

        previousInteractorEnabled = interactor.enabled;
        interactorStateSaved = true;
        interactor.enabled = false;
    }

    private void RestoreInteractor()
    {
        if (!interactorStateSaved || interactor == null)
        {
            return;
        }

        interactor.enabled = previousInteractorEnabled;
        interactorStateSaved = false;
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

            if (control == interactor)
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
            if (playerControlsToDisable[i] != null && playerControlsToDisable[i] != interactor)
            {
                playerControlsToDisable[i].enabled = previousControlStates[i];
            }
        }

        previousControlStates = null;
    }

    private void PlayPageTurnAudio()
    {
        if (pageTurnAudio != null)
        {
            pageTurnAudio.Play();
        }
    }

    private void OnDisable()
    {
        if (readPromptUI != null)
        {
            readPromptUI.SetActive(false);
        }

        if (!isReading)
        {
            return;
        }

        isReading = false;
        if (letterPanel != null)
        {
            letterPanel.SetActive(false);
        }

        RestorePlayerControls();
        RestoreInteractor();
        RestoreReticle();
    }
}
