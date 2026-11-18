using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 遊戲核心管理器：管理分數、血量、護盾、航程進度與 P 鍵暫停系統。
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("玩家狀態")]
    [SerializeField] private int playerHp = 100;
    [SerializeField] private int maxHp = 100;
    [SerializeField] private int playerShield = 100;
    [SerializeField] private int maxShield = 100;
    [SerializeField] private long currentScore = 0;

    [Header("航程進度 (%)")]
    [Range(0f, 100f)]
    [SerializeField] private float voyageProgress = 0f;
    [SerializeField] private float voyageDuration = 120f; // 120 秒完成航程 100%

    [Header("暫停狀態與 Overlay")]
    [SerializeField] private bool isPaused = false;
    [SerializeField] private GameObject pauseOverlay;

    public int PlayerHp => playerHp;
    public int PlayerShield => playerShield;
    public long CurrentScore => currentScore;
    public float VoyageProgress => voyageProgress;
    public bool IsPaused => isPaused;
    public GameObject PauseOverlay { get => pauseOverlay; set => pauseOverlay = value; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    private void Update()
    {
        CheckPauseInput();

        if (!isPaused)
        {
            // 推進航程進度
            if (voyageProgress < 100f)
            {
                voyageProgress += (100f / voyageDuration) * Time.deltaTime;
                if (voyageProgress > 100f) voyageProgress = 100f;
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateVoyageProgress(voyageProgress);
            }
        }
    }

    private void CheckPauseInput()
    {
        bool pausePressed = false;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && kb.pKey.wasPressedThisFrame) pausePressed = true;
#endif
        try
        {
            if (Input.GetKeyDown(KeyCode.P)) pausePressed = true;
        }
        catch { }

        if (pausePressed)
        {
            TogglePause();
        }
    }

    /// <summary>
    /// 切換遊戲暫停 (Time.timeScale 0 / 1)
    /// </summary>
    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;

        if (pauseOverlay != null)
        {
            pauseOverlay.SetActive(isPaused);
        }

        Debug.Log($"[GameManager] 暫停切換: isPaused={isPaused}, timeScale={Time.timeScale}");
    }

    public void AddScore(int points)
    {
        currentScore += points;
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateScore(currentScore);
        }
    }

    public void HealPlayer(int amount)
    {
        playerHp = Mathf.Clamp(playerHp + amount, 0, maxHp);
        Debug.Log($"[GameManager] 戰機維修回復！HP={playerHp}/{maxHp}");
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateHealth(playerHp, maxHp);
        }
    }

    public void DamagePlayer(int amount)
    {
        if (playerShield > 0)
        {
            playerShield = Mathf.Max(0, playerShield - amount);
        }
        else
        {
            playerHp = Mathf.Max(0, playerHp - amount);
        }

        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.UpdateShield(playerShield, maxShield);
            HUDManager.Instance.UpdateHealth(playerHp, maxHp);
        }
    }
}

