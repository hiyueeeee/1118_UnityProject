using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public class NewPlayerController : MonoBehaviour
{
    [Header("1. 移動設定")]
    public float moveSpeed = 8f;
    public float minX = -8.2f;
    public float maxX = 8.2f;

    [Header("2. 主機武器升級設定 (Lv.1 ~ Lv.3)")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireInterval = 0.15f;
    [Range(1, 3)]
    public int weaponLevel = 1;

    [Header("3. 限時大面積雷射設定")]
    [Tooltip("掛在 Player 底下的大面積雷射物件（平時隱藏）")]
    public GameObject megaLaserObject;
    private float _laserEndTime = 0f;
    private bool _isLaserActive = false;

    [Header("4. 左右小機組設定 (Follower)")]
    [Tooltip("請把左右兩個小機組拖進來（陣列大小設為 2）")]
    public Transform[] wingmen;
    [Tooltip("小機組專屬子彈 Prefab")]
    public GameObject wingmanBulletPrefab;

    private Vector3[] _wingmenTargetLocalPos;
    private bool _wingmenUnlocked = false;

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

        // 記錄編輯器中擺好的左右小機組定位點，並先縮小藏在主機中心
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

    private void HandleShooting()
    {
        bool isPressingFire = _fireAction.IsPressed();

        // 若處於限時雷射狀態：按住空白鍵開啟雷射光束，放開關閉
        if (_isLaserActive)
        {
            if (megaLaserObject != null && megaLaserObject.activeSelf != isPressingFire)
            {
                megaLaserObject.SetActive(isPressingFire);
            }

            // 小機組在雷射期間依然可以同步射擊專屬子彈！
            if (isPressingFire && Time.time >= _nextFireTime)
            {
                FireWingmen();
                _nextFireTime = Time.time + fireInterval;
            }
            return;
        }

        // 一般武器模式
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
            // Lv.1：單發直射
            Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
        }
        else if (weaponLevel == 2)
        {
            // Lv.2：雙發平行齊射
            Instantiate(bulletPrefab, spawnPos + new Vector3(-0.22f, 0f, 0f), Quaternion.identity);
            Instantiate(bulletPrefab, spawnPos + new Vector3(0.22f, 0f, 0f), Quaternion.identity);
        }
        else
        {
            // Lv.3：三向扇形散射（中直射 + 左右偏 12 度）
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
    public void ApplyUpgrade(UpgradePickup.UpgradeType type, float duration)
    {
        // 主機身獲得強化時的 Q 彈回饋
        transform.DOKill(true);
        transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0f), 0.25f, 6, 0.5f);

        switch (type)
        {
            case UpgradePickup.UpgradeType.WeaponLevelUp:
                weaponLevel = Mathf.Clamp(weaponLevel + 1, 1, 3);
                break;

            case UpgradePickup.UpgradeType.TimedLaser:
                _isLaserActive = true;
                _laserEndTime = Time.time + duration;
                break;

            case UpgradePickup.UpgradeType.AddWingmen:
                UnlockWingmen();
                break;
        }
    }

    /// <summary>
    /// 動態讓左右小機組 Q 彈升到戰機兩側定位點
    /// </summary>
    private void UnlockWingmen()
    {
        if (_wingmenUnlocked || wingmen == null) return;
        _wingmenUnlocked = true;

        for (int i = 0; i < wingmen.Length; i++)
        {
            if (wingmen[i] == null) continue;

            Transform wm = wingmen[i];
            wm.gameObject.SetActive(true);
            wm.DOKill();

            // 同時從中心 Q 彈滑向兩側定位點並放大到 1 倍
            wm.DOLocalMove(_wingmenTargetLocalPos[i], 0.6f).SetEase(Ease.OutBack, 1.8f);
            wm.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack, 1.8f);
        }
    }
}