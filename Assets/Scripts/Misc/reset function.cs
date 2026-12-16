using UnityEngine;
using UnityEngine.SceneManagement;
using Cinemachine;

public class resetfunction : MonoBehaviour
{
    public GameObject player;                   // Player / プレイヤー / 玩家
    public string spawnPointName = "SpawnPoint";
    public CinemachineVirtualCamera vcam;       // Camera / カメラ / 摄像机

    public void Restart()
    {
        // Reset the flag. / フラグを戻す。/ 重置标记。
        if (FlagHolder.Instance != null)
        {
            FlagHolder.Instance.isSpecialEnemyDefeated = false;
            Debug.Log("Flag has been lowered. The path will be blocked again.");
        }

        if (EconomyManager.Instance != null)
        {
            EconomyManager.Instance.ResetGold();
            Debug.Log("Gold has been reset.");
        }

        if (Stamina.Instance != null)
        {
            Stamina.Instance.ResetStamina();
            Debug.Log("Stamina has been reset.");
        }

        // Reload Lantern Wood. / Lantern Wood を再読込。/ 重新加载 Lantern Wood。
        SceneManager.LoadScene(Cinderport.HarborPlaces.BuildName(Cinderport.HarborPlaces.LanternWood));
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (EconomyManager.Instance != null)
        {
            EconomyManager.Instance.UpdateGoldUI();
            Debug.Log("Gold UI has been updated.");
        }

        // Locate the player. / プレイヤーを探す。/ 查找玩家。
        if (player == null)
            player = GameObject.FindWithTag("Player");

        if (player != null)
        {
            // Restore health by reflection. / リフレクションで体力を戻す。/ 通过反射恢复生命。
            var healthComp = player.GetComponent<PlayerHealth>();
            if (healthComp != null)
            {
                var type = typeof(PlayerHealth);
                var currentField = type.GetField("currentHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var maxField = type.GetField("maxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (currentField != null && maxField != null)
                {
                    int maxHealth = (int)maxField.GetValue(healthComp);
                    currentField.SetValue(healthComp, maxHealth);

                    // Refresh the health bar. / HP ゲージを更新。/ 更新血条。
                    var updateMethod = type.GetMethod("UpdateHealthSlider", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (updateMethod != null)
                        updateMethod.Invoke(healthComp, null);
                }
            }
        }

        // Return to spawn. / 初期位置に戻す。/ 回到出生点。
        GameObject sp = GameObject.Find(spawnPointName);
        if (sp != null && player != null)
            player.transform.position = sp.transform.position;

        // Rebind the camera. / カメラを再接続。/ 重新绑定摄像机。
        if (vcam == null)
            vcam = FindObjectOfType<CinemachineVirtualCamera>();
        if (vcam != null && player != null)
            vcam.Follow = player.transform;

        // Unsubscribe after one load. / 読込後に購読解除。/ 加载后取消订阅。
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerHealth.Instance.TOWN_TEXT = Cinderport.HarborPlaces.LanternWood;
        Debug.Log("Lantern Wood reloaded and player reset.");
    }
}
