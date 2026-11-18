using UnityEngine;

/// <summary>
/// 直線向上飛行的基礎子彈 (火神砲 Lv.1)
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 14f;
    [SerializeField] private int damage = 1;
    [SerializeField] private float maxLifetime = 5f;

    private Camera mainCamera;

    public float Speed
    {
        get => speed;
        set => speed = value;
    }

    public int Damage
    {
        get => damage;
        set => damage = value;
    }

    private void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.isKinematic = true;

        var col = GetComponent<BoxCollider2D>();
        col.isTrigger = true;

        mainCamera = Camera.main;
    }

    private void Start()
    {
        Destroy(gameObject, maxLifetime);
    }

    private void Update()
    {
        transform.Translate(Vector3.up * (speed * Time.deltaTime));
        CheckBounds();
    }

    private void CheckBounds()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null) return;
        }

        Vector3 vp = mainCamera.WorldToViewportPoint(transform.position);
        if (vp.y > 1.15f || vp.x < -0.2f || vp.x > 1.2f || vp.y < -0.2f)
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
                enemy.TakeDamage(damage);
            }
            Destroy(gameObject);
        }
    }
}

