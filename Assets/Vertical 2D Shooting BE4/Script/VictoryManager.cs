using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using DG.Tweening;

public class VictoryManager : MonoBehaviour
{
    public static VictoryManager Instance { get; private set; }

    [Header("1. 勝利結算 UI 元件 (請放在 Canvas 下)")]
    public GameObject victoryPanel;
    public RectTransform victoryTextRect;
    public TMP_Text finalScoreText;
    public TMP_Text maxComboText;
    public Button restartButton;
    public Button exitButton;

    [Header("2. 隱藏戰鬥中的 HUD 元件")]
    public CanvasGroup hpBarCanvasGroup;
    public CanvasGroup upgradeBarCanvasGroup;
    public CanvasGroup wingmanUiCanvasGroup;

    [Header("3. 動畫與打字機設定")]
    public string scoreResultPrefix = "FINAL SCORE: ";
    public string maxComboPrefix = "MAX COMBO: x";
    public float typewriterDuration = 1.0f;

    private Vector3 _victoryTextOriginalScale;
    private Vector3 _restartBtnOriginalScale;
    private Vector3 _exitBtnOriginalScale;
    private bool _hasTriggeredVictory = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (victoryTextRect != null) _victoryTextOriginalScale = victoryTextRect.localScale;
        if (restartButton != null)
        {
            _restartBtnOriginalScale = restartButton.transform.localScale;
            restartButton.onClick.AddListener(OnRestartClicked);
        }
        if (exitButton != null)
        {
            _exitBtnOriginalScale = exitButton.transform.localScale;
            exitButton.onClick.AddListener(OnExitClicked);
        }

        if (victoryPanel != null) victoryPanel.SetActive(false);
    }

    /// <summary>
    /// Boss 退場完成後呼叫，依序播放勝利標題 -> 分數打字機 -> 退出/重玩按鈕
    /// </summary>
    public void TriggerVictory()
    {
        if (_hasTriggeredVictory) return;
        _hasTriggeredVictory = true;

        // 1. 隱藏左上角血條、升級條、小機組圖示與右上角即時分數
        if (hpBarCanvasGroup != null) hpBarCanvasGroup.DOFade(0f, 0.3f);
        if (upgradeBarCanvasGroup != null) upgradeBarCanvasGroup.DOFade(0f, 0.3f);
        if (wingmanUiCanvasGroup != null) wingmanUiCanvasGroup.DOFade(0f, 0.3f);
        if (ScoreComboManager.Instance != null) ScoreComboManager.Instance.HideScoreUI();

        // 2. 初始化結算面板與元件初始狀態
        if (victoryPanel != null) victoryPanel.SetActive(true);

        if (victoryTextRect != null)
        {
            victoryTextRect.localScale = Vector3.zero;
        }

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

        if (restartButton != null)
        {
            restartButton.interactable = false;
            restartButton.transform.localScale = Vector3.zero;
        }
        if (exitButton != null)
        {
            exitButton.interactable = false;
            exitButton.transform.localScale = Vector3.zero;
        }

        // 3. 依序執行：勝利文字 Q 彈出現 -> 分數文字打字機 -> 按鈕 Q 彈出現
        Sequence winSeq = DOTween.Sequence();

        // Step A: 成功標題文字（與 GameOver 相同的 OutBack 彈性動態）
        if (victoryTextRect != null)
        {
            winSeq.Append(victoryTextRect.DOScale(_victoryTextOriginalScale, 0.55f).SetEase(Ease.OutBack, 1.8f));
        }

        // Step B-1: 分數統計文字打字機出現
        if (finalScoreText != null)
        {
            winSeq.AppendInterval(0.15f);
            winSeq.Append(DOTween.To(
                () => finalScoreText.maxVisibleCharacters,
                x => finalScoreText.maxVisibleCharacters = x,
                fullScoreString.Length,
                typewriterDuration
            ).SetEase(Ease.Linear));
        }

        // Step B-2: 最高連擊數文字緊接著打字機出現
        if (maxComboText != null)
        {
            winSeq.AppendInterval(0.1f);
            winSeq.Append(DOTween.To(
                () => maxComboText.maxVisibleCharacters,
                x => maxComboText.maxVisibleCharacters = x,
                fullComboString.Length,
                typewriterDuration * 0.7f
            ).SetEase(Ease.Linear));
        }

        // Step C: 最後出現退出按鈕和重新遊玩按鈕（與 GameOver 畫面一致）
        winSeq.AppendInterval(0.2f);
        if (exitButton != null)
        {
            winSeq.Append(exitButton.transform.DOScale(_exitBtnOriginalScale, 0.35f).SetEase(Ease.OutBack, 1.8f));
        }
        if (restartButton != null)
        {
            winSeq.Join(restartButton.transform.DOScale(_restartBtnOriginalScale, 0.35f).SetEase(Ease.OutBack, 1.8f));
        }

        winSeq.OnComplete(() =>
        {
            if (restartButton != null) restartButton.interactable = true;
            if (exitButton != null) exitButton.interactable = true;
        });
    }

    private void OnRestartClicked()
    {
        if (restartButton != null) restartButton.interactable = false;
        if (exitButton != null) exitButton.interactable = false;

        DOTween.KillAll();
        MainMenuController.SkipIntroOnNextLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnExitClicked()
    {
        if (exitButton != null) exitButton.interactable = false;
        Debug.Log("退出遊戲！");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}