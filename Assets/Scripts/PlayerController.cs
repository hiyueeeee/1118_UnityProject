using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 戰機控制器：支援 WASD / 方向鍵八向平滑移動，並透過 Camera Viewport 限制在邊界內。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("玩家編號 (1: 1P, 2: 2P, 0: 單人相容模式)")]
    [SerializeField] private int playerIndex = 0;

    [Header("移動速度")]
    [SerializeField] private float moveSpeed = 8.5f;

    [Header("邊界 Viewport 設定 (0 ~ 1)")]
    [SerializeField] private Vector2 minViewport = new Vector2(0.06f, 0.06f);
    [SerializeField] private Vector2 maxViewport = new Vector2(0.94f, 0.94f);

    private Rigidbody2D rb;
    private Camera targetCamera;
    private Vector2 inputDirection;

    // 用於單元測試/自動驗證模擬輸入
    public bool OverrideInput { get; set; } = false;
    public Vector2 SimulatedInput { get; set; } = Vector2.zero;

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = value;
    }

    public Vector2 MinViewport
    {
        get => minViewport;
        set => minViewport = value;
    }

    public Vector2 MaxViewport
    {
        get => maxViewport;
        set => maxViewport = value;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = true;
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void Update()
    {
        ReadInput();
        ApplyMovement(Time.deltaTime);
    }

    private void ReadInput()
    {
        if (OverrideInput)
        {
            inputDirection = SimulatedInput.normalized;
            return;
        }

        float h = 0f;
        float v = 0f;

#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (playerIndex == 1 || playerIndex == 0) // 1P 或 單人
            {
                if (keyboard.aKey.isPressed) h -= 1f;
                if (keyboard.dKey.isPressed) h += 1f;
                if (keyboard.sKey.isPressed) v -= 1f;
                if (keyboard.wKey.isPressed) v += 1f;
            }

            if (playerIndex == 2 || playerIndex == 0) // 2P 或 單人
            {
                if (keyboard.leftArrowKey.isPressed) h -= 1f;
                if (keyboard.rightArrowKey.isPressed) h += 1f;
                if (keyboard.downArrowKey.isPressed) v -= 1f;
                if (keyboard.upArrowKey.isPressed) v += 1f;
            }
        }
#endif

        // 多重防線：Fallback 至 Legacy KeyCode
        if (Mathf.Approximately(h, 0f) && Mathf.Approximately(v, 0f))
        {
            try
            {
                if (playerIndex == 1 || playerIndex == 0)
                {
                    if (Input.GetKey(KeyCode.A)) h -= 1f;
                    if (Input.GetKey(KeyCode.D)) h += 1f;
                    if (Input.GetKey(KeyCode.S)) h -= 1f;
                    if (Input.GetKey(KeyCode.W)) v += 1f;
                }

                if (playerIndex == 2 || playerIndex == 0)
                {
                    if (Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
                    if (Input.GetKey(KeyCode.RightArrow)) h += 1f;
                    if (Input.GetKey(KeyCode.DownArrow)) v -= 1f;
                    if (Input.GetKey(KeyCode.UpArrow)) v += 1f;
                }

                if (Mathf.Approximately(h, 0f) && Mathf.Approximately(v, 0f) && playerIndex == 0)
                {
                    h = Input.GetAxisRaw("Horizontal");
                    v = Input.GetAxisRaw("Vertical");
                }
            }
            catch
            {
                // 忽略非啟用異常
            }
        }

        inputDirection = new Vector2(h, v).normalized;
    }

    private void ApplyMovement(float dt)
    {
        if (inputDirection.sqrMagnitude <= 0.0001f) return;

        Vector3 nextPos = transform.position + (Vector3)(inputDirection * (moveSpeed * dt));
        nextPos = ClampWorldPosition(nextPos);

        transform.position = nextPos;
        if (rb != null)
        {
            rb.position = nextPos;
        }
    }

    public Vector3 ClampWorldPosition(Vector3 worldPos)
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null) return worldPos;
        }

        Vector3 vp = targetCamera.WorldToViewportPoint(worldPos);
        vp.x = Mathf.Clamp(vp.x, minViewport.x, maxViewport.x);
        vp.y = Mathf.Clamp(vp.y, minViewport.y, maxViewport.y);

        Vector3 clamped = targetCamera.ViewportToWorldPoint(vp);
        clamped.z = worldPos.z;
        return clamped;
    }

    public void ClampPosition()
    {
        transform.position = ClampWorldPosition(transform.position);
        if (rb != null)
        {
            rb.position = transform.position;
        }
    }

    /// <summary>
    /// 提供外部或單元測試模擬一步移動與邊界限制
    /// </summary>
    public void SimulateStep(Vector2 direction, float deltaTime)
    {
        inputDirection = direction.normalized;
        ApplyMovement(deltaTime);
    }
}
