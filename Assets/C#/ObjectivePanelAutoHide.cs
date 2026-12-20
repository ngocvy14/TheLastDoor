using System.Collections;
using TMPro;
using UnityEngine;

public class ObjectivePanelAutoHide : MonoBehaviour
{
    private const float InitialDelay = 5f;       // Chờ 5 giây sau khi vào game rồi hiện phụ đề
    private const float SubtitleDuration = 3f;   // Hiện "Mommy?" trong 3 giây
    private const float DelayBetween = 2f;       // Nghỉ 2 giây sau khi tắt phụ đề
    private const float DisplayDuration = 3f;    // Hiện "Find your mommy" trong 4 giây
    private const string SubtitleText = "Mommy?";
    private const string ObjectiveText = "Find your mommy";

    private IEnumerator Start()
    {
        Transform objectivePanel = transform.Find("Pnl_Objective");
        if (objectivePanel == null)
        {
            Debug.LogError("[ObjectivePanelAutoHide] Không tìm thấy Pnl_Objective bên trong Canvas_HUD.", this);
            yield break;
        }

        Transform subtitlePanel = transform.Find("Pnl_Subtitles");
        if (subtitlePanel == null)
        {
            Debug.LogError("[ObjectivePanelAutoHide] Không tìm thấy Pnl_Subtitles bên trong Canvas_HUD.", this);
            yield break;
        }

        TMP_Text subtitle = subtitlePanel.GetComponentInChildren<TMP_Text>(true);
        if (subtitle == null)
        {
            Debug.LogError("[ObjectivePanelAutoHide] Không tìm thấy TextMeshPro bên trong Pnl_Subtitles.", this);
            yield break;
        }

        TMP_Text objective = objectivePanel.GetComponentInChildren<TMP_Text>(true);
        if (objective == null)
        {
            Debug.LogError("[ObjectivePanelAutoHide] Không tìm thấy TextMeshPro bên trong Pnl_Objective.", this);
            yield break;
        }

        objectivePanel.gameObject.SetActive(false);
        subtitlePanel.gameObject.SetActive(false);
        
        if (InitialDelay > 0f)
            yield return new WaitForSecondsRealtime(InitialDelay);

        // 1. Hiện "Mommy?" trong 3 giây
        subtitle.text = SubtitleText;
        subtitlePanel.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(SubtitleDuration);
        subtitlePanel.gameObject.SetActive(false);

        // 2. Đợi 2 giây sau
        yield return new WaitForSecondsRealtime(DelayBetween);

        // 3. Hiện "Find your mommy" trong 4 giây
        objective.text = ObjectiveText;
        objectivePanel.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(DisplayDuration);
        objectivePanel.gameObject.SetActive(false);
    }
}