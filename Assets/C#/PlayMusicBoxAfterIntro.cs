using System.Collections;
using UnityEngine;

public class PlayMusicBoxAfterIntro : MonoBehaviour
{
    public AudioSource motherIntro;     // Kéo MotherVoice_Intro vào đây
    public AudioSource musicBoxAudio;   // Kéo object hộp nhạc tầng 2 vào đây
    public float delayAfterIntro = 0.5f; // Nghỉ nhẹ 0.5 giây rồi mới phát

    IEnumerator Start()
    {
        if (motherIntro != null)
        {
            // Chờ cho đến khi mẹ nói xong
            yield return new WaitWhile(() => motherIntro.isPlaying);
        }

        yield return new WaitForSeconds(delayAfterIntro);

        if (musicBoxAudio != null && !musicBoxAudio.isPlaying)
        {
            musicBoxAudio.Play();
        }
    }
}