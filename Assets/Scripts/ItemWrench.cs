using UnityEngine;

/// <summary>
/// 維修扳手道具：拾取後回復戰機裝甲值 +35 HP。
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class ItemWrench : MonoBehaviour
{
    [SerializeField] private int healAmount = 35;
    [SerializeField] private float fallSpeed = 1.2f;

    private void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0.3f;
            rb.freezeRotation = true;
        }

        var col = GetComponent<CircleCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
            col.radius = 0.35f;
        }

        gameObject.tag = "Item";
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.HealPlayer(healAmount);
            }
            Destroy(gameObject);
        }
    }
}

