using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class QuaiVatSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform monsterRoot;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Timing")]
    [SerializeField, Min(0.1f)] private float moveDuration = 3f;
    [SerializeField, Min(0.1f)] private float turnDuration = 1f;
    [SerializeField, Min(0.1f)] private float exitMoveDuration = 3f;

    private static readonly Vector3 StartPosition =
        new Vector3(-65.66f, 4.87f, -16.57f);
    private static readonly Vector3 EndPosition =
        new Vector3(-95f, 4.87f, -16.57f);
    private static readonly Vector3 ExitPosition =
        new Vector3(-50f, 4.87f, -16.57f);

    private BoxCollider sensor;
    private Renderer[] monsterRenderers;
    private Coroutine sequence;
    private bool started;
    private bool gameOver;

    private void Awake()
    {
        Initialize();

        if (gameOverPanel == null)
        {
            Debug.LogError("[QuaiVatSequence] Chưa gán Pnl_GameOver.", this);
        }
        else
        {
            gameOverPanel.SetActive(false);
        }
    }

    private void Initialize()
    {
        if (sensor == null)
            sensor = GetComponent<BoxCollider>();

        if (sensor != null)
        {
            sensor.isTrigger = true;
            sensor.enabled = false;
        }

        if (monsterRoot == null)
        {
            Debug.LogError("[QuaiVatSequence] Chưa gán Monster Root.", this);
            return;
        }

        if (monsterRenderers == null)
        {
            monsterRenderers = monsterRoot.GetComponentsInChildren<Renderer>(true);
            SetMonsterVisible(false);
        }
    }

    public void BeginSequence()
    {
        if (started)
            return;

        if (monsterRoot == null)
        {
            Debug.LogError("[QuaiVatSequence] Không thể chạy vì chưa gán Monster Root.", this);
            return;
        }

        started = true;

        if (!monsterRoot.gameObject.activeSelf)
            monsterRoot.gameObject.SetActive(true);

        Initialize();
        SetMonsterVisible(true);

        monsterRoot.position = StartPosition;
        monsterRoot.rotation = Quaternion.Euler(0f, -90f, 0f);
        sensor.enabled = true;

        sequence = StartCoroutine(RunSequence());
    }

    public void ResetForReplay()
    {
        if (sequence != null)
        {
            StopCoroutine(sequence);
            sequence = null;
        }

        started = false;
        gameOver = false;

        if (monsterRoot == null)
        {
            Debug.LogError("[QuaiVatSequence] Không thể reset vì chưa gán Monster Root.", this);
            return;
        }

        if (!monsterRoot.gameObject.activeSelf)
            monsterRoot.gameObject.SetActive(true);

        Initialize();
        sensor.enabled = false;
        monsterRoot.position = StartPosition;
        monsterRoot.rotation = Quaternion.Euler(0f, -90f, 0f);
        SetMonsterVisible(false);
    }

    private IEnumerator RunSequence()
    {
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            float progress = Mathf.Clamp01(elapsed / moveDuration);
            monsterRoot.position = Vector3.Lerp(StartPosition, EndPosition, progress);
            monsterRoot.rotation = Quaternion.Euler(0f, -90f, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        monsterRoot.position = EndPosition;
        monsterRoot.rotation = Quaternion.Euler(0f, -90f, 0f);

        yield return new WaitForSeconds(5f);
        if (gameOver)
            yield break;

        elapsed = 0f;
        while (elapsed < turnDuration)
        {
            float progress = Mathf.Clamp01(elapsed / turnDuration);
            float yaw = Mathf.Lerp(-90f, -270f, progress);
            monsterRoot.rotation = Quaternion.Euler(0f, yaw, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        monsterRoot.rotation = Quaternion.Euler(0f, -270f, 0f);

        elapsed = 0f;
        while (elapsed < exitMoveDuration)
        {
            float progress = Mathf.Clamp01(elapsed / exitMoveDuration);
            monsterRoot.position = Vector3.Lerp(EndPosition, ExitPosition, progress);
            monsterRoot.rotation = Quaternion.Euler(0f, -270f, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        monsterRoot.position = ExitPosition;
        sensor.enabled = false;
        monsterRoot.gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        CheckForPlayer(other);
    }

    private void OnTriggerStay(Collider other)
    {
        CheckForPlayer(other);
    }

    private void CheckForPlayer(Collider other)
    {
        if (!started || gameOver || !IsPlayer(other))
            return;

        gameOver = true;
        sensor.enabled = false;

        if (sequence != null)
            StopCoroutine(sequence);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (gameOverPanel == null)
        {
            Debug.LogError("[QuaiVatSequence] Không thể hiện Game Over vì chưa gán panel.", this);
            return;
        }

        gameOverPanel.SetActive(true);
    }

    private static bool IsPlayer(Collider other)
    {
        if (other.GetComponentInParent<PlayerInventory>() != null
            || other.GetComponentInParent<CharacterController>() != null)
        {
            return true;
        }

        Transform current = other.transform;
        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;

            current = current.parent;
        }

        return false;
    }

    private void SetMonsterVisible(bool isVisible)
    {
        if (monsterRenderers == null)
            return;

        foreach (Renderer monsterRenderer in monsterRenderers)
        {
            if (monsterRenderer != null)
                monsterRenderer.enabled = isVisible;
        }
    }
}
