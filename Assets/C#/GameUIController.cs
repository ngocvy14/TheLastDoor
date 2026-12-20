using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameUIController : MonoBehaviour
{
    [Header("Scene names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string gameplaySceneName = "MyScene";

    [Header("Game Over Replay")]
    [SerializeField] private Transform finny;
    [SerializeField] private ClefPickupEffects clefPickupEffects;
    [SerializeField] private QuaiVatSequence quaiVatSequence;
    [SerializeField] private MusicBoxSlot musicBoxSlot;

    private GameObject mainMenuPanel;
    private GameObject pauseMenuPanel;
    private GameObject settingsPanel;
    private GameObject quitConfirmPanel;
    private GameObject gameOverPanel;
    private Slider musicSlider;
    private Slider sfxSlider;
    private bool isMainMenuScene;
    private bool settingsOpenedFromMainMenu;
    private float settingsEntryMusicVolume;
    private float settingsEntrySfxVolume;

    private void Awake()
    {
        isMainMenuScene = SceneManager.GetActiveScene().name == mainMenuSceneName;

        mainMenuPanel = FindObjectInChildren("Pnl_MainMenu");
        pauseMenuPanel = FindObjectInChildren("Pnl_PauseMenu");
        settingsPanel = FindObjectInChildren("Pnl_Settings");
        quitConfirmPanel = FindObjectInChildren("Pnl_QuitConfirm");
        gameOverPanel = FindObjectInChildren("Pnl_GameOver");

        ResolveReplayReferences();

        musicSlider = FindSlider("Sld_Music", settingsPanel);
        sfxSlider = FindSlider("Sld_SFX", settingsPanel);

        ConfigureSliderRange(musicSlider);
        ConfigureSliderRange(sfxSlider);

        if (isMainMenuScene)
        {
            BindButton(mainMenuPanel, "Btn_Play", StartNewGame);
            BindButton(mainMenuPanel, "Btn_Settings", OpenSettingsFromMainMenu);
            BindButton(mainMenuPanel, "Btn_Quit", OpenQuitConfirmation);
        }
        else
        {
            BindButton(pauseMenuPanel, "Btn_Resume", ResumeGame);
            BindButton(pauseMenuPanel, "Btn_Settings", OpenSettingsFromPauseMenu);
            BindButton(pauseMenuPanel, "Btn_Quit", OpenQuitConfirmation);
        }

        BindButton(quitConfirmPanel, "Btn_No", CancelQuit);
        BindButton(quitConfirmPanel, "Btn_Yes", ConfirmQuit);
        if (!isMainMenuScene)
        {
            BindButton(gameOverPanel, "Btn_Yes", RestartFromGameOver);
            BindButton(gameOverPanel, "Btn_No", ReturnToMainMenuFromGameOver);
        }
        BindButton(settingsPanel, "Btn_Save", SaveSettings);
        BindButton(settingsPanel, "Btn_Back", DiscardSettings);

        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(AudioVolumeSettings.SetMusicVolume);
        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(AudioVolumeSettings.SetSfxVolume);
    }

    private void Start()
    {
        AudioListener.pause = false;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        AudioVolumeSettings.Load();
        InitializeSliders();

        if (isMainMenuScene)
        {
            Time.timeScale = 1f;
            SetCursorForMenu();
            SetPanels(true, false, false, false);
        }
        else
        {
            ResumeGame();
        }
    }

    private void Update()
    {
        if (gameOverPanel != null && gameOverPanel.activeSelf)
            return;

        if (!isMainMenuScene && Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsAnyGameplayMenuOpen())
                ResumeGame();
            else
                OpenPauseMenu();
        }
    }

    private void InitializeSliders()
    {
        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(AudioVolumeSettings.MusicVolume);

        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(AudioVolumeSettings.SfxVolume);
    }

    private static void ConfigureSliderRange(Slider slider)
    {
        if (slider == null)
            return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
    }

    private void StartNewGame()
    {
        if (!CanLoadScene(gameplaySceneName))
            return;

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        LoadScene(gameplaySceneName);
    }

    private void RestartFromGameOver()
    {
        if (finny == null
            || clefPickupEffects == null
            || quaiVatSequence == null
            || musicBoxSlot == null
            || gameOverPanel == null)
        {
            Debug.LogError(
                "[GameUIController] Không thể chơi lại: cần Finny, ClefPickupEffects, QuaiVatSequence, MusicBoxSlot và Pnl_GameOver trong scene.",
                this);
            return;
        }

        musicBoxSlot.ResetForReplay();

        if (!clefPickupEffects.ResetForReplay())
            return;

        quaiVatSequence.ResetForReplay();

        CharacterController characterController =
            finny.GetComponent<CharacterController>()
            ?? finny.GetComponentInChildren<CharacterController>();
        bool controllerWasEnabled = characterController != null && characterController.enabled;

        if (characterController != null)
            characterController.enabled = false;

        finny.SetPositionAndRotation(
            new Vector3(-100f, 2.1f, -8f),
            Quaternion.Euler(0f, 270f, 0f));

        if (characterController != null)
            characterController.enabled = controllerWasEnabled;

        Physics.SyncTransforms();
        gameOverPanel.SetActive(false);
        SetPanels(false, false, false, false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ReturnToMainMenuFromGameOver()
    {
        Time.timeScale = 1f;
        SetCursorForMenu();

        if (!CanLoadScene(mainMenuSceneName))
            return;

        LoadScene(mainMenuSceneName);
    }

    private void OpenPauseMenu()
    {
        Time.timeScale = 0f;
        AudioListener.pause = true;
        SetCursorForMenu();
        SetPanels(false, true, false, false);
    }

    private void ResumeGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetPanels(false, false, false, false);
    }

    private void OpenSettingsFromMainMenu()
    {
        settingsOpenedFromMainMenu = true;
        OpenSettings();
    }

    private void OpenSettingsFromPauseMenu()
    {
        settingsOpenedFromMainMenu = false;
        OpenSettings();
    }

    private void OpenSettings()
    {
        OpenSettingsSnapshot();
        if (!isMainMenuScene)
        {
            Time.timeScale = 0f;
            SetCursorForMenu();
        }
        SetPanels(false, false, true, false);
    }

    private void OpenQuitConfirmation()
    {
        if (!isMainMenuScene)
        {
            Time.timeScale = 0f;
            SetCursorForMenu();
        }
        SetPanels(false, false, false, true);
    }

    private void OpenSettingsSnapshot()
    {
        AudioVolumeSettings.Load();
        settingsEntryMusicVolume = AudioVolumeSettings.MusicVolume;
        settingsEntrySfxVolume = AudioVolumeSettings.SfxVolume;
        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(settingsEntryMusicVolume);
        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(settingsEntrySfxVolume);
    }

    private void SaveSettings()
    {
        AudioVolumeSettings.Save();
        CloseSettings();
    }

    private void DiscardSettings()
    {
        AudioVolumeSettings.SetVolumes(
            settingsEntryMusicVolume,
            settingsEntrySfxVolume);

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(AudioVolumeSettings.MusicVolume);
        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(AudioVolumeSettings.SfxVolume);

        CloseSettings();
    }

    private void CloseSettings()
    {
        if (isMainMenuScene || settingsOpenedFromMainMenu)
        {
            Time.timeScale = 1f;
            SetCursorForMenu();
            SetPanels(true, false, false, false);
        }
        else
        {
            Time.timeScale = 0f;
            SetCursorForMenu();
            SetPanels(false, true, false, false);
        }
    }

    private void CancelQuit()
    {
        if (isMainMenuScene)
        {
            Time.timeScale = 1f;
            SetPanels(true, false, false, false);
        }
        else
        {
            Time.timeScale = 0f;
            SetCursorForMenu();
            SetPanels(false, true, false, false);
        }
    }

    private void ConfirmQuit()
    {
        if (isMainMenuScene)
        {
            Application.Quit();
            return;
        }

        if (!CanLoadScene(mainMenuSceneName))
            return;

        Time.timeScale = 1f;
        SetCursorForMenu();
        LoadScene(mainMenuSceneName);
    }

    private bool IsAnyGameplayMenuOpen()
    {
        return IsActive(pauseMenuPanel)
            || IsActive(settingsPanel)
            || IsActive(quitConfirmPanel);
    }

    private static bool IsActive(GameObject panel)
    {
        return panel != null && panel.activeSelf;
    }

    private void SetPanels(bool showMainMenu, bool showPauseMenu, bool showSettings, bool showQuitConfirm)
    {
        SetPanelActive(mainMenuPanel, showMainMenu);
        SetPanelActive(pauseMenuPanel, showPauseMenu);
        SetPanelActive(settingsPanel, showSettings);
        SetPanelActive(quitConfirmPanel, showQuitConfirm);
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }

    private static void SetCursorForMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    private bool CanLoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("[GameUIController] Scene '" + sceneName
                + "' chưa được thêm vào Build Settings.", this);
            return false;
        }

        return true;
    }

    private GameObject FindObjectInChildren(string objectName)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child != transform && child.name == objectName)
                return child.gameObject;
        }

        return null;
    }

    private void ResolveReplayReferences()
    {
        if (finny == null)
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            if (inventory != null)
                finny = inventory.transform;
        }

        if (clefPickupEffects == null)
            clefPickupEffects = FindFirstObjectByType<ClefPickupEffects>();

        if (musicBoxSlot == null)
            musicBoxSlot = FindFirstObjectByType<MusicBoxSlot>();

        if (quaiVatSequence == null)
        {
            QuaiVatSequence[] sequences = FindObjectsByType<QuaiVatSequence>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (QuaiVatSequence candidate in sequences)
            {
                if (candidate.gameObject.scene == gameObject.scene)
                {
                    quaiVatSequence = candidate;
                    break;
                }
            }
        }
    }

    private Slider FindSlider(string objectName, GameObject settingsRoot)
    {
        if (settingsRoot != null)
        {
            Transform[] children = settingsRoot.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child.name == objectName)
                {
                    Slider slider = child.GetComponent<Slider>()
                        ?? child.GetComponentInChildren<Slider>(true);
                    if (slider != null)
                        return slider;
                }
            }
        }

        Debug.LogError("[GameUIController] Không tìm thấy Slider '" + objectName
            + "' trong Pnl_Settings.", this);
        return null;
    }

    private void BindButton(GameObject panel, string buttonName, UnityEngine.Events.UnityAction action)
    {
        if (panel != null)
        {
            Button[] buttons = panel.GetComponentsInChildren<Button>(true);
            foreach (Button button in buttons)
            {
                if (button.gameObject.name == buttonName)
                {
                    button.onClick.AddListener(action);
                    return;
                }
            }
        }

        Debug.LogError("[GameUIController] Không tìm thấy Button '" + buttonName
            + "' trong panel được yêu cầu.", this);
    }
}
