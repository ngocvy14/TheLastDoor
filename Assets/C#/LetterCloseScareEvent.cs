using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LetterCloseScareEvent : MonoBehaviour
{
    private int baseColorId;
    private int legacyColorId;
    private int surfaceId;

    [Header("Quái vật")]
    [SerializeField] private GameObject monster;
    [Tooltip("Thời gian quái vật xuất hiện trước khi bắt đầu tan biến.")]
    [Min(0f)]
    [SerializeField] private float standStillDuration = 4f;
    [Tooltip("Thời gian giảm Alpha về 0.")]
    [Min(0f)]
    [SerializeField] private float fadeDuration = 1.75f;
    [Tooltip("Script AI/chuyển động cần tạm tắt để quái vật đứng yên.")]
    [SerializeField] private Behaviour[] monsterBehavioursToDisable;

    [Header("Âm thanh (Tùy chọn)")]
    [Tooltip("Phát ngay khi quái vật xuất hiện.")]
    [SerializeField] private AudioSource scareAudio;

    // Lưu màu gốc để giữ nguyên RGB và chỉ giảm Alpha khi fade.
    private List<FadeMaterialState> fadeMaterials;
    private MaterialPropertyBlock propertyBlock;
    private bool hasTriggered;
    private bool hasStartedWakeUpSequence;
    private bool[] previousMonsterBehaviourStates;

    private struct FadeMaterialState
    {
        public Renderer renderer;
        public int materialIndex;
        public bool hasBaseColor;
        public Color baseColor;
        public bool hasLegacyColor;
        public Color legacyColor;
    }

    private void Awake()
    {
        baseColorId = Shader.PropertyToID("_BaseColor");
        legacyColorId = Shader.PropertyToID("_Color");
        surfaceId = Shader.PropertyToID("_Surface");
        fadeMaterials = new List<FadeMaterialState>();
        propertyBlock = new MaterialPropertyBlock();

        if (monster == null)
        {
            Debug.LogError("[LetterCloseScareEvent] Hãy gán object quái vật trong Inspector.", this);
            return;
        }

        monster.SetActive(false);
    }

    public void TriggerOnce()
    {
        if (hasTriggered)
        {
            return;
        }

        if (monster == null)
        {
            Debug.LogError("[LetterCloseScareEvent] Không thể chạy sự kiện vì chưa gán quái vật.", this);
            hasTriggered = true;
            return;
        }

        hasTriggered = true;
        CacheFadeMaterials();
        SetMaterialAlpha(1f);
        DisableMonsterBehaviours();
        monster.SetActive(true);

        if (scareAudio != null)
        {
            scareAudio.Play();
        }

        StartCoroutine(ShowAndFade());
    }

    private IEnumerator ShowAndFade()
    {
        if (standStillDuration > 0f)
        {
            yield return new WaitForSeconds(standStillDuration);
        }

        if (monster == null)
        {
            RestoreMonsterBehaviours();
            yield break;
        }

        if (fadeDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                if (monster == null)
                {
                    RestoreMonsterBehaviours();
                    yield break;
                }

                elapsed += Time.deltaTime;
                SetMaterialAlpha(1f - Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }
        }

        SetMaterialAlpha(0f);
        monster.SetActive(false);
        RestoreMonsterBehaviours();
        StartWakeUpEnding();
    }

    private void CacheFadeMaterials()
    {
        fadeMaterials.Clear();
        bool foundOpaqueMaterial = false;
        // Lấy Renderer và Material trong toàn bộ object con.
        Renderer[] renderers = monster.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer targetRenderer in renderers)
        {
            Material[] materials = targetRenderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                {
                    continue;
                }

                FadeMaterialState state = new FadeMaterialState
                {
                    renderer = targetRenderer,
                    materialIndex = i,
                    hasBaseColor = material.HasProperty(baseColorId),
                    hasLegacyColor = material.HasProperty(legacyColorId)
                };

                if (state.hasBaseColor)
                {
                    state.baseColor = material.GetColor(baseColorId);
                }

                if (state.hasLegacyColor)
                {
                    state.legacyColor = material.GetColor(legacyColorId);
                }

                if (state.hasBaseColor || state.hasLegacyColor)
                {
                    fadeMaterials.Add(state);
                }

                if (material.HasProperty(surfaceId) && material.GetFloat(surfaceId) < 0.5f)
                {
                    foundOpaqueMaterial = true;
                }
            }
        }

        if (fadeMaterials.Count == 0)
        {
            Debug.LogWarning(
                "[LetterCloseScareEvent] Không tìm thấy material có _BaseColor hoặc _Color để fade.",
                monster);
        }

        if (foundOpaqueMaterial)
        {
            Debug.LogWarning(
                "[LetterCloseScareEvent] Hãy đặt Surface Type của material quái vật thành Transparent để fade alpha hoạt động.",
                monster);
        }
    }

    private void SetMaterialAlpha(float alphaMultiplier)
    {
        // Dùng PropertyBlock để không sửa trực tiếp Material dùng chung.
        foreach (FadeMaterialState state in fadeMaterials)
        {
            if (state.renderer == null)
            {
                continue;
            }

            propertyBlock.Clear();
            state.renderer.GetPropertyBlock(propertyBlock, state.materialIndex);

            if (state.hasBaseColor)
            {
                Color color = state.baseColor;
                color.a *= alphaMultiplier;
                propertyBlock.SetColor(baseColorId, color);
            }

            if (state.hasLegacyColor)
            {
                Color color = state.legacyColor;
                color.a *= alphaMultiplier;
                propertyBlock.SetColor(legacyColorId, color);
            }

            state.renderer.SetPropertyBlock(propertyBlock, state.materialIndex);
        }
    }

    private void DisableMonsterBehaviours()
    {
        if (monsterBehavioursToDisable == null)
        {
            return;
        }

        previousMonsterBehaviourStates = new bool[monsterBehavioursToDisable.Length];
        for (int i = 0; i < monsterBehavioursToDisable.Length; i++)
        {
            Behaviour behaviour = monsterBehavioursToDisable[i];
            if (behaviour == null || behaviour == scareAudio)
            {
                continue;
            }

            previousMonsterBehaviourStates[i] = behaviour.enabled;
            behaviour.enabled = false;
        }
    }

    private void RestoreMonsterBehaviours()
    {
        if (monsterBehavioursToDisable == null || previousMonsterBehaviourStates == null)
        {
            return;
        }

        for (int i = 0; i < monsterBehavioursToDisable.Length; i++)
        {
            if (monsterBehavioursToDisable[i] != null)
            {
                monsterBehavioursToDisable[i].enabled = previousMonsterBehaviourStates[i];
            }
        }

        previousMonsterBehaviourStates = null;
    }

    private void StartWakeUpEnding()
    {
        if (hasStartedWakeUpSequence)
        {
            return;
        }

        hasStartedWakeUpSequence = true;
        WakeUpEnding ending = FindObjectOfType<WakeUpEnding>();
        if (ending != null)
        {
            ending.StartWakeUpSequence(); // DÒNG MỚI: bắt đầu ending sau khi quái vật tan biến
        }
        else
        {
            Debug.LogWarning("[LetterCloseScareEvent] Không tìm thấy WakeUpEnding trong Scene.", this);
        }
    }

    private void OnDisable()
    {
        if (monster != null && monster.activeSelf)
        {
            monster.SetActive(false);
        }

        RestoreMonsterBehaviours();
    }
}
