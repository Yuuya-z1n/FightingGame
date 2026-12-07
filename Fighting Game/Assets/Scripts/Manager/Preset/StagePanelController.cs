using UnityEngine;

public class StagePanelController : MonoBehaviour
{
    [Header("表示するPanel")]
    [SerializeField] private GameObject presetPanel;
    [SerializeField] private GameObject attackCustomPanel;

    private void Start()
    {
        // 最初に両方閉じる
        presetPanel.SetActive(false);
        attackCustomPanel.SetActive(false);

        // Title画面で選択したPanelを開く
        switch (StageStartSettings.SelectedPanel)
        {
            case StageStartSettings.StartPanel.Preset:
                presetPanel.SetActive(true);
                break;

            case StageStartSettings.StartPanel.AttackCustom:
                attackCustomPanel.SetActive(true);
                break;
        }
    }
}