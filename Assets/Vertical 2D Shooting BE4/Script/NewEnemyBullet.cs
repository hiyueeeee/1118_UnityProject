using UnityEngine;

public class NewEnemyBullet : MonoBehaviour
{
    public float speed = 6f;
    public float destroyY = -6.5f;
    public int damage = 1;

    void Update()
    {
        transform.Translate(Vector3.down * (speed * Time.deltaTime), Space.World);

        if (transform.position.y < destroyY)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }
            Destroy(gameObject);
        }
    }
}