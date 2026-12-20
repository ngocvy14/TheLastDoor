using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class WakeUpEnding : MonoBehaviour
{
    [Header("UI Chớp mắt")]
    public Image blinkPanel;

    [Header("UI Kết thúc")]
    public GameObject endStoryPanel;       // Kéo EndStoryPanel vào đây
    public string mainMenuSceneName = "MainMenu"; // Đổi đúng tên Scene Main Menu của bạn

    [Header("Tâm ngắm")]
    [SerializeField] private Interactor interactor;
    [SerializeField] private GameObject crosshairObject;

    [Header("Âm thanh bố gọi dậy")]
    public AudioSource fatherVoice;        // Kéo FatherVoice_Ending vào đây
    public AudioSource musicBoxAudio;      // Kéo object hộp nhạc có AudioSource vào đây

    [Header("Cách quay về đầu game")]
    public bool reloadScene = false;
    public Transform player;               // Kéo First Person Controller M vào đây
    public Transform startPoint;           // Empty Object đặt ở vị trí đầu game

    void Awake()
    {
        if (interactor == null)
            interactor = FindFirstObjectByType<Interactor>();

        if (crosshairObject == null && interactor != null && interactor.reticleImage != null)
            crosshairObject = interactor.reticleImage.gameObject;
    }

    void Start()
    {
        if (endStoryPanel != null)
            endStoryPanel.SetActive(false);
    }

    public void StartWakeUpSequence()
    {
        StartCoroutine(WakeUpRoutine());
    }

    IEnumerator WakeUpRoutine()
    {
        if (blinkPanel == null) yield break;

        // Nhịp 1: Màn hình tối dần rồi hé mở
        yield return StartCoroutine(Fade(0f, 1f, 0.8f));
        yield return new WaitForSeconds(0.4f);
        yield return StartCoroutine(Fade(1f, 0.25f, 0.35f));

        // Nhịp 2: Nhắm mắt tối hẳn để chuyển cảnh
        yield return StartCoroutine(Fade(0.25f, 1f, 0.25f));
        yield return new WaitForSeconds(0.6f);

        // Tắt tiếng hộp nhạc ngay khi quay về StartPoint / chuyển cảnh
        if (musicBoxAudio != null)
            musicBoxAudio.Stop();

        if (reloadScene)
        {
            if (fatherVoice != null) fatherVoice.Play();
            yield return new WaitForSeconds(0.2f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield break;
        }

        if (player != null && startPoint != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            player.position = startPoint.position;
            player.rotation = startPoint.rotation;

            if (cc != null) cc.enabled = true;
        }

        // Phát giọng bố gọi dậy đúng lúc bắt đầu mở mắt
        if (fatherVoice != null)
            fatherVoice.Play();

        yield return new WaitForSeconds(0.3f);
        yield return StartCoroutine(Fade(1f, 0.2f, 0.4f));
        yield return StartCoroutine(Fade(0.2f, 0.85f, 0.2f));
        yield return StartCoroutine(Fade(0.85f, 0f, 1.0f));

        // Chờ cho đến khi người bố nói xong hẳn
        if (fatherVoice != null)
        {
            yield return new WaitWhile(() => fatherVoice.isPlaying);
        }

        yield return new WaitForSeconds(0.5f); // Nghỉ nhẹ 0.5s rồi mới hiện thông báo

        // Hiện bảng thông báo + ẩn tâm ngắm + mở khóa chuột để bấm nút OK
        if (endStoryPanel != null)
        {
            endStoryPanel.SetActive(true);
            HideCrosshair();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void HideCrosshair()
    {
        if (crosshairObject != null)
            crosshairObject.SetActive(false);

        // Tắt Interactor để OnGUI không tự vẽ lại Dot Icon.
        if (interactor != null)
            interactor.enabled = false;
    }

    // Gắn hàm này vào nút OK
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    IEnumerator Fade(float startAlpha, float endAlpha, float duration)
    {
        float t = 0f;
        Color c = blinkPanel.color;
        while (t < duration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(startAlpha, endAlpha, t / duration);
            blinkPanel.color = c;
            yield return null;
        }
        c.a = endAlpha;
        blinkPanel.color = c;
    }
}