using UnityEngine;

public enum CrystalType
{
    Red_Vulcan = 0,
    Blue_Laser = 1,
    Yellow_Missile = 2
}

/// <summary>
/// 彈跳核心水晶：受擊物理向上彈跳並循環切換顏色 (紅 -> 藍 -> 黃)，被玩家吸收升級武器。
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class CrystalItem : MonoBehaviour
{
    [Header("水晶當前類型")]
    [SerializeField] private CrystalType currentType = CrystalType.Red_Vulcan;

    [Header("向上彈跳衝量")]
    [SerializeField] private float bounceImpulse = 6f;

    [Header("下落速度限制")]
    [SerializeField] private float fallSpeed = 1.2f;

    [Header("水晶顏色 Sprite")]
    [SerializeField] private Sprite redSprite;
    [SerializeField] private Sprite blueSprite;
    [SerializeField] private Sprite yellowSprite;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private bool isMagnetized = false;
    private Transform magnetTarget;
    private Camera targetCamera;

    public CrystalType CurrentType
    {
        get => currentType;
        set
        {
            currentType = value;
            UpdateVisual();
        }
    }

    public Sprite RedSprite { get => redSprite; set => redSprite = value; }
    public Sprite BlueSprite { get => blueSprite; set => blueSprite = value; }
    public Sprite YellowSprite { get => yellowSprite; set => yellowSprite = value; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

        if (rb != null)
        {
            rb.gravityScale = 0.4f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = true;
        }

        var col = GetComponent<CircleCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
            col.radius = 0.35f;
        }

        gameObject.tag = "Crystal";
        targetCamera = Camera.main;
        UpdateVisual();
    }

    private void Update()
    {
        if (isMagnetized && magnetTarget != null)
        {
            // EMP 磁吸快速飛向目標玩家
            transform.position = Vector3.MoveTowards(transform.position, magnetTarget.position, 14f * Time.deltaTime);
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
        else
        {
            // 限制下落終端速度
            if (rb != null && rb.linearVelocity.y < -fallSpeed)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -fallSpeed);
            }
        }

        CheckBounds();
    }

    private void CheckBounds()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null) return;

        Vector3 vp = targetCamera.WorldToViewportPoint(transform.position);
        if (vp.y < -0.2f)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 子彈擊中水晶觸發向上彈跳與變色循環
    /// </summary>
    public void OnHitByBullet()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(Random.Range(-0.8f, 0.8f), bounceImpulse);
        }

        // 循環變換顏色 (紅 -> 藍 -> 黃 -> 紅)
        CycleNextColor();
    }

    public void CycleNextColor()
    {
        currentType = (CrystalType)(((int)currentType + 1) % 3);
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        switch (currentType)
        {
            case CrystalType.Red_Vulcan:
                if (redSprite != null) sr.sprite = redSprite;
                sr.color = Color.white;
                break;
            case CrystalType.Blue_Laser:
                if (blueSprite != null) sr.sprite = blueSprite;
                sr.color = Color.white;
                break;
            case CrystalType.Yellow_Missile:
                if (yellowSprite != null) sr.sprite = yellowSprite;
                sr.color = Color.white;
                break;
        }
    }

    public void AttractTo(Transform target)
    {
        isMagnetized = true;
        magnetTarget = target;
        if (rb != null) rb.gravityScale = 0f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Bullet"))
        {
            OnHitByBullet();
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("Player"))
        {
            var ws = other.GetComponent<WeaponSystem>();
            if (ws != null)
            {
                ws.CollectCrystal(currentType);
            }
            Destroy(gameObject);
        }
    }
}
