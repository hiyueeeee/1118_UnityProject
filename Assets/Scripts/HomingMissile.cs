using UnityEngine;

/// <summary>
/// 蜂巢追蹤飛彈：自動尋引最近敵機並發動精準追擊。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class HomingMissile : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float rotateSpeed = 360f;
    [SerializeField] private int damage = 2;

    private Transform target;
    private Camera mainCamera;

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

    private void Start()
    {
        FindNearestTarget();
    }

    private void Update()
    {
        if (target == null)
        {
            FindNearestTarget();
        }

        if (target != null)
        {
            Vector2 dir = (Vector2)target.position - (Vector2)transform.position;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            Quaternion q = Quaternion.AngleAxis(angle, Vector3.forward);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, q, rotateSpeed * Time.deltaTime);
        }

        transform.Translate(Vector3.up * (speed * Time.deltaTime));
        CheckBounds();
    }

    private void FindNearestTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float minDist = float.MaxValue;
        Transform best = null;

        for (int i = 0; i < enemies.Length; i++)
        {
            float d = Vector2.Distance(transform.position, enemies[i].transform.position);
            if (d < minDist && enemies[i].transform.position.y > transform.position.y - 1f)
            {
                minDist = d;
                best = enemies[i].transform;
            }
        }
        target = best;
    }

    private void CheckBounds()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        Vector3 vp = mainCamera.WorldToViewportPoint(transform.position);
        if (vp.y > 1.2f || vp.y < -0.3f || vp.x < -0.3f || vp.x > 1.3f)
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

