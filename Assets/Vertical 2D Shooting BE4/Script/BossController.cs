using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class BossController : MonoBehaviour
{
    public enum BossPhase
    {
        Inactive,
        Phase1_HalfReveal,   // 階段一：露出半身攻擊 30 秒（無敵狀態、無血條）
        Phase2_EscortWave,   // 階段二：撤退並派出三種敵機（含緊密群體）
        Phase3_FullAssault,  // 階段三：完全出現，顯示血條，模式 1+2 與特殊陣型協同
        Defeated
    }

    [Header("1. Boss 血量與 UI")]
    public int maxHp = 300;
    public int scoreValue = 5000;
    public Slider bossHpSlider;
    public CanvasGroup bossHpCanvasGroup;
    private int _currentHp;

    [Header("2. 位置與移動設定 (世界座標)")]
    public float hiddenY = 8.0f;         // 完全藏在螢幕上方
    public float halfRevealY = 4.1f;     // 階段一：只露出一半機身與砲管
    public float fullRevealY = 2.5f;     // 階段三：整台母艦完全出現
    public float phase1MoveSpeedX = 2.4f; // 階段一移動較快，增加壓迫感
    public float phase3MoveSpeedX = 1.6f; // 階段三沉穩移動
    public float patrolRangeX = 5.4f;

    [Header("3. 砲口位置與子彈 Prefab")]
    public GameObject bossBulletPrefab;
    [Tooltip("下方 4 根砲管發射點（模式 1 用）")]
    public Transform[] quadCannons;
    [Tooltip("中央紅色核心發射點（瞄準彈用）")]
    public Transform coreFirePoint;
    [Tooltip("左右兩個大圓形渦輪發射點（模式 2 波浪彈用）")]
    public Transform[] turbinePoints;
    public Transform playerTransform;

    [Header("4. 階段時間與階段二出怪連動")]
    public float phase1Duration = 30f;
    [Tooltip("階段二需要再累積多少分數才進入階段三")]
    public int phase2ScoreGoal = 3000;
    public NewEnemySpawner normalEnemySpawner;
    public SquadFormationSpawner squadSpawner;
    public GameObject explosionPrefab;

    private BossPhase _currentPhase = BossPhase.Inactive;
    private SpriteRenderer _sr;
    private float _phase2StartScore;
    private float _patrolTime;
    private bool _canPatrol = false;

    // 獨立記錄各個協程參考，避免擊破時呼叫 StopAllCoroutines() 把退場演出本身砍斷
    private Coroutine _lifecycleRoutine;
    private Coroutine _pattern1Routine;
    private Coroutine _pattern2Routine;
    private Coroutine _escortRoutine;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _currentHp = maxHp;

        if (bossHpSlider != null)
        {
            bossHpSlider.maxValue = maxHp;
            bossHpSlider.value = maxHp;
        }
        if (bossHpCanvasGroup != null) bossHpCanvasGroup.alpha = 0f;

        transform.position = new Vector3(0f, hiddenY, 0f);
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 由 StageTransitionManager 在第二關轉場閃爍完成後呼叫啟動
    /// </summary>
    public void StartBossEncounter()
    {
        gameObject.SetActive(true);
        _lifecycleRoutine = StartCoroutine(BossLifecycleRoutine());
    }

    void Update()
    {
        if (_canPatrol && (_currentPhase == BossPhase.Phase1_HalfReveal || _currentPhase == BossPhase.Phase3_FullAssault))
        {
            float currentSpeed = (_currentPhase == BossPhase.Phase1_HalfReveal) ? phase1MoveSpeedX : phase3MoveSpeedX;
            _patrolTime += Time.deltaTime * currentSpeed;
            float targetX = Mathf.Sin(_patrolTime) * patrolRangeX;
            transform.position = new Vector3(targetX, transform.position.y, 0f);
        }
    }

    private IEnumerator BossLifecycleRoutine()
    {
        // ================= 階段一：露出半身攻擊 30 秒（無敵、不顯示血條、難度強化） =================
        _currentPhase = BossPhase.Phase1_HalfReveal;
        if (bossHpCanvasGroup != null) bossHpCanvasGroup.alpha = 0f;

        yield return transform.DOMoveY(halfRevealY, 2.8f).SetEase(Ease.OutSine).WaitForCompletion();
        _canPatrol = true;

        _pattern1Routine = StartCoroutine(AttackPattern1Routine(isHardPhase1: true));
        yield return new WaitForSeconds(phase1Duration);

        // 30 秒時間到，停火並撤退回螢幕上方
        if (_pattern1Routine != null) StopCoroutine(_pattern1Routine);
        _canPatrol = false;
        yield return transform.DOMoveX(0f, 0.7f).WaitForCompletion();
        yield return transform.DOMoveY(hiddenY, 2.0f).SetEase(Ease.InSine).WaitForCompletion();

        // ================= 階段二：三種敵機 + 右下敵機緊密群體出擊 =================
        _currentPhase = BossPhase.Phase2_EscortWave;
        _phase2StartScore = ScoreComboManager.Instance != null ? ScoreComboManager.Instance.GetCurrentScore() : 0;

        if (normalEnemySpawner != null) normalEnemySpawner.StartSpawning();

        float nextSquadTime = Time.time + 1.5f;
        while (true)
        {
            int currentScore = ScoreComboManager.Instance != null ? ScoreComboManager.Instance.GetCurrentScore() : 0;
            if (currentScore - _phase2StartScore >= phase2ScoreGoal)
            {
                break;
            }

            if (Time.time >= nextSquadTime && squadSpawner != null)
            {
                squadSpawner.SpawnTightWallSquad(4);
                nextSquadTime = Time.time + 4.5f;
            }
            yield return null;
        }

        if (normalEnemySpawner != null) normalEnemySpawner.StopSpawning();
        yield return new WaitForSeconds(2.5f);

        // ================= 階段三：Boss 完全出現（解除無敵、出現血條、模式 1+2 + 協同編隊） =================
        _currentPhase = BossPhase.Phase3_FullAssault;
        _currentHp = maxHp;
        if (bossHpSlider != null) bossHpSlider.value = _currentHp;
        if (bossHpCanvasGroup != null) bossHpCanvasGroup.DOFade(1f, 0.5f);

        yield return transform.DOMoveY(fullRevealY, 3.0f).SetEase(Ease.OutSine).WaitForCompletion();
        _canPatrol = true;

        _pattern1Routine = StartCoroutine(AttackPattern1Routine(isHardPhase1: false));
        _pattern2Routine = StartCoroutine(AttackPattern2Routine());
        _escortRoutine = StartCoroutine(Phase3EscortSyncRoutine());
    }

    /// <summary>
    /// 攻擊模式 1：階段一為強化版（快速雙波扇形 + 3連發狙擊）；階段三為配合模式 2 的平衡節奏
    /// </summary>
    private IEnumerator AttackPattern1Routine(bool isHardPhase1)
    {
        while (_currentPhase == BossPhase.Phase1_HalfReveal || _currentPhase == BossPhase.Phase3_FullAssault)
        {
            if (bossBulletPrefab != null && quadCannons != null)
            {
                float[] angles = { -22f, -7f, 7f, 22f };
                for (int i = 0; i < quadCannons.Length; i++)
                {
                    if (quadCannons[i] == null) continue;
                    float angle = angles[i % angles.Length];
                    Instantiate(bossBulletPrefab, quadCannons[i].position, Quaternion.Euler(0f, 0f, angle));
                }

                // 階段一難度加強：0.35 秒後立刻補一發交錯的角度齊射
                if (isHardPhase1)
                {
                    yield return new WaitForSeconds(0.35f);
                    float[] crossAngles = { -14f, 0f, 0f, 14f };
                    for (int i = 0; i < quadCannons.Length; i++)
                    {
                        if (quadCannons[i] == null) continue;
                        float angle = crossAngles[i % crossAngles.Length];
                        Instantiate(bossBulletPrefab, quadCannons[i].position, Quaternion.Euler(0f, 0f, angle));
                    }
                }
            }

            yield return new WaitForSeconds(isHardPhase1 ? 1.1f : 2.0f);

            // 中央紅核心朝玩家狙擊（階段一 3 連發、階段三 2 連發）
            int sniperShots = isHardPhase1 ? 3 : 2;
            if (bossBulletPrefab != null && coreFirePoint != null && playerTransform != null)
            {
                for (int shot = 0; shot < sniperShots; shot++)
                {
                    Vector2 dir = (playerTransform.position - coreFirePoint.position).normalized;
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
                    Instantiate(bossBulletPrefab, coreFirePoint.position, Quaternion.Euler(0f, 0f, angle));
                    yield return new WaitForSeconds(isHardPhase1 ? 0.16f : 0.28f);
                }
            }

            yield return new WaitForSeconds(isHardPhase1 ? 1.1f : 2.2f);
        }
    }

    /// <summary>
    /// 攻擊模式 2（階段三專屬）：左右大渦輪發射 8 波對稱波浪彈後休息 2.5 秒
    /// </summary>
    private IEnumerator AttackPattern2Routine()
    {
        float waveAngle = 0f;
        while (_currentPhase == BossPhase.Phase3_FullAssault)
        {
            for (int burst = 0; burst < 8; burst++)
            {
                if (_currentPhase != BossPhase.Phase3_FullAssault) yield break;

                if (bossBulletPrefab != null && turbinePoints != null && turbinePoints.Length >= 2)
                {
                    float spread = Mathf.Sin(waveAngle) * 32f;
                    Instantiate(bossBulletPrefab, turbinePoints[0].position, Quaternion.Euler(0f, 0f, -spread));
                    Instantiate(bossBulletPrefab, turbinePoints[1].position, Quaternion.Euler(0f, 0f, spread));
                    waveAngle += 0.5f;
                }
                yield return new WaitForSeconds(0.42f);
            }

            yield return new WaitForSeconds(2.5f);
        }
    }

    /// <summary>
    /// 階段三專屬：每隔 11 秒召喚側翼緊密護衛編隊
    /// </summary>
    private IEnumerator Phase3EscortSyncRoutine()
    {
        yield return new WaitForSeconds(3.0f);
        while (_currentPhase == BossPhase.Phase3_FullAssault)
        {
            if (squadSpawner != null)
            {
                squadSpawner.SpawnBossEscortVFormation();
            }
            yield return new WaitForSeconds(11.0f);
        }
    }

    public void TakeDamage(int damage)
    {
        // 只有「階段三」才會受到傷害；階段一處於無敵狀態，攻擊完全無效
        if (_currentPhase != BossPhase.Phase3_FullAssault)
            return;

        _currentHp -= damage;
        if (bossHpSlider != null) bossHpSlider.value = Mathf.Max(0, _currentHp);

        if (_sr != null)
        {
            _sr.DOKill();
            _sr.color = new Color(1f, 0.5f, 0.5f);
            _sr.DOColor(Color.white, 0.1f);
        }

        if (_currentHp <= 0)
        {
            StartCoroutine(DefeatSequenceRoutine());
        }
    }

    /// <summary>
    /// Boss 擊破演出：畫面震動 -> Boss 變灰微微抖動並向後退出畫面 -> 呼叫通關勝利 UI
    /// </summary>
    private IEnumerator DefeatSequenceRoutine()
    {
        _currentPhase = BossPhase.Defeated;
        _canPatrol = false;

        // 精準停止攻擊與出怪協程，不砍斷本退場協程
        if (_lifecycleRoutine != null) StopCoroutine(_lifecycleRoutine);
        if (_pattern1Routine != null) StopCoroutine(_pattern1Routine);
        if (_pattern2Routine != null) StopCoroutine(_pattern2Routine);
        if (_escortRoutine != null) StopCoroutine(_escortRoutine);

        transform.DOKill();

        // 1. 加分並隱藏 Boss 血條
        if (ScoreComboManager.Instance != null)
        {
            ScoreComboManager.Instance.RegisterEnemyKill(scoreValue, transform.position);
        }
        if (bossHpCanvasGroup != null) bossHpCanvasGroup.DOFade(0f, 0.3f);

        // 清空場上殘留的小怪與敵彈
        foreach (var enemy in FindObjectsByType<EnemyController>()) Destroy(enemy.gameObject);
        foreach (var eBullet in FindObjectsByType<NewEnemyBullet>()) Destroy(eBullet.gameObject);

        // 2. 主攝影機畫面震動
        if (Camera.main != null)
        {
            Camera.main.transform.DOShakePosition(1.4f, strength: 0.28f, vibrato: 22, randomness: 90f);
        }

        // 3. Boss 機身變灰暗（受損熄火感）
        if (_sr != null)
        {
            _sr.DOKill();
            _sr.DOColor(new Color(0.45f, 0.45f, 0.45f, 1f), 0.4f);
        }

        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        // 用角度微震代替位置震動，避免覆蓋下方 DOMoveY 的位移座標
        Tween rotShake = transform.DOShakeRotation(2.6f, strength: new Vector3(0f, 0f, 4f), vibrato: 25, randomness: 90f);

        yield return new WaitForSeconds(0.4f);

        // 4. 緩慢向後（往螢幕上方 hiddenY）退出畫面
        float retreatDuration = 2.0f;
        transform.DOMoveY(hiddenY, retreatDuration).SetEase(Ease.InQuad);
        yield return new WaitForSeconds(retreatDuration);

        rotShake?.Kill();
        transform.rotation = Quaternion.identity;
        gameObject.SetActive(false);

        // 5. Boss 完全退出畫面後，啟動通關勝利結算 UI（成功文字 -> 分數打字機 -> 退出/重玩按鈕）
        if (VictoryManager.Instance != null)
        {
            VictoryManager.Instance.TriggerVictory();
        }
        else
        {
            Debug.LogWarning("找不到 VictoryManager！請確認場景中有掛載 VictoryManager 腳本。");
        }
    }

    /// <summary>
    /// 玩家 Game Over 時由 GameOverManager 呼叫：立即停火、隱藏血條並撤回螢幕上方
    /// </summary>
    public void RetreatOnGameOver()
    {
        if (_currentPhase == BossPhase.Inactive || _currentPhase == BossPhase.Defeated)
            return;

        _currentPhase = BossPhase.Inactive;
        _canPatrol = false;

        if (_lifecycleRoutine != null) StopCoroutine(_lifecycleRoutine);
        if (_pattern1Routine != null) StopCoroutine(_pattern1Routine);
        if (_pattern2Routine != null) StopCoroutine(_pattern2Routine);
        if (_escortRoutine != null) StopCoroutine(_escortRoutine);

        transform.DOKill();

        if (bossHpCanvasGroup != null)
        {
            bossHpCanvasGroup.DOKill();
            bossHpCanvasGroup.DOFade(0f, 0.3f);
        }

        transform.DOMoveY(hiddenY, 1.2f)
            .SetEase(Ease.InBack, 1.2f)
            .OnComplete(() => gameObject.SetActive(false));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // 若 PlayerBullet 尚未處理 Boss 碰撞，保留此處作為保底（階段一無敵時子彈打到會消失但不扣血）
        if (other.CompareTag("PlayerBullet") || other.GetComponent<PlayerBullet>() != null)
        {
            if (_currentPhase == BossPhase.Phase3_FullAssault)
            {
                TakeDamage(1);
            }
            Destroy(other.gameObject);
        }
    }
}