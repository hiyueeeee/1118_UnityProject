using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 全螢幕 EMP 脈衝炸彈：清空敵彈、擊毀小敵機，並自動磁吸吸引全場水晶。
/// </summary>
public class EMPBomb : MonoBehaviour
{
    [Header("剩餘 EMP 數量")]
    [SerializeField] private int empCount = 3;

    public int EmpCount => empCount;

    private void Update()
    {
        if (IsEmpTriggered())
        {
            UseEMP();
        }
    }

    private bool IsEmpTriggered()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame ||
                kb.cKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame)
            {
                return true;
            }
        }
#endif
        try
        {
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) ||
                Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.L))
            {
                return true;
            }
        }
        catch { }

        return false;
    }

    public void UseEMP()
    {
        if (empCount <= 0)
        {
            Debug.Log("[EMPBomb] EMP 彈藥不足！");
            return;
        }

        empCount--;
        Debug.Log($"[EMPBomb] ★★★ 釋放 EMP 全螢幕脈衝衝擊波！剩餘: {empCount} ★★★");

        // 1. 吸引全場所有水晶
        var crystals = Object.FindObjectsOfType<CrystalItem>();
        for (int i = 0; i < crystals.Length; i++)
        {
            crystals[i].AttractTo(transform);
        }

        // 2. 清空全場一般敵機 (非 Boss)
        var enemies = Object.FindObjectsOfType<EnemyBase>();
        for (int i = 0; i < enemies.Length; i++)
        {
            enemies[i].TakeDamage(999);
        }

        // 3. 通知 HUD 更新
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateEmpCount(empCount);
        }
    }

    public void AddEmp(int amount = 1)
    {
        empCount += amount;
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateEmpCount(empCount);
        }
    }
}

