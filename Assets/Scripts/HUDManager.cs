using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD 管理器：即時同步顯示護盾、裝甲、蓄力條、航程進度、得分、武器狀態，並統一管理 UI 按鈕點擊。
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
    private bool soundEnabled = true;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);

        if (hudDisplayText == null)
        {
            hudDisplayText = GetComponentInChildren<Text>(true);
        }
    }

    private void Start()
    {
        if (hudDisplayText == null)
        {
            hudDisplayText = GetComponentInChildren<Text>(true);
        }

        SetupButtonListeners();
        RefreshHUD();
    }

    private void Update()
    {
        if (GameManager.Instance != null)
        {
            currentHp = GameManager.Instance.PlayerHp;
            currentShield = GameManager.Instance.PlayerShield;
            currentScore = GameManager.Instance.CurrentScore;
            voyageProgress = GameManager.Instance.VoyageProgress;
        }

        RefreshHUD();
    }

    /// <summary>
    /// 自動於運行時綁定左側面板所有按鈕事件 (音效、暫停、圖鑑、關閉)
    /// </summary>
    private void SetupButtonListeners()
    {
        // 1. 音效按鈕
        var btnSoundObj = GameObject.Find("BtnSound");
        if (btnSoundObj != null)
        {
            var btnSound = btnSoundObj.GetComponent<Button>();
            var txt = btnSoundObj.GetComponentInChildren<Text>(true);
            if (btnSound != null)
            {
                btnSound.onClick.RemoveAllListeners();
                btnSound.onClick.AddListener(() =>
                {
                    soundEnabled = !soundEnabled;
                    if (txt != null) txt.text = soundEnabled ? "音效: 開啟" : "音效: 關閉";
                    Debug.Log($"[HUDManager] 音效狀態切換: {(soundEnabled ? "開啟" : "關閉")}");
                });
            }
        }

        // 2. 暫停按鈕
        var btnPauseObj = GameObject.Find("BtnPause");
        if (btnPauseObj != null)
        {
            var btnPause = btnPauseObj.GetComponent<Button>();
            if (btnPause != null)
            {
                btnPause.onClick.RemoveAllListeners();
                btnPause.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.TogglePause();
                    }
                });
            }
        }

        // 3. 圖鑑開啟按鈕
        var btnGalleryObj = GameObject.Find("BtnGallery");
        if (btnGalleryObj != null)
        {
            var btnGallery = btnGalleryObj.GetComponent<Button>();
            if (btnGallery != null)
            {
                btnGallery.onClick.RemoveAllListeners();
                btnGallery.onClick.AddListener(() =>
                {
                    var modal = Object.FindAnyObjectByType<GalleryModalController>(FindObjectsInactive.Include);
                    if (modal != null)
                    {
                        modal.OpenModal();
                    }
                });
            }
        }

        // 4. 圖鑑關閉按鈕
        var btnCloseObj = GameObject.Find("CloseBtn");
        if (btnCloseObj != null)
        {
            var btnClose = btnCloseObj.GetComponent<Button>();
            if (btnClose != null)
            {
                btnClose.onClick.RemoveAllListeners();
                btnClose.onClick.AddListener(() =>
                {
                    var modal = Object.FindAnyObjectByType<GalleryModalController>(FindObjectsInactive.Include);
                    if (modal != null)
                    {
                        modal.CloseModal();
                    }
                });
            }
        }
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
        if (hudDisplayText == null)
        {
            hudDisplayText = GetComponentInChildren<Text>(true);
            if (hudDisplayText == null) return;
        }

        string weaponName = currentWeapon switch
        {
            CrystalType.Red_Vulcan => "火神連射砲",
            CrystalType.Blue_Laser => "電漿聚焦雷射",
            CrystalType.Yellow_Missile => "蜂巢追蹤飛彈",
            _ => "火神砲"
        };

        int shieldBars = Mathf.Clamp(Mathf.RoundToInt((float)currentShield / maxShield * 10f), 0, 10);
        int hpBars = Mathf.Clamp(Mathf.RoundToInt((float)currentHp / maxHp * 10f), 0, 10);
        int chargeBars = Mathf.Clamp(Mathf.RoundToInt(currentCharge * 10f), 0, 10);
        int voyageBars = Mathf.Clamp(Mathf.RoundToInt(voyageProgress / 10f), 0, 10);

        string sShield = new string('=', shieldBars).PadRight(10, ' ');
        string sHp = new string('=', hpBars).PadRight(10, ' ');
        string sCharge = new string('=', chargeBars).PadRight(10, ' ');
        string sVoyage = new string('=', voyageBars).PadRight(10, ' ');

        hudDisplayText.text =
            $"護盾  <color=#38bdf8>[{sShield}] {currentShield}%</color>    裝甲  <color=#4ade80>[{sHp}] {currentHp}%</color>      <color=#fde047><size=18><b>{currentScore:D6}</b></size></color>\n" +
            $"蓄力  <color=#f97316>[{sCharge}] {Mathf.RoundToInt(currentCharge * 100)}%</color>     航程  <color=#a78bfa>[{sVoyage}] {Mathf.RoundToInt(voyageProgress)}%</color>      <color=#93c5fd>{weaponName} Lv.{weaponLevel} | EMP: {empCount}</color>";
    }
}
