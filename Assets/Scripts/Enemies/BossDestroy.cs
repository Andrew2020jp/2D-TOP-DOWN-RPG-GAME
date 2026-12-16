using UnityEngine;
using System.Collections; // Coroutines / コルーチン / 协程

public class BossDestroy : MonoBehaviour
{
    // Assign the exit in the Inspector. / Inspector で出口を指定。/ 在检查器中指定出口。
    [SerializeField]
    private GameObject targetGameObject; // Exit / 出口オブジェクト / 出口物体

    private void Start()
    {
        // Close after 0.1 s. / 0.1 秒後に閉じる。/ 0.1 秒后关闭。
        StartCoroutine(DeactivateGameObjectAfterDelay(0.1f));
    }

    // Delayed closure / 遅延処理 / 延迟关闭
    private IEnumerator DeactivateGameObjectAfterDelay(float delay)
    {
        // Wait for the delay. / 指定時間待つ。/ 等待指定时间。
        yield return new WaitForSeconds(delay);

        // Close the exit on entry. / 入場時に出口を閉じる。/ 入场时关闭出口。
        if (targetGameObject != null)
        {
            targetGameObject.SetActive(false);
        }
    }

    // On boss removal / ボス消滅時 / Boss 销毁时
    private void OnDestroy()
    {
        // Reopen the exit. / 出口を開く。/ 重新开放出口。
        if (targetGameObject != null)
        {
            targetGameObject.SetActive(true);
        }
    }

    // BossCD hides a boss that is still on its respawn timer. Keep the exit
    // open then too, even if a slow first frame let the close routine run.
    private void OnDisable()
    {
        if (targetGameObject != null)
        {
            targetGameObject.SetActive(true);
        }
    }
}
