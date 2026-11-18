using UnityEngine;

/// <summary>
/// 敵軍子彈：向下飛行，擊中戰機時造成扣血/護盾傷害。
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyBullet : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private int damage = 12;

    private Camera targetCamera;

    public int Damage => damage;

    private void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        var col = GetComponent<CircleCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
            col.radius = 0.2f;
        }

        gameObject.tag = "EnemyBullet";
        targetCamera = Camera.main;
    }

    private void Update()
    {
        transform.Translate(Vector3.down * (speed * Time.deltaTime));

        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera != null)
        {
            Vector3 vp = targetCamera.WorldToViewportPoint(transform.position);
            if (vp.y < -0.2f || vp.x < -0.2f || vp.x > 1.2f)
            {
                Destroy(gameObject);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            var pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                pc.TakeHit(damage);
            }
            Destroy(gameObject);
        }
    }
}

