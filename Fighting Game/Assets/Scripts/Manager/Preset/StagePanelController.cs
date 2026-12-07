using UnityEngine;
using System.Collections;

public class StagePanelController : MonoBehaviour
{
    [Header("表示するPanel")]
    [SerializeField] private GameObject presetPanel;
    [SerializeField] private GameObject attackCustomPanel;

    private IEnumerator Start()
    {
       // Debug.Log("StagePanelController開始");

        presetPanel.SetActive(false);
        attackCustomPanel.SetActive(false);

        yield return null;

      //  Debug.Log("選択されたPanel：" + StageStartSettings.SelectedPanel);
       // Debug.Log("AttackCustomPanel参照：" + attackCustomPanel.name);

        switch (StageStartSettings.SelectedPanel)
        {
            case StageStartSettings.StartPanel.Preset:
             //   Debug.Log("PresetPanelを開きます");
                presetPanel.SetActive(true);
                break;

            case StageStartSettings.StartPanel.AttackCustom:
              //  Debug.Log("CustomMenuを開きます");

                attackCustomPanel.SetActive(true);
                //Debug.Log("表示対象：" + attackCustomPanel.name);
              //  Debug.Log("表示対象ID：" + attackCustomPanel.GetInstanceID());

                Transform parent = attackCustomPanel.transform;

                while (parent != null)
                {
                   // Debug.Log(
                   //     parent.name +
                  //      " / ID：" + parent.gameObject.GetInstanceID() +
                  //      " / activeSelf：" + parent.gameObject.activeSelf +
                 //       " / activeInHierarchy：" + parent.gameObject.activeInHierarchy
                 //   );

                    parent = parent.parent;
                }

             //   Debug.Log("CustomMenu activeSelf：" + attackCustomPanel.activeSelf);
              //  Debug.Log("CustomMenu activeInHierarchy：" + attackCustomPanel.activeInHierarchy);
                break;
        }
    }
}