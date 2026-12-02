using System.Collections;
using UnityEngine;

public class StageTransitionManager : MonoBehaviour
{
    [Header("1. 轉場分數門檻")]
    public int stage2ScoreThreshold = 5000;

    [Header("2. 關聯物件綁定")]
    public NewEnemySpawner enemySpawner;
    public ScrollingCloudSpawner smallCloudSpawner;
    [Tooltip("第二關黑夜背景物件 (Hierarchy 裡的 Background_2)")]
    public GameObject background2Object;

    [Header("3. 閃爍節奏設定")]
    [Tooltip("閃爍切換次數（例如 6 次代表明暗交替 3 個來回，最後固定在第二關）")]
    public int flickerCount = 6;
    [Tooltip("每次閃爍間隔秒數")]
    public float flickerInterval = 0.14f;

    public BossController bossController;

    private bool _hasTriggeredStage2 = false;

    void Start()
    {
        // 遊戲開始時確保 Background_2 先關閉，顯示第一關藍天背景
        if (background2Object != null)
        {
            background2Object.SetActive(false);
        }
    }

    void Update()
    {
        if (_hasTriggeredStage2) return;

        if (ScoreComboManager.Instance != null &&
            ScoreComboManager.Instance.GetCurrentScore() >= stage2ScoreThreshold)
        {
            _hasTriggeredStage2 = true;
            StartCoroutine(TransitionToStage2Routine());
        }
    }

    private IEnumerator TransitionToStage2Routine()
    {
        // 1. 停止生成新的第一關敵機（已經在畫面上的敵機不會被刪除，會繼續下降）
        if (enemySpawner != null)
        {
            enemySpawner.StopSpawning();
        }

        // 2. 背景 Background_2 與小雲朵同步閃爍切換（藍白 <-> 黑白）
        bool showStage2 = true;
        for (int i = 0; i < flickerCount; i++)
        {
            if (background2Object != null)
                background2Object.SetActive(showStage2);

            if (smallCloudSpawner != null)
                smallCloudSpawner.SetCloudDarkMode(showStage2);

            showStage2 = !showStage2;
            yield return new WaitForSeconds(flickerInterval);
        }

        // 3. 閃爍結束，最終固定在第二關（Background_2 開啟 + 小雲固定為黑白雲）
        if (background2Object != null)
            background2Object.SetActive(true);

        if (smallCloudSpawner != null)
            smallCloudSpawner.SetCloudDarkMode(true);

        if (bossController != null) bossController.StartBossEncounter();
    }
}