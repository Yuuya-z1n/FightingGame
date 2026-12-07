using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartStage : MonoBehaviour
{
    // 現在のステージを再ロードする
    public void RestartCurrentStage()
    {
        // Menuによって停止している時間を元に戻す
        Time.timeScale = 1f;

        // 現在のシーンを再ロード
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}
