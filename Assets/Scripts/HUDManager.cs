using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD 管理器：即時同步顯示護盾、裝甲、蓄力條、航程進度、得分與武器狀態。
/// </summary>
public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance { get; private set; }

    [Header("頂部 HUD 文字元件")]
    [SerializeField] private Text hudDisplayText;

    private int currentHp = 100;
    private int maxHp = 100;
    private int currentShield = 100;
    private int maxShield = 100;
    private float currentCharge = 0f;
    private float voyageProgress = 0f;
    private long currentScore = 0;
    private CrystalType currentWeapon = CrystalType.Red_Vulcan;
    private int weaponLevel = 1;
    private int empCount = 3;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    private void Start()
    {
        RefreshHUD();
    }

    public void UpdateHealth(int hp, int max)
    {
        currentHp = hp;
        maxHp = max;
        RefreshHUD();
    }

    public void UpdateShield(int shield, int max)
    {
        currentShield = shield;
        maxShield = max;
        RefreshHUD();
    }

    public void UpdateChargeBar(float chargeRatio)
    {
        currentCharge = chargeRatio;
        RefreshHUD();
    }

    public void UpdateVoyageProgress(float progress)
    {
        voyageProgress = progress;
        RefreshHUD();
    }

    public void UpdateScore(long score)
    {
        currentScore = score;
        RefreshHUD();
    }

    public void UpdateWeaponStatus(CrystalType type, int level)
    {
        currentWeapon = type;
        weaponLevel = level;
        RefreshHUD();
    }

    public void UpdateEmpCount(int count)
    {
        empCount = count;
        RefreshHUD();
    }

    public void RefreshHUD()
    {
        if (hudDisplayText == null) return;

        string weaponName = currentWeapon switch
        {
            CrystalType.Red_Vulcan => "火神連射砲",
            CrystalType.Blue_Laser => "電漿聚焦雷射",
            CrystalType.Yellow_Missile => "蜂巢追蹤飛彈",
            _ => "火神砲"
        };

        int shieldBars = Mathf.RoundToInt((float)currentShield / maxShield * 10f);
        int hpBars = Mathf.RoundToInt((float)currentHp / maxHp * 10f);
        int chargeBars = Mathf.RoundToInt(currentCharge * 10f);
        int voyageBars = Mathf.RoundToInt(voyageProgress / 10f);

        string sShield = new string('=', shieldBars).PadRight(10, ' ');
        string sHp = new string('=', hpBars).PadRight(10, ' ');
        string sCharge = new string('=', chargeBars).PadRight(10, ' ');
        string sVoyage = new string('=', voyageBars).PadRight(10, ' ');

        hudDisplayText.text =
            $"護盾  <color=#38bdf8>[{sShield}] {currentShield}%</color>    裝甲  <color=#4ade80>[{sHp}] {currentHp}%</color>      <color=#fde047><size=18><b>{currentScore:D6}</b></size></color>\n" +
            $"蓄力  <color=#f97316>[{sCharge}] {Mathf.RoundToInt(currentCharge * 100)}%</color>     航程  <color=#a78bfa>[{sVoyage}] {Mathf.RoundToInt(voyageProgress)}%</color>      <color=#93c5fd>{weaponName} Lv.{weaponLevel} | EMP: {empCount}</color>";
    }
}
