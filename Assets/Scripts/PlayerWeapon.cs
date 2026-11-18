using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 玩家武器發射器：支援普通射擊，並整合高級 WeaponSystem 武器系統。
/// </summary>
public class PlayerWeapon : MonoBehaviour
{
    [Header("基礎子彈 Prefab")]
    [SerializeField] private GameObject bulletPrefab;

    [Header("發射位置 Transform (未指定則使用自身)")]
    [SerializeField] private Transform firePoint;

    [Header("射擊間隔 (秒)")]
    [SerializeField] private float fireRate = 0.15f;

    private float nextFireTime;
    private WeaponSystem weaponSystem;

    public GameObject BulletPrefab
    {
        get => bulletPrefab;
        set => bulletPrefab = value;
    }

    public Transform FirePoint
    {
        get => firePoint;
        set => firePoint = value;
    }

    private void Awake()
    {
        weaponSystem = GetComponent<WeaponSystem>();
        if (firePoint == null)
        {
            firePoint = transform;
        }
    }

    private void Update()
    {
        if (IsShootPressed() && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    private bool IsShootPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.spaceKey.isPressed || keyboard.zKey.isPressed || keyboard.jKey.isPressed)
            {
                return true;
            }
        }
#endif

        try
        {
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.J))
            {
                return true;
            }
        }
        catch
        {
            // Legacy input not enabled
        }

        return false;
    }

    public void Shoot()
    {
        // 優先透過高級武器系統發射
        if (weaponSystem != null)
        {
            weaponSystem.Fire();
            return;
        }

        if (bulletPrefab == null)
        {
            Debug.LogWarning("[PlayerWeapon] bulletPrefab 尚未指定！");
            return;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
    }
}
