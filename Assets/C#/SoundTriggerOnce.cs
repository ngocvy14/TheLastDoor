using System.Collections;
using UnityEngine;

public class SoundTriggerOnce : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;

    [Header("Hiệu ứng sét đánh (Tùy chọn)")]
    [SerializeField] private Light lightningLight;
    [SerializeField] private float peakIntensity = 15f; // Độ sáng mạnh nhất lúc chớp

    private bool hasPlayed = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasPlayed) return;

        if (other.GetComponentInParent<FirstPersonAudio>() != null || other.name.Contains("First Person Controller"))
        {
            if (audioSource != null)
            {
                audioSource.Play();
            }

            if (lightningLight != null)
            {
                StartCoroutine(FlashLightning());
            }

            hasPlayed = true;
        }
    }

    private IEnumerator FlashLightning()
    {
        lightningLight.enabled = true;

        // Chớp lần 1 (sáng bừng lên rất nhanh)
        lightningLight.intensity = peakIntensity;
        yield return new WaitForSeconds(0.1f);
        lightningLight.intensity = peakIntensity * 0.2f;
        yield return new WaitForSeconds(0.08f);

        // Chớp lần 2 (nháy lại 1 cái cho giống sét thật)
        lightningLight.intensity = peakIntensity * 0.8f;
        yield return new WaitForSeconds(0.12f);

        // Tắt dần về tối
        float elapsed = 0f;
        float fadeTime = 0.5f;
        float startIntensity = lightningLight.intensity;

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            lightningLight.intensity = Mathf.Lerp(startIntensity, 0f, elapsed / fadeTime);
            yield return null;
        }

        lightningLight.intensity = 0f;
        lightningLight.enabled = false;
    }
}