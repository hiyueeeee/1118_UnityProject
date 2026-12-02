using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using DG.Tweening;

public class GameOverManager : MonoBehaviour
{
    [Header("1. UI 元件綁定")]
    public RectTransform gameOverTextRect;
    public RectTransform restartButtonRect;
    public RectTransform quitButtonRect;
    public Button restartButton;
    public Button quitButton;
    
    [Header("2. 進場動畫偏移與時間")]
    public float textStartOffsetY = 500f;    // 失敗文字從上方往下掉的距離
    public float buttonStartOffsetY = -450f; // 兩顆按鈕從底部往上升的距離
    public float animDuration = 0.75f;

    [Header("3. 開戰關聯腳本 (用來停止出怪與清空畫面)")]
    public NewEnemySpawner enemySpawner;
    public CanvasGroup hpBarCanvasGroup;
    public CanvasGroup upgradeBarCanvasGroup;

    private Vector2 _textTargetPos;
    private Vector2 _restartTargetPos;
    private Vector2 _quitTargetPos;
    private bool _isInitialized = false;

    void Awake()
    {
        InitPositions();
        gameObject.SetActive(false); // 遊戲開始時先隱藏整個 Game Over 面板
    }

    private void InitPositions()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        if (gameOverTextRect != null)
            _textTargetPos = gameOverTextRect.anchoredPosition;

        if (restartButtonRect != null)
            _restartTargetPos = restartButtonRect.anchoredPosition;

        if (quitButtonRect != null)
            _quitTargetPos = quitButtonRect.anchoredPosition;

        if (restartButton != null)
            restartButton.onClick.AddListener(OnRestartClicked);

        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuitClicked);
    }

    /// <summary>
    /// 由 PlayerHealth 在血量歸零時呼叫
    /// </summary>
    public void TriggerGameOver()
    {
        InitPositions();
        gameObject.SetActive(true);

        // 1. 停止生成新敵機，並清空畫面上所有殘留物件
        if (enemySpawner != null)
        {
            enemySpawner.StopSpawning();
        }
        ClearBattlefield();

        // 隱藏左上角血條
        if (hpBarCanvasGroup != null)
        {
            hpBarCanvasGroup.DOFade(0f, 0.3f);
        }

        if (upgradeBarCanvasGroup != null)
        {
            upgradeBarCanvasGroup.DOFade(0f, 0.3f);
        }

        ScoreComboManager.Instance?.HideScoreUI();

        // 2. 將失敗文字移到上方、兩顆按鈕移到底部，並先鎖定按鈕點擊
        if (restartButton != null) restartButton.interactable = false;
        if (quitButton != null) quitButton.interactable = false;

        if (gameOverTextRect != null)
            gameOverTextRect.anchoredPosition = _textTargetPos + new Vector2(0f, textStartOffsetY);

        if (restartButtonRect != null)
            restartButtonRect.anchoredPosition = _restartTargetPos + new Vector2(0f, buttonStartOffsetY);

        if (quitButtonRect != null)
            quitButtonRect.anchoredPosition = _quitTargetPos + new Vector2(0f, buttonStartOffsetY);

        // 3. 播放 Q 彈進場序列
        Sequence gameOverSeq = DOTween.Sequence();

        // 失敗文字由上方 Q 彈降下到定位
        if (gameOverTextRect != null)
        {
            gameOverSeq.Append(
                gameOverTextRect.DOAnchorPos(_textTargetPos, animDuration)
                    .SetEase(Ease.OutBack, 1.5f)
            );
        }

        // 重新遊玩按鈕與退出遊戲按鈕由底部 Q 彈上升到定位（可加 0.1 秒交錯感）
        if (restartButtonRect != null)
        {
            gameOverSeq.Insert(0.25f,
                restartButtonRect.DOAnchorPos(_restartTargetPos, animDuration)
                    .SetEase(Ease.OutBack, 1.5f)
            );
        }

        if (quitButtonRect != null)
        {
            gameOverSeq.Insert(0.35f,
                quitButtonRect.DOAnchorPos(_quitTargetPos, animDuration)
                    .SetEase(Ease.OutBack, 1.5f)
            );
        }

        gameOverSeq.OnComplete(() =>
        {
            if (restartButton != null) restartButton.interactable = true;
            if (quitButton != null) quitButton.interactable = true;
        });
    }

    /// <summary>
    /// 清空場上所有敵機、敵彈、玩家子彈與掉落物（保留背景雲層）
    /// </summary>
    private void ClearBattlefield()
    {
        foreach (var enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            Destroy(enemy.gameObject);

        foreach (var eBullet in FindObjectsByType<NewEnemyBullet>(FindObjectsSortMode.None))
            Destroy(eBullet.gameObject);

        foreach (var pBullet in FindObjectsByType<PlayerBullet>(FindObjectsSortMode.None))
            Destroy(pBullet.gameObject);

        foreach (var item in FindObjectsByType<UpgradePickup>(FindObjectsSortMode.None))
            Destroy(item.gameObject);
    }

    private void OnRestartClicked()
    {
        restartButton.interactable = false;
        quitButton.interactable = false;

        // 清理所有正在執行的 DOTween 動畫，避免切場景報錯
        DOTween.KillAll();

        // 設定旗標：重載場景後直接進入戰鬥，跳過標題畫面！
        MainMenuController.SkipIntroOnNextLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnQuitClicked()
    {
        quitButton.interactable = false;
        Debug.Log("退出遊戲！");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}