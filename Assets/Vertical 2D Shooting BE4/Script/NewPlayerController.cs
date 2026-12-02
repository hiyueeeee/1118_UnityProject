using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DG.Tweening;

public class NewPlayerController : MonoBehaviour
{
    [Header("1. 移動設定")]
    public float moveSpeed = 8f;
    public float minX = -8.2f;
    public float maxX = 8.2f;

    [Header("2. 主機武器與升級條設定 (Lv.1 ~ Lv.3)")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireInterval = 0.15f;
    [Range(1, 3)]
    public int weaponLevel = 1;
    public int maxWeaponLevel = 3;

    [Tooltip("左上角的升級條 Slider (Upgrade_Bar)")]
    public Slider upgradeSlider;
    [Tooltip("用來控制升級條淡入/淡出的 CanvasGroup")]
    public CanvasGroup upgradeBarCanvasGroup;
    [Tooltip("升到下一級所需的經驗點數（例如 [3, 5] 代表 Lv1->2 需3點，Lv2->3 需5點）")]
    public float[] expRequiredPerLevel = new float[] { 3f, 5f };

    private float _currentUpgradeExp = 0f;

    [Header("3. 限時大面積雷射設定")]
    public GameObject megaLaserObject;
    private float _laserEndTime = 0f;
    private bool _isLaserActive = false;

    [Header("4. 左右小機組設定 (Follower & 最多3顆UI)")]
    [Tooltip("請把左右兩個小機組拖進來（陣列大小設為 2）")]
    public Transform[] wingmen;
    [Tooltip("小機組專屬子彈 Prefab")]
    public GameObject wingmanBulletPrefab;
    [Tooltip("左上角 3 顆橘色小機組 UI 圖示（依序拖入 Upgrade_2_1 ~ 2_3）")]
    public GameObject[] wingmanIcons;
    [Tooltip("Upgrade_2 父物件上的 CanvasGroup")]
    public CanvasGroup wingmanUiCanvasGroup;

    private Vector3[] _wingmenTargetLocalPos;
    private bool _wingmenUnlocked = false;
    private int _wingmanCharges = 0;         // 目前持有的橘色圖示數量 (0 ~ 3)
    private float _currentChargeTimer = 0f;  // 當前這一顆的剩餘秒數 (最多 10 秒)
    private float _wingmanChargeDuration = 10f;

    private InputAction _moveAction;
    private InputAction _fireAction;
    private float _nextFireTime;

    void Awake()
    {
        _moveAction = new InputAction("Move", InputActionType.Value);
        _moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/d")
            .With("Positive", "<Keyboard>/rightArrow");

        _fireAction = new InputAction("Fire", InputActionType.Button, "<Keyboard>/space");

        // 初始化升級條與小機組 UI 的數值及隱藏狀態
        InitUpgradeBar();
        InitWingmanUI();

        if (wingmen != null && wingmen.Length > 0)
        {
            _wingmenTargetLocalPos = new Vector3[wingmen.Length];
            for (int i = 0; i < wingmen.Length; i++)
            {
                if (wingmen[i] != null)
                {
                    _wingmenTargetLocalPos[i] = wingmen[i].localPosition;
                    wingmen[i].localPosition = Vector3.zero;
                    wingmen[i].localScale = Vector3.zero;
                    wingmen[i].gameObject.SetActive(false);
                }
            }
        }

        if (megaLaserObject != null)
        {
            megaLaserObject.SetActive(false);
        }
    }

    private void InitUpgradeBar()
    {
        _currentUpgradeExp = 0f;
        if (upgradeSlider != null)
        {
            upgradeSlider.minValue = 0f;
            upgradeSlider.maxValue = GetCurrentLevelRequiredExp();
            upgradeSlider.value = 0f;
        }
        if (upgradeBarCanvasGroup != null)
        {
            upgradeBarCanvasGroup.alpha = 0f;
        }
    }

    private void InitWingmanUI()
    {
        _wingmanCharges = 0;
        _currentChargeTimer = 0f;
        if (wingmanUiCanvasGroup != null)
        {
            wingmanUiCanvasGroup.alpha = 0f;
        }
        UpdateWingmanIconsUI();
    }

    private float GetCurrentLevelRequiredExp()
    {
        int idx = Mathf.Clamp(weaponLevel - 1, 0, expRequiredPerLevel.Length - 1);
        return expRequiredPerLevel.Length > 0 ? expRequiredPerLevel[idx] : 3f;
    }

    /// <summary>
    /// 開戰戰機就位時顯示左上角升級條與小機組 UI 容器
    /// </summary>
    public void ShowUpgradeUI()
    {
        if (upgradeBarCanvasGroup != null)
        {
            upgradeBarCanvasGroup.DOFade(1f, 0.5f).SetEase(Ease.OutQuad);
        }
        if (wingmanUiCanvasGroup != null)
        {
            wingmanUiCanvasGroup.DOFade(1f, 0.5f).SetEase(Ease.OutQuad);
        }
    }

    void OnEnable()
    {
        _moveAction.Enable();
        _fireAction.Enable();
    }

    void OnDisable()
    {
        _moveAction.Disable();
        _fireAction.Disable();
        if (megaLaserObject != null) megaLaserObject.SetActive(false);
    }

    void OnDestroy()
    {
        _moveAction.Dispose();
        _fireAction.Dispose();
    }

    void Update()
    {
        HandleMovement();
        HandleLaserTimer();
        HandleWingmenTimer();
        HandleShooting();
    }

    private void HandleMovement()
    {
        float inputX = _moveAction.ReadValue<float>();
        Vector3 pos = transform.position;
        pos.x += inputX * moveSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        transform.position = pos;
    }

    private void HandleLaserTimer()
    {
        if (_isLaserActive && Time.time >= _laserEndTime)
        {
            _isLaserActive = false;
            if (megaLaserObject != null)
            {
                megaLaserObject.SetActive(false);
            }
        }
    }

    private void HandleWingmenTimer()
    {
        if (_wingmanCharges <= 0) return;

        _currentChargeTimer -= Time.deltaTime;

        // 最後 2 秒讓目前正在消耗的那一顆圖示閃爍提示
        int activeIconIndex = _wingmanCharges - 1;
        if (wingmanIcons != null && activeIconIndex >= 0 && activeIconIndex < wingmanIcons.Length && wingmanIcons[activeIconIndex] != null)
        {
            CanvasGroup iconCg = wingmanIcons[activeIconIndex].GetComponent<CanvasGroup>();
            if (_currentChargeTimer <= 2f && _currentChargeTimer > 0f)
            {
                if (iconCg != null)
                {
                    iconCg.alpha = Mathf.PingPong(Time.time * 6f, 0.7f) + 0.3f;
                }
            }
            else if (iconCg != null)
            {
                iconCg.alpha = 1f;
            }
        }

        // 10 秒到期：消耗掉 1 顆橘色圖示
        if (_currentChargeTimer <= 0f)
        {
            _wingmanCharges--;
            UpdateWingmanIconsUI();

            if (_wingmanCharges > 0)
            {
                // 還有剩餘圖示，自動無縫接力下一個 10 秒！
                _currentChargeTimer = _wingmanChargeDuration;
            }
            else
            {
                // 全部圖示都耗盡，動態 Q 彈收回小機組
                _currentChargeTimer = 0f;
                RetractWingmen();
            }
        }
    }

    private void HandleShooting()
    {
        bool isPressingFire = _fireAction.IsPressed();

        if (_isLaserActive)
        {
            if (megaLaserObject != null && !megaLaserObject.activeSelf)
            {
                megaLaserObject.SetActive(true);
            }

            if (isPressingFire && Time.time >= _nextFireTime)
            {
                FireWingmen();
                _nextFireTime = Time.time + fireInterval;
            }
            return;
        }

        if (isPressingFire && Time.time >= _nextFireTime)
        {
            FireMainWeapon();
            FireWingmen();
            _nextFireTime = Time.time + fireInterval;
        }
    }

    private void FireMainWeapon()
    {
        if (bulletPrefab == null) return;
        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;

        if (weaponLevel == 1)
        {
            Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
        }
        else if (weaponLevel == 2)
        {
            Instantiate(bulletPrefab, spawnPos + new Vector3(-0.22f, 0f, 0f), Quaternion.identity);
            Instantiate(bulletPrefab, spawnPos + new Vector3(0.22f, 0f, 0f), Quaternion.identity);
        }
        else
        {
            Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
            Instantiate(bulletPrefab, spawnPos + new Vector3(-0.2f, 0f, 0f), Quaternion.Euler(0f, 0f, 12f));
            Instantiate(bulletPrefab, spawnPos + new Vector3(0.2f, 0f, 0f), Quaternion.Euler(0f, 0f, -12f));
        }
    }

    private void FireWingmen()
    {
        if (!_wingmenUnlocked || wingmen == null) return;

        GameObject proj = wingmanBulletPrefab != null ? wingmanBulletPrefab : bulletPrefab;
        if (proj == null) return;

        for (int i = 0; i < wingmen.Length; i++)
        {
            if (wingmen[i] != null && wingmen[i].gameObject.activeSelf)
            {
                Instantiate(proj, wingmen[i].position + new Vector3(0f, 0.3f, 0f), Quaternion.identity);
            }
        }
    }

    /// <summary>
    /// 吃到掉落升級道具時呼叫
    /// </summary>
    public void ApplyUpgrade(UpgradePickup.UpgradeType type, float duration, float expAmount = 1f)
    {
        switch (type)
        {
            case UpgradePickup.UpgradeType.WeaponLevelUp:
                AddWeaponExp(expAmount);
                break;

            case UpgradePickup.UpgradeType.TimedLaser:
                transform.DOKill(true);
                transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0f), 0.25f, 6, 0.5f);
                _isLaserActive = true;
                _laserEndTime = Time.time + duration;
                break;

            case UpgradePickup.UpgradeType.AddWingmen:
                transform.DOKill(true);
                transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0f), 0.25f, 6, 0.5f);
                AddWingmanCharge(duration);
                break;
        }
    }

    /// <summary>
    /// 累積升級條經驗，滿條才觸發武器升級並 Q 彈回饋
    /// </summary>
    private void AddWeaponExp(float amount)
    {
        if (weaponLevel >= maxWeaponLevel)
        {
            if (upgradeSlider != null)
            {
                upgradeSlider.transform.DOKill(true);
                upgradeSlider.transform.DOPunchScale(Vector3.one * 0.1f, 0.2f);
            }
            return;
        }

        float requiredExp = GetCurrentLevelRequiredExp();
        _currentUpgradeExp += amount;

        if (_currentUpgradeExp >= requiredExp)
        {
            float overflow = _currentUpgradeExp - requiredExp;
            weaponLevel = Mathf.Clamp(weaponLevel + 1, 1, maxWeaponLevel);

            transform.DOKill(true);
            transform.DOPunchScale(new Vector3(0.28f, 0.28f, 0f), 0.3f, 6, 0.5f);

            if (upgradeSlider != null)
            {
                upgradeSlider.DOKill();
                upgradeSlider.transform.DOKill(true);
                upgradeSlider.transform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6, 0.5f);

                if (weaponLevel >= maxWeaponLevel)
                {
                    upgradeSlider.DOValue(upgradeSlider.maxValue, 0.2f);
                }
                else
                {
                    float nextRequired = GetCurrentLevelRequiredExp();
                    _currentUpgradeExp = Mathf.Min(overflow, nextRequired);

                    upgradeSlider.DOValue(upgradeSlider.maxValue, 0.18f).OnComplete(() =>
                    {
                        upgradeSlider.maxValue = nextRequired;
                        upgradeSlider.value = 0f;
                        upgradeSlider.DOValue(_currentUpgradeExp, 0.2f);
                    });
                }
            }
        }
        else
        {
            if (upgradeSlider != null)
            {
                upgradeSlider.DOKill();
                upgradeSlider.DOValue(_currentUpgradeExp, 0.2f).SetEase(Ease.OutQuad);
            }
        }
    }

    private void AddWingmanCharge(float duration)
    {
        _wingmanChargeDuration = duration;
        int maxCharges = (wingmanIcons != null && wingmanIcons.Length > 0) ? wingmanIcons.Length : 3;

        if (_wingmanCharges == 0)
        {
            // 從 0 顆變成 1 顆：啟動計時並讓小機組 Q 彈展開
            _wingmanCharges = 1;
            _currentChargeTimer = duration;
            UpdateWingmanIconsUI();
            DeployWingmen();
        }
        else if (_wingmanCharges < maxCharges)
        {
            // 未滿 3 顆：多亮起 1 顆橘色圖示（小機組維持展開）
            _wingmanCharges++;
            UpdateWingmanIconsUI();
        }
        else
        {
            // 已經滿 3 顆上限：不增加第 4 顆，但把當前這顆的 10 秒補滿
            _currentChargeTimer = duration;
            UpdateWingmanIconsUI();
        }
    }

    private void UpdateWingmanIconsUI()
    {
        if (wingmanIcons == null) return;

        for (int i = 0; i < wingmanIcons.Length; i++)
        {
            if (wingmanIcons[i] == null) continue;

            bool shouldShow = (i < _wingmanCharges);
            if (wingmanIcons[i].activeSelf != shouldShow)
            {
                wingmanIcons[i].SetActive(shouldShow);
                if (shouldShow)
                {
                    wingmanIcons[i].transform.DOKill(true);
                    wingmanIcons[i].transform.localScale = Vector3.zero;
                    wingmanIcons[i].transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack, 1.8f);
                }
            }

            CanvasGroup cg = wingmanIcons[i].GetComponent<CanvasGroup>();
            if (cg != null && shouldShow) cg.alpha = 1f;
        }
    }

    /// <summary>
    /// 動態讓左右小機組 Q 彈升到戰機兩側定位點
    /// </summary>
    private void DeployWingmen()
    {
        if (_wingmenUnlocked || wingmen == null) return;
        _wingmenUnlocked = true;

        for (int i = 0; i < wingmen.Length; i++)
        {
            if (wingmen[i] == null) continue;

            Transform wm = wingmen[i];
            wm.gameObject.SetActive(true);
            wm.DOKill();

            wm.DOLocalMove(_wingmenTargetLocalPos[i], 0.55f).SetEase(Ease.OutBack, 1.8f);
            wm.DOScale(Vector3.one, 0.45f).SetEase(Ease.OutBack, 1.8f);
        }
    }

    /// <summary>
    /// 10 秒時間到且無剩餘圖示時，Q 彈縮回主機身中心並關閉
    /// </summary>
    private void RetractWingmen()
    {
        if (!_wingmenUnlocked || wingmen == null) return;
        _wingmenUnlocked = false;

        for (int i = 0; i < wingmen.Length; i++)
        {
            if (wingmen[i] == null) continue;

            Transform wm = wingmen[i];
            wm.DOKill();

            wm.DOLocalMove(Vector3.zero, 0.35f).SetEase(Ease.InBack, 1.5f);
            wm.DOScale(Vector3.zero, 0.35f).SetEase(Ease.InBack, 1.5f).OnComplete(() =>
            {
                if (wm != null && !_wingmenUnlocked)
                {
                    wm.gameObject.SetActive(false);
                }
            });
        }
    }
}