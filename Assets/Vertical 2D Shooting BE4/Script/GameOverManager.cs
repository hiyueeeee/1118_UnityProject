using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using DG.Tweening;

public class GameOverManager : MonoBehaviour
{
    [Header("1. UI 元件綁定")]
    public RectTransform gameOverTextRect;
    public TMP_Text finalScoreText;      // 新增：最終得分 UI 文字
    public TMP_Text maxComboText;        // 新增：最高連擊數 UI 文字
    public RectTransform restartButtonRect;
    public RectTransform quitButtonRect;
    public Button restartButton;
    public Button quitButton;

    [Header("2. 進場動畫偏移與打字機設定")]
    public float textStartOffsetY = 500f;    // 失敗文字從上方往下掉的距離
    public float buttonStartOffsetY = -450f; // 兩顆按鈕從底部往上升的距離
    public float animDuration = 0.75f;
    public string scoreResultPrefix = "FINAL SCORE: ";
    public string maxComboPrefix = "MAX COMBO: x";
    public float typewriterDuration = 0.8f;

    [Header("3. 開戰關聯腳本 (用來停止出怪與清空畫面)")]
    public NewEnemySpawner enemySpawner;
    public BossController bossController;
    public CanvasGroup hpBarCanvasGroup;
    public CanvasGroup upgradeBarCanvasGroup;
    public CanvasGroup wingmanUiCanvasGroup;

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

        // 1. 停止生成新敵機、讓 Boss 停火撤退，並清空畫面上所有殘留物件
        if (enemySpawner != null)
        {
            enemySpawner.StopSpawning();
        }
        if (bossController != null)
        {
            bossController.RetreatOnGameOver();
        }
        ClearBattlefield();

        // 隱藏左上角血條、升級條與橘色小機組 UI
        if (hpBarCanvasGroup != null)
        {
            hpBarCanvasGroup.DOFade(0f, 0.3f);
        }

        if (upgradeBarCanvasGroup != null)
        {
            upgradeBarCanvasGroup.DOFade(0f, 0.3f);
        }

        if (wingmanUiCanvasGroup != null)
        {
            wingmanUiCanvasGroup.DOKill();
            wingmanUiCanvasGroup.DOFade(0f, 0.3f);
        }

        ScoreComboManager.Instance?.HideScoreUI();

        // 2. 讀取本局最終得分與最高連擊數，並先隱藏字元準備打字機動畫
        int finalScore = ScoreComboManager.Instance != null ? ScoreComboManager.Instance.GetCurrentScore() : 0;
        int maxCombo = ScoreComboManager.Instance != null ? ScoreComboManager.Instance.GetMaxCombo() : 0;

        string fullScoreString = $"{scoreResultPrefix}{finalScore:N0}";
        string fullComboString = $"{maxComboPrefix}{maxCombo}";

        if (finalScoreText != null)
        {
            finalScoreText.text = fullScoreString;
            finalScoreText.maxVisibleCharacters = 0;
        }

        if (maxComboText != null)
        {
            maxComboText.text = fullComboString;
            maxComboText.maxVisibleCharacters = 0;
        }

        // 3. 將失敗文字移到上方、兩顆按鈕移到底部，並先鎖定按鈕點擊
        if (restartButton != null) restartButton.interactable = false;
        if (quitButton != null) quitButton.interactable = false;

        if (gameOverTextRect != null)
            gameOverTextRect.anchoredPosition = _textTargetPos + new Vector2(0f, textStartOffsetY);

        if (restartButtonRect != null)
            restartButtonRect.anchoredPosition = _restartTargetPos + new Vector2(0f, buttonStartOffsetY);

        if (quitButtonRect != null)
            quitButtonRect.anchoredPosition = _quitTargetPos + new Vector2(0f, buttonStartOffsetY);

        // 4. 播放 Q 彈進場序列：標題降下 -> 分數打字機 -> 連擊打字機 -> 兩顆按鈕升起
        Sequence gameOverSeq = DOTween.Sequence();

        // Step A: 失敗文字由上方 Q 彈降下到定位
        if (gameOverTextRect != null)
        {
            gameOverSeq.Append(
                gameOverTextRect.DOAnchorPos(_textTargetPos, animDuration)
                    .SetEase(Ease.OutBack, 1.5f)
            );
        }

        // Step B-1: 最終得分文字在原設定位置像打字機一樣逐字出現
        if (finalScoreText != null)
        {
            gameOverSeq.AppendInterval(0.1f);
            gameOverSeq.Append(DOTween.To(
                () => finalScoreText.maxVisibleCharacters,
                x => finalScoreText.maxVisibleCharacters = x,
                fullScoreString.Length,
                typewriterDuration
            ).SetEase(Ease.Linear));
        }

        // Step B-2: 最高連擊數文字緊接著打字機出現
        if (maxComboText != null)
        {
            gameOverSeq.AppendInterval(0.08f);
            gameOverSeq.Append(DOTween.To(
                () => maxComboText.maxVisibleCharacters,
                x => maxComboText.maxVisibleCharacters = x,
                fullComboString.Length,
                typewriterDuration * 0.7f
            ).SetEase(Ease.Linear));
        }

        // Step C: 重新遊玩按鈕與退出遊戲按鈕由底部 Q 彈上升到定位
        if (restartButtonRect != null)
        {
            gameOverSeq.Append(
                restartButtonRect.DOAnchorPos(_restartTargetPos, animDuration)
                    .SetEase(Ease.OutBack, 1.5f)
            );
        }

        if (quitButtonRect != null)
        {
            gameOverSeq.Join(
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
        foreach (var enemy in FindObjectsByType<EnemyController>())
            Destroy(enemy.gameObject);

        foreach (var eBullet in FindObjectsByType<NewEnemyBullet>())
            Destroy(eBullet.gameObject);

        foreach (var pBullet in FindObjectsByType<PlayerBullet>())
            Destroy(pBullet.gameObject);

        foreach (var item in FindObjectsByType<UpgradePickup>())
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