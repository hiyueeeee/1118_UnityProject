using UnityEngine;

/// <summary>
/// 貫穿電漿聚焦雷射：高速度、直射貫穿，專門克制重盾與 Mid-Boss。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class LaserBeam : MonoBehaviour
{
    [SerializeField] private float speed = 22f;
    [SerializeField] private int damage = 2;

    private Camera mainCamera;

    public int Damage => damage;

    private void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        var col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        gameObject.tag = "Bullet";
        mainCamera = Camera.main;
    }

    private void Update()
    {
        transform.Translate(Vector3.up * (speed * Time.deltaTime));
        CheckBounds();
    }

    private void CheckBounds()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        Vector3 vp = mainCamera.WorldToViewportPoint(transform.position);
        if (vp.y > 1.15f || vp.x < -0.2f || vp.x > 1.2f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            var enemy = other.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                // 雷射具備破甲 (Armor Piercing)
                enemy.TakePiercingDamage(damage);
            }
            // 貫穿雷射不立即銷毀，繼續穿透向上！
        }
    }
}

