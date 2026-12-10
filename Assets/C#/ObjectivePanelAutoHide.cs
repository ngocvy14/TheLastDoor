using System.Collections;
using UnityEngine;

public class ObjectivePanelAutoHide : MonoBehaviour
{
    private const float InitialDelay = 2f;
    private const float DisplayDuration = 4f;

    private IEnumerator Start()
    {
        Transform objectivePanel = transform.Find("Pnl_Objective");
        if (objectivePanel == null)
        {
            Debug.LogError("[ObjectivePanelAutoHide] Không tìm thấy Pnl_Objective bên trong Canvas_HUD.", this);
            yield break;
        }

        objectivePanel.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(InitialDelay);

        objectivePanel.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(DisplayDuration);
        objectivePanel.gameObject.SetActive(false);
    }
}
