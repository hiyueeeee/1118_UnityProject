using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    public float speed = 15f;
    public float destroyY = 6.5f;

    void Update()
    {
        transform.Translate(Vector3.up * (speed * Time.deltaTime), Space.World);

        if (transform.position.y > destroyY)
        {
            Destroy(gameObject);
        }
    }
}