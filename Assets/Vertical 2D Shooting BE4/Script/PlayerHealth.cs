using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class PlayerHealth : MonoBehaviour
{
    [Header("1. 血量設定")]
    public int maxHp = 5;
    public int currentHp;

    [Header("2. 受傷無敵與閃爍設定")]
    [Tooltip("受傷後的無敵時間（秒）")]
    public float invincibilityDuration = 1.2f;
    [Tooltip("無敵期間閃爍間隔（秒）")]
    public float flashInterval = 0.08f;

    [Header("3. 血條 UI 設定")]
    [Tooltip("左上角的血條 Slider")]
    public Slider hpSlider;
    [Tooltip("用來控制整組血條顯示/隱藏的 CanvasGroup")]
    public CanvasGroup hpBarCanvasGroup;

    [Header("4. 特效與失敗結算")]
    public GameObject playerExplosionPrefab;
    public GameOverManager gameOverManager; // ← 替換原本單純的 gameOverPanel


    private SpriteRenderer _sr;
    private bool _isInvincible = false;
    private bool _isDead = false;

    void Awake()
    {
        currentHp = maxHp;
        _sr = GetComponent<SpriteRenderer>();

        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHp;
            hpSlider.value = currentHp;
        }

        // 開場標題畫面時先隱藏血條
        if (hpBarCanvasGroup != null)
        {
            hpBarCanvasGroup.alpha = 0f;
        }
    }

    /// <summary>
    /// 由 MainMenuController 在戰機飛入就位後呼叫顯示血條
    /// </summary>
    public void ShowHealthUI()
    {
        if (hpBarCanvasGroup != null)
        {
            hpBarCanvasGroup.DOFade(1f, 0.5f).SetEase(Ease.OutQuad);
        }
    }

    public void TakeDamage(int damage)
    {
        Debug.Log($"玩家受傷！扣血：{damage}，目前無敵狀態：{_isInvincible}");
        if (_isInvincible || _isDead) return;

        currentHp = Mathf.Clamp(currentHp - damage, 0, maxHp);

        // 平滑更新血條數值
        if (hpSlider != null)
        {
            hpSlider.DOKill();
            hpSlider.DOValue(currentHp, 0.25f).SetEase(Ease.OutQuad);
        }

        // 鏡頭微震增加打擊回饋
        if (Camera.main != null)
        {
            Camera.main.transform.DOComplete();
            Camera.main.transform.DOShakePosition(0.2f, 0.18f, 15, 90f);
        }

        if (currentHp <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(InvincibilityRoutine());
        }
    }

    private IEnumerator InvincibilityRoutine()
    {
        _isInvincible = true;
        float endTime = Time.time + invincibilityDuration;

        // 無敵期間透過透明度快速切換產生經典 STG 閃爍感
        while (Time.time < endTime)
        {
            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = (c.a > 0.5f) ? 0.2f : 1f;
                _sr.color = c;
            }
            yield return new WaitForSeconds(flashInterval);
        }

        // 恢復完全不透明並解除無敵
        if (_sr != null)
        {
            Color c = _sr.color;
            c.a = 1f;
            _sr.color = c;
        }
        _isInvincible = false;
    }

    private void Die()
    {
        _isDead = true;

        if (playerExplosionPrefab != null)
        {
            Instantiate(playerExplosionPrefab, transform.position, Quaternion.identity);
        }

        // 觸發清空畫面與 Game Over Q 彈介面
        if (gameOverManager != null)
        {
            gameOverManager.TriggerGameOver();
        }

        // 直接停用整個 Player 物件（包含底下的 Follower_1、Follower_2 與 MegaLaser 都會一併關閉）
        gameObject.SetActive(false);
    }

    /// 恢復血量（不超過 maxHp，並平滑更新左上角血條）
    public void Heal(int amount)
    {
        if (_isDead || amount <= 0) return;

        currentHp = Mathf.Clamp(currentHp + amount, 0, maxHp);

        if (hpSlider != null)
        {
            hpSlider.DOKill();
            hpSlider.DOValue(currentHp, 0.25f).SetEase(Ease.OutQuad);
        }

        // 補血時機身微微閃一下亮綠色回饋
        if (_sr != null && !_isInvincible)
        {
            _sr.DOKill();
            _sr.color = new Color(0.5f, 1f, 0.6f);
            _sr.DOColor(Color.white, 0.2f);
        }
    }
}