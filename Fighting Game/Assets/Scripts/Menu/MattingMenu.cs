using UnityEngine;
using UnityEngine.SceneManagement;

public class MattingMenu : MonoBehaviour
{
    [Header("タイトルシーン名")]
    [SerializeField] private string MattingSceneName = "GameScene";

    // タイトルシーンへ戻る
    public void GoToMatting()
    {
        if (string.IsNullOrEmpty(MattingSceneName))
        {
            Debug.LogError("マッチングシーン名が設定されていません。");
            return;
        }

        Debug.Log("マッチングシーンへ戻ります。");

        // ポーズ中でもシーンを切り替えられるようにする
        Time.timeScale = 1f;

        UnityEngine.SceneManagement.SceneManager.LoadScene(MattingSceneName);
    }
}
