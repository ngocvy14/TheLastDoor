using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerInventory))]
public class ClefPickupEffects : MonoBehaviour
{
    [SerializeField] private string clefKeyId = "Clef";
    [SerializeField] private Renderer[] lampShadeRenderers;
    [SerializeField] private Material lampOnMaterial;  // Kéo Mat_LightCeiling vào đây
    [SerializeField] private Material lampOffMaterial; // Kéo Mat_LightCeiling_Off vào đây
    [SerializeField] private DoorScript.Door bedroomDoor;
    [SerializeField] private GameObject blinkingLightRoot;
    [SerializeField, Min(0.05f)] private float blinkInterval = 0.2f;
    [SerializeField, Min(0.1f)] private float blinkDuration = 5f;
    [SerializeField] private QuaiVatSequence quaiVatSequence;
    [SerializeField] private KeyItem clefItem;

    private PlayerInventory inventory;
    private Light[] blinkingLights;
    private Coroutine blinkCoroutine;
    private bool effectsTriggered;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();

        if (blinkingLightRoot != null)
            blinkingLights = blinkingLightRoot.GetComponentsInChildren<Light>(true);

        if (clefItem == null)
        {
            KeyItem[] keyItems = FindObjectsByType<KeyItem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (KeyItem keyItem in keyItems)
            {
                if (string.Equals(
                    keyItem.keyId,
                    clefKeyId,
                    System.StringComparison.OrdinalIgnoreCase))
                {
                    clefItem = keyItem;
                    break;
                }
            }
        }
    }

    private void OnEnable()
    {
        inventory.OnKeyCollected += HandleKeyCollected;
    }

    private void OnDisable()
    {
        inventory.OnKeyCollected -= HandleKeyCollected;
    }

    private void HandleKeyCollected(string keyId)
    {
        if (effectsTriggered
            || !string.Equals(keyId, clefKeyId, System.StringComparison.OrdinalIgnoreCase))
            return;

        effectsTriggered = true;

        if (bedroomDoor != null)
        {
            bedroomDoor.isLocked = false;
            bedroomDoor.OpenDoor();
        }
        else
        {
            Debug.LogError("[ClefPickupEffects] Chưa gán Door của Cua_PhongNgu.", this);
        }

        if (blinkingLights == null || blinkingLights.Length == 0)
        {
            Debug.LogError("[ClefPickupEffects] Không tìm thấy Light dưới Blinking Light Root.", this);
            return;
        }

        blinkCoroutine = StartCoroutine(BlinkLights());
    }

    public bool ResetForReplay()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        if (clefItem == null)
        {
            Debug.LogError("[ClefPickupEffects] Không tìm thấy KeyItem của Clef để phục hồi.", this);
            return false;
        }

        if (!clefItem.ResetForReplay(inventory))
            return false;

        inventory.RemoveKey(clefKeyId);
        effectsTriggered = false;
        SetLights(true);

        if (bedroomDoor != null)
        {
            bedroomDoor.open = false;
            bedroomDoor.isLocked = true;
        }

        return true;
    }

    private IEnumerator BlinkLights()
    {
        float elapsed = 0f;
        bool turnOn = false;

        while (elapsed < blinkDuration)
        {
            SetLights(turnOn);
            turnOn = !turnOn;

            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        SetLights(false);

        if (quaiVatSequence == null)
        {
            Debug.LogError("[ClefPickupEffects] Chưa gán QuaiVatSequence.", this);
            blinkCoroutine = null;
            yield break;
        }

        blinkCoroutine = null;
        quaiVatSequence.BeginSequence();
    }

    private void SetLights(bool isOn)
    {
        if (blinkingLights != null)
        {
            foreach (Light lightComponent in blinkingLights)
            {
                if (lightComponent != null)
                    lightComponent.enabled = isOn;
            }
        }

        if (lampShadeRenderers == null)
            return;

        Material targetMat = isOn ? lampOnMaterial : lampOffMaterial;
        if (targetMat == null)
            return;

        foreach (Renderer renderer in lampShadeRenderers)
        {
            if (renderer != null)
                renderer.material = targetMat;
        }
    }
}