using UnityEngine;

[DisallowMultipleComponent]
public class MusicBoxSlot : MonoBehaviour, IInteractable
{
    [Header("Clef")]
    [SerializeField] private string requiredKeyId = "Clef";
    [SerializeField] private GameObject clefVisual;
    [SerializeField] private Transform placementPoint;

    [Header("Music Box Animation")]
    [SerializeField] private Animator musicBoxAnimator;
    [SerializeField] private string playTriggerName = "New Trigger";

    [Header("MusicBox EndGame")]
    [SerializeField] private Animator endGameAnimator;
    [SerializeField] private AudioSource endGameAudioSource;
    [Tooltip("Để trống để dùng chung Trigger với MusicBox.")]
    [SerializeField] private string endGameTriggerName;

    [Header("Final Door")]
    [SerializeField] private DoorScript.Door finalDoor;

    private bool clefPlaced;
    private bool hasValidTrigger;
    private bool hasValidEndGameTrigger;
    private string resolvedEndGameTriggerName;

    private void Awake()
    {
        if (musicBoxAnimator == null)
        {
            musicBoxAnimator = GetComponentInChildren<Animator>(true);
        }

        if (placementPoint == null)
        {
            placementPoint = transform;
        }

        if (clefVisual == null)
        {
            Debug.LogError("[MusicBoxSlot] Gán Clef Visual vào Inspector.", this);
        }
        else if (clefVisual == gameObject || transform.IsChildOf(clefVisual.transform))
        {
            Debug.LogError(
                "[MusicBoxSlot] Clef Visual phải là object riêng, không được chứa MusicBoxSlot.",
                this);
            clefVisual = null;
        }
        else
        {
            clefVisual.SetActive(false);
        }

        if (musicBoxAnimator == null)
        {
            Debug.LogError("[MusicBoxSlot] Không tìm thấy Animator của MusicBox.", this);
            return;
        }

        hasValidTrigger = HasAnimationTrigger();
        if (!hasValidTrigger)
        {
            Debug.LogError(
                $"[MusicBoxSlot] Animator cần có Trigger tên '{playTriggerName}'.",
                musicBoxAnimator);
        }

        resolvedEndGameTriggerName = string.IsNullOrWhiteSpace(endGameTriggerName)
            ? playTriggerName
            : endGameTriggerName;
        if (endGameAnimator != null)
        {
            hasValidEndGameTrigger = HasAnimationTrigger(
                endGameAnimator,
                resolvedEndGameTriggerName);
            if (!hasValidEndGameTrigger)
            {
                Debug.LogWarning(
                    $"[MusicBoxSlot] Animator của MusicBox_EndGame không có Trigger '{resolvedEndGameTriggerName}'.",
                    endGameAnimator);
            }
        }

        if (endGameAudioSource != null)
        {
            endGameAudioSource.playOnAwake = false;
            endGameAudioSource.Stop();
        }

        if (finalDoor == null)
        {
            Debug.LogError("[MusicBoxSlot] Gán Door component của FinalDoor vào Inspector.", this);
        }
    }

    public bool IsPartOfMusicBox(Transform target)
    {
        return target != null
            && (target == transform
                || target.IsChildOf(transform)
                || transform.IsChildOf(target));
    }

    public bool TryGetInteraction(
        InteractionContext context,
        out string prompt,
        out InteractionInputType inputType)
    {
        prompt = string.Empty;
        inputType = InteractionInputType.None;

        if (clefPlaced
            || clefVisual == null
            || musicBoxAnimator == null
            || !hasValidTrigger
            || finalDoor == null
            || context.Inventory == null
            || !context.Inventory.HasExactKey(requiredKeyId)
            || !IsPartOfMusicBox(context.HitTransform))
        {
            return false;
        }

        prompt = "PLACE CLEF IN MUSIC BOX";
        inputType = InteractionInputType.InteractKey;
        return true;
    }

    public InteractionResult Interact(InteractionContext context)
    {
        if (!TryGetInteraction(context, out _, out _))
        {
            return new InteractionResult(null);
        }

        if (!context.Inventory.TryConsumeExactKey(requiredKeyId))
        {
            return new InteractionResult("CLEF NOT FOUND IN INVENTORY.");
        }

        clefPlaced = true;
        // clefVisual.transform.SetParent(placementPoint, false);
        // clefVisual.transform.localPosition = Vector3.zero;
        // clefVisual.transform.localRotation = Quaternion.identity;
        clefVisual.SetActive(true);

        musicBoxAnimator.enabled = true;
        musicBoxAnimator.ResetTrigger(playTriggerName);
        musicBoxAnimator.SetTrigger(playTriggerName);

        TriggerEndGameMusicBox();

        finalDoor.isLocked = false;
        finalDoor.OpenDoor();

        Debug.Log(
            $"[MusicBoxSlot] Clef placed. Music Box animation triggered and '{finalDoor.name}' opened.",
            this);
        return new InteractionResult("CLEF PLACED. THE MUSIC BOX STARTS PLAYING.");
    }

    public void ResetForReplay()
    {
        clefPlaced = false;

        if (clefVisual != null)
            clefVisual.SetActive(false);

        if (musicBoxAnimator != null && musicBoxAnimator.runtimeAnimatorController != null)
        {
            musicBoxAnimator.enabled = true;
            musicBoxAnimator.ResetTrigger(playTriggerName);
            musicBoxAnimator.Rebind();
            musicBoxAnimator.Update(0f);
        }

        if (endGameAudioSource != null)
        {
            endGameAudioSource.Stop();
        }

        if (endGameAnimator != null && endGameAnimator.runtimeAnimatorController != null)
        {
            endGameAnimator.enabled = true;
            if (hasValidEndGameTrigger)
            {
                endGameAnimator.ResetTrigger(resolvedEndGameTriggerName);
            }

            endGameAnimator.Rebind();
            endGameAnimator.Update(0f);
        }

        if (finalDoor != null)
        {
            finalDoor.open = false;
            finalDoor.isLocked = true;
        }
    }

    private bool HasAnimationTrigger()
    {
        return HasAnimationTrigger(musicBoxAnimator, playTriggerName);
    }

    private bool HasAnimationTrigger(Animator animator, string triggerName)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == triggerName
                && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                return true;
            }
        }

        return false;
    }

    private void TriggerEndGameMusicBox()
    {
        // Kích hoạt nhạc và animation hộp nhạc thứ hai sau khi đặt Clef thành công.
        if (endGameAnimator != null && hasValidEndGameTrigger)
        {
            endGameAnimator.enabled = true;
            endGameAnimator.ResetTrigger(resolvedEndGameTriggerName);
            endGameAnimator.SetTrigger(resolvedEndGameTriggerName);
        }

        if (endGameAudioSource != null && !endGameAudioSource.isPlaying)
        {
            endGameAudioSource.Play();
        }
    }
}
