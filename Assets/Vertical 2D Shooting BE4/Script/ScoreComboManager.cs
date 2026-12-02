using UnityEngine;
using TMPro;
using DG.Tweening;

public class ScoreComboManager : MonoBehaviour
{
    public static ScoreComboManager Instance { get; private set; }

    [Header("1. 右上角分數 UI 設定")]
    public TMP_Text scoreText;
    public string scorePrefix = "SCORE: ";

    [Header("2. 連擊 (Combo) 規則設定")]
    [Tooltip("擊敗敵人後幾秒內擊敗下一隻算連擊")]
    public float comboWindow = 15f;
    [Tooltip("每次連擊額外增加的分數倍率（例如 0.1 代表 2連擊 1.1倍、3連擊 1.2倍）")]
    public float comboMultiplierStep = 0.1f;

    [Header("3. 擊殺點 Q 彈連擊飄字 Prefab (UI TMP)")]
    [Tooltip("場景中的 Canvas (RectTransform)")]
    public RectTransform canvasRect;
    [Tooltip("做好的 UI TextMeshPro 飄字 Prefab (Combo_Text)")]
    public TMP_Text worldComboPopupPrefab;
    public float popupRiseDistance = 60f; // UI 像素單位，往上飄 60 像素
    public float popupDuration = 0.85f;

    private int _currentScore = 0;
    private int _displayedScore = 0;
    private int _comboCount = 0;
    private float _lastKillTime = -999f;
    private Tween _scoreRollTween;
    private int _maxCombo = 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 開場先將文字透明度設為 0 隱藏
        if (scoreText != null)
        {
            Color c = scoreText.color;
            c.a = 0f;
            scoreText.color = c;
        }

        UpdateScoreTextImmediate(0);
    }

    void Update()
    {
        // 超過 15 秒未擊殺敵人，連擊歸零
        if (_comboCount > 0 && Time.time - _lastKillTime > comboWindow)
        {
            _comboCount = 0;
        }
    }

    /// <summary>
    /// 開戰戰機就位時顯示右上角計分板
    /// </summary>
    public void ShowScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.DOFade(1f, 0.5f).SetEase(Ease.OutQuad);
        }
    }

    /// <summary>
    /// Game Over 時淡出計分板
    /// </summary>
    public void HideScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.DOFade(0f, 0.3f);
        }
    }

    /// <summary>
    /// 敵機被擊毀時呼叫：計算連擊、加分並彈出 Q 彈連擊文字
    /// </summary>
    public void RegisterEnemyKill(int baseScore, Vector3 killWorldPos)
    {
        if (Time.time - _lastKillTime <= comboWindow)
        {
            _comboCount++;
            if (_comboCount > _maxCombo)
            {
                _maxCombo = _comboCount;
            }
        }
        else
        {
            _comboCount = 1;
        }
        _lastKillTime = Time.time;

        float multiplier = 1f + (_comboCount - 1) * comboMultiplierStep;
        int earnedScore = Mathf.RoundToInt(baseScore * multiplier);
        AddScore(earnedScore);

        if (_comboCount >= 2 && worldComboPopupPrefab != null)
        {
            SpawnComboPopup(_comboCount, killWorldPos);
        }
    }

    private void AddScore(int amount)
    {
        _currentScore += amount;

        if (scoreText != null)
        {
            _scoreRollTween?.Kill();
            _scoreRollTween = DOTween.To(
                () => _displayedScore,
                x =>
                {
                    _displayedScore = x;
                    scoreText.text = scorePrefix + _displayedScore.ToString("N0");
                },
                _currentScore,
                0.25f
            ).SetEase(Ease.OutQuad);

            scoreText.transform.DOKill(true);
            scoreText.transform.DOPunchScale(Vector3.one * 0.18f, 0.2f, 5, 0.5f);
        }
    }

    private void UpdateScoreTextImmediate(int value)
    {
        _displayedScore = value;
        if (scoreText != null)
        {
            scoreText.text = scorePrefix + value.ToString("N0");
        }
    }

    private void SpawnComboPopup(int combo, Vector3 killWorldPos)
    {
        if (canvasRect == null || worldComboPopupPrefab == null) return;

        // 1. 生成在 Canvas 底下，成為正式 UI 子物件
        TMP_Text popup = Instantiate(worldComboPopupPrefab, canvasRect);
        popup.text = $"COMBO x{combo}!";

        // 2. 將敵機死亡的世界座標轉換為 Canvas 內的正確 UI 位置
        RectTransform popupRect = popup.GetComponent<RectTransform>();
        Vector2 screenPos = Camera.main.WorldToScreenPoint(killWorldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPos,
            null, // 若 Canvas Render Mode 為 Screen Space - Overlay 傳 null；若為 Camera 則傳 Camera.main
            out Vector2 localPos
        );
        popupRect.anchoredPosition = localPos;

        // 3. Q 彈放大、往上飄並淡出
        popup.transform.localScale = Vector3.zero;
        popup.alpha = 1f;

        Sequence popupSeq = DOTween.Sequence();
        popupSeq.Append(popup.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack, 2.0f));
        popupSeq.Join(popupRect.DOAnchorPosY(localPos.y + popupRiseDistance, popupDuration).SetEase(Ease.OutCubic));
        popupSeq.Insert(popupDuration * 0.55f, DOTween.To(() => popup.alpha, x => popup.alpha = x, 0f, popupDuration * 0.45f));
        popupSeq.Insert(popupDuration * 0.65f, popup.transform.DOScale(Vector3.zero, popupDuration * 0.35f).SetEase(Ease.InBack));

        popupSeq.OnComplete(() =>
        {
            if (popup != null) Destroy(popup.gameObject);
        });
    }

    public int GetCurrentScore() => _currentScore;
    public int GetMaxCombo()
    {
        return _maxCombo;
    }
}