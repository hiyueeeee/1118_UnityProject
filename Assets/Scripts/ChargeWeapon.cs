using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 蓄力重擊控制器：長按射擊鍵累積蓄力值，放開時釋放大範圍絕招。
/// </summary>
[RequireComponent(typeof(WeaponSystem))]
public class ChargeWeapon : MonoBehaviour
{
    [Header("蓄力所需時間 (秒)")]
    [SerializeField] private float maxChargeTime = 1.4f;

    [Header("當前蓄力進度 (0 ~ 1)")]
    [SerializeField] private float currentCharge = 0f;

    private WeaponSystem weaponSystem;
    private bool isHoldingShoot = false;
    private float holdDuration = 0f;

    public float CurrentChargeRatio => Mathf.Clamp01(currentCharge);

    private void Awake()
    {
        weaponSystem = GetComponent<WeaponSystem>();
    }

    private void Update()
    {
        bool shootPressed = IsShootKeyPressed();

        if (shootPressed)
        {
            holdDuration += Time.deltaTime;
            currentCharge = Mathf.Clamp01(holdDuration / maxChargeTime);

            // 長按同時保持普通射擊
            if (weaponSystem != null && weaponSystem.CanFire())
            {
                weaponSystem.Fire();
            }
        }
        else
        {
            // 放開射擊鍵時，若蓄力已滿 (>= 1.0f)，觸發超載絕招
            if (currentCharge >= 1.0f)
            {
                ReleaseChargeAttack();
            }

            holdDuration = 0f;
            currentCharge = 0f;
        }

        // 也支援獨立釋放重擊鍵 (X / K)
        if (IsHeavyReleaseKeyPressed() && currentCharge >= 1.0f)
        {
            ReleaseChargeAttack();
            holdDuration = 0f;
            currentCharge = 0f;
        }

        // 同步通知 HUD 蓄力條
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateChargeBar(currentCharge);
        }
    }

    private bool IsShootKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.spaceKey.isPressed || kb.zKey.isPressed || kb.jKey.isPressed) return true;
        }
#endif
        try
        {
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.J)) return true;
        }
        catch { }

        return false;
    }

    private bool IsHeavyReleaseKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.xKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame) return true;
        }
#endif
        try
        {
            if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.K)) return true;
        }
        catch { }

        return false;
    }

    public void ReleaseChargeAttack()
    {
        Debug.Log("[ChargeWeapon] ★★★ 觸發大範圍蓄力超載絕招！ ★★★");
        if (weaponSystem == null) return;

        Vector3 pos = transform.position;

        switch (weaponSystem.WeaponType)
        {
            case CrystalType.Red_Vulcan:
                // 超載火網：24 路 360 度散射
                if (weaponSystem.VulcanBulletPrefab != null)
                {
                    for (int i = 0; i < 24; i++)
                    {
                        float angle = i * (360f / 24f);
                        Instantiate(weaponSystem.VulcanBulletPrefab, pos, Quaternion.Euler(0, 0, angle));
                    }
                }
                break;

            case CrystalType.Blue_Laser:
                // 離子巨砲：8 道全屏並排極速光束
                if (weaponSystem.LaserBulletPrefab != null)
                {
                    for (int i = -4; i <= 4; i++)
                    {
                        Vector3 offset = new Vector3(i * 0.45f, 0, 0);
                        Instantiate(weaponSystem.LaserBulletPrefab, pos + offset, Quaternion.identity);
                    }
                }
                break;

            case CrystalType.Yellow_Missile:
                // 蜂巢齊射：16 枚導引飛彈向四周噴發尋標
                if (weaponSystem.MissileBulletPrefab != null)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float angle = -75f + i * 10f;
                        Instantiate(weaponSystem.MissileBulletPrefab, pos, Quaternion.Euler(0, 0, angle));
                    }
                }
                break;
        }
    }
}

