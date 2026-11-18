using UnityEngine;

/// <summary>
/// 武器系統：支援火神連射砲 (散彈)、電漿聚焦雷射 (貫穿)、蜂巢追蹤飛彈三大分支，等級 Lv.1 ~ Lv.8 MAX。
/// </summary>
public class WeaponSystem : MonoBehaviour
{
    [Header("當前武器類型")]
    [SerializeField] private CrystalType weaponType = CrystalType.Red_Vulcan;

    [Header("武器等級 (1 ~ 8)")]
    [Range(1, 8)]
    [SerializeField] private int weaponLevel = 1;

    [Header("子彈 Prefab 參考")]
    [SerializeField] private GameObject vulcanBulletPrefab;
    [SerializeField] private GameObject laserBulletPrefab;
    [SerializeField] private GameObject missileBulletPrefab;

    [Header("發射點")]
    [SerializeField] private Transform firePoint;

    [Header("射擊冷卻 (秒)")]
    [SerializeField] private float fireRate = 0.14f;

    private float nextFireTime;

    public CrystalType WeaponType => weaponType;
    public int WeaponLevel => weaponLevel;

    public GameObject VulcanBulletPrefab { get => vulcanBulletPrefab; set => vulcanBulletPrefab = value; }
    public GameObject LaserBulletPrefab { get => laserBulletPrefab; set => laserBulletPrefab = value; }
    public GameObject MissileBulletPrefab { get => missileBulletPrefab; set => missileBulletPrefab = value; }
    public Transform FirePoint { get => firePoint; set => firePoint = value; }

    private void Awake()
    {
        if (firePoint == null) firePoint = transform;
    }

    /// <summary>
    /// 吸收水晶升級或切換武器類型
    /// </summary>
    public void CollectCrystal(CrystalType newType)
    {
        if (weaponType == newType)
        {
            // 連續吸收同色水晶升級 (最高 Lv.8)
            if (weaponLevel < 8)
            {
                weaponLevel++;
                Debug.Log($"[WeaponSystem] 武器升級！當前等級: Lv.{weaponLevel}");
            }
        }
        else
        {
            // 切換武器分支，維持目前強度或自適應
            weaponType = newType;
            Debug.Log($"[WeaponSystem] 切換武器分支為: {weaponType} Lv.{weaponLevel}");
        }

        // 同步通知 HUD
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateWeaponStatus(weaponType, weaponLevel);
        }
    }

    /// <summary>
    /// 強制設定武器狀態 (供單元測試或存檔還原使用)
    /// </summary>
    public void SetWeaponState(CrystalType type, int level)
    {
        weaponType = type;
        weaponLevel = Mathf.Clamp(level, 1, 8);
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateWeaponStatus(weaponType, weaponLevel);
        }
    }

    public bool CanFire()
    {
        return Time.time >= nextFireTime;
    }

    /// <summary>
    /// 依據當前武器分支與等級進行射擊
    /// </summary>
    public void Fire()
    {
        nextFireTime = Time.time + fireRate;
        Vector3 origin = firePoint != null ? firePoint.position : transform.position;

        switch (weaponType)
        {
            case CrystalType.Red_Vulcan:
                FireVulcan(origin);
                break;
            case CrystalType.Blue_Laser:
                FireLaser(origin);
                break;
            case CrystalType.Yellow_Missile:
                FireMissile(origin);
                break;
        }
    }

    // 1. 紅色火神砲：1~8 路扇形散彈
    private void FireVulcan(Vector3 origin)
    {
        if (vulcanBulletPrefab == null) return;

        float spreadAngle = 7f; // 每路扇形夾角
        float startAngle = -((weaponLevel - 1) * spreadAngle) / 2f;

        for (int i = 0; i < weaponLevel; i++)
        {
            float angle = startAngle + i * spreadAngle;
            Quaternion rot = Quaternion.Euler(0, 0, angle);
            Instantiate(vulcanBulletPrefab, origin, rot);
        }
    }

    // 2. 藍色電漿雷射：1~8 道貫穿雷射 (平行排布或聚焦直射)
    private void FireLaser(Vector3 origin)
    {
        if (laserBulletPrefab == null) return;

        float spacing = 0.22f; // 間距
        float startX = -((weaponLevel - 1) * spacing) / 2f;

        for (int i = 0; i < weaponLevel; i++)
        {
            Vector3 pos = origin + new Vector3(startX + i * spacing, 0, 0);
            Instantiate(laserBulletPrefab, pos, Quaternion.identity);
        }
    }

    // 3. 黃色蜂巢飛彈：1~8 枚自動尋引微型飛彈
    private void FireMissile(Vector3 origin)
    {
        if (missileBulletPrefab == null) return;

        float spread = 0.3f;
        float startX = -((weaponLevel - 1) * spread) / 2f;

        for (int i = 0; i < weaponLevel; i++)
        {
            Vector3 pos = origin + new Vector3(startX + i * spread, -0.1f, 0);
            float initialAngle = ((i % 2 == 0) ? -1 : 1) * (15f + i * 5f);
            Instantiate(missileBulletPrefab, pos, Quaternion.Euler(0, 0, initialAngle));
        }
    }
}

