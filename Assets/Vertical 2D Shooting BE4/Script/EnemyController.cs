using UnityEngine;
using DG.Tweening;

public class EnemyController : MonoBehaviour
{
    public enum MovePattern
    {
        StraightDown, // 穩定直線向下
        SineWave,     // 左右 S 型擺動向下
        DashDive      // 進入畫面後蓄力停頓，再突然極速俯衝
    }

    [Header("1. 基礎數值")]
    public int maxHp = 3;
    public float moveSpeed = 3.5f;
    public int scoreValue = 50;
    public float despawnY = -6.5f;

    [Header("2. 移動模式設定")]
    public MovePattern movePattern = MovePattern.StraightDown;

    [Tooltip("S 型擺動參數（僅 SineWave 有效）")]
    public float waveAmplitude = 1.5f;
    public float waveFrequency = 3f;

    [Tooltip("突進俯衝參數（僅 DashDive 有效）")]
    public float triggerDashY = 3.2f;    // 飛到哪個 Y 高度時開始蓄力
    public float chargeDuration = 0.25f; // 蓄力停頓時間（秒）
    public float dashSpeed = 11.5f;      // 突然加速俯衝的爆發速度

    [Header("3. 特效與掉落物 (選填)")]
    public GameObject explosionPrefab;
    public GameObject[] dropItemPrefabs; // 改成陣列，可放入三種升級道具 Prefab
    [Range(0f, 1f)]
    public float dropChance = 0.35f;

    [Header("4. 射擊設定 (小偵察機勾選，三角機不勾)")]
    public bool canShoot = false;
    public GameObject enemyBulletPrefab;
    public Transform firePoint;
    public float fireInterval = 1.8f;

    private int _currentHp;
    private SpriteRenderer _sr;
    private Color _originalColor;
    private float _startX;
    private float _spawnTime;
    private float _nextFireTime;

    // 俯衝狀態機變數
    private int _dashState = 0; // 0: 入場巡航, 1: 蓄力預警中, 2: 極速俯衝中
    private float _chargeEndTime;

    void Awake()
    {
        _currentHp = maxHp;
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null)
        {
            _originalColor = _sr.color;
        }
    }

    void Start()
    {
        _startX = transform.position.x;
        _spawnTime = Time.time;
        _nextFireTime = Time.time + Random.Range(0.6f, 1.2f);
    }

    void Update()
    {
        HandleMovement();

        // 射擊邏輯
        if (canShoot && enemyBulletPrefab != null && transform.position.y < 5.0f && transform.position.y > -4.0f)
        {
            if (Time.time >= _nextFireTime)
            {
                Shoot();
                _nextFireTime = Time.time + fireInterval;
            }
        }

        // 飛出畫面底部自動銷毀
        if (transform.position.y < despawnY)
        {
            Destroy(gameObject);
        }
    }

    private void HandleMovement()
    {
        Vector3 pos = transform.position;

        switch (movePattern)
        {
            case MovePattern.StraightDown:
                pos.y -= moveSpeed * Time.deltaTime;
                break;

            case MovePattern.SineWave:
                pos.y -= moveSpeed * Time.deltaTime;
                float elapsed = Time.time - _spawnTime;
                pos.x = _startX + Mathf.Sin(elapsed * waveFrequency) * waveAmplitude;
                break;

            case MovePattern.DashDive:
                if (_dashState == 0)
                {
                    // 階段 0：慢速進入畫面
                    pos.y -= moveSpeed * Time.deltaTime;
                    if (pos.y <= triggerDashY)
                    {
                        _dashState = 1;
                        _chargeEndTime = Time.time + chargeDuration;
                        PlayChargeTelegraph();
                    }
                }
                else if (_dashState == 1)
                {
                    // 階段 1：蓄力停頓（微幅往後抽蓄，營造衝刺反作用力）
                    pos.y += (moveSpeed * 0.4f) * Time.deltaTime;
                    if (Time.time >= _chargeEndTime)
                    {
                        _dashState = 2;
                        // 衝刺瞬間把機身稍微拉長、變回正常比例，強化速度線條感
                        transform.DOScale(new Vector3(0.85f, 1.25f, 1f), 0.1f);
                    }
                }
                else if (_dashState == 2)
                {
                    // 階段 2：突然加速俯衝！
                    pos.y -= dashSpeed * Time.deltaTime;
                }
                break;
        }

        transform.position = pos;
    }

    /// <summary>
    /// 俯衝前的蓄力視覺預警（機身微壓縮 + 閃光提示）
    /// </summary>
    private void PlayChargeTelegraph()
    {
        transform.DOKill(true);
        transform.DOScale(new Vector3(1.2f, 0.8f, 1f), chargeDuration * 0.8f);

        if (_sr != null)
        {
            _sr.DOKill();
            _sr.color = new Color(1f, 0.85f, 0.4f); // 蓄力時微微閃亮橘黃色
            _sr.DOColor(_originalColor, chargeDuration);
        }
    }

    private void Shoot()
    {
        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Instantiate(enemyBulletPrefab, spawnPos, Quaternion.identity);
    }

    public void TakeDamage(int damage)
    {
        _currentHp -= damage;

        if (_currentHp <= 0)
        {
            Die();
        }
        else
        {
            PlayHitFeedback();
        }
    }

    private void PlayHitFeedback()
    {
        if (_sr != null)
        {
            _sr.DOKill();
            _sr.color = Color.red;
            _sr.DOColor(_originalColor, 0.12f);
        }
        transform.DOKill(true);
        transform.DOPunchScale(new Vector3(0.15f, -0.15f, 0f), 0.15f, 5, 0.5f);
    }

    private void Die(bool killedByPlayer = true)
    {
        transform.DOKill();
        if (_sr != null) _sr.DOKill();

        if (killedByPlayer && ScoreComboManager.Instance != null)
        {
            ScoreComboManager.Instance.RegisterEnemyKill(scoreValue, transform.position);
        }

        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        if (dropItemPrefabs != null && dropItemPrefabs.Length > 0 && Random.value <= dropChance)
        {
            GameObject chosenItem = dropItemPrefabs[Random.Range(0, dropItemPrefabs.Length)];
            if (chosenItem != null)
            {
                Instantiate(chosenItem, transform.position, Quaternion.identity);
            }
        }

        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerBullet") || other.GetComponent<PlayerBullet>() != null)
        {
            TakeDamage(1);
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("Player"))
        {
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(1);
            }
            Die();
        }
    }

}