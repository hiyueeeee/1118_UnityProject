using UnityEngine;

public class PlayerLaserBeam : MonoBehaviour
{
    public int damagePerTick = 1;
    [Tooltip("雷射每隔幾秒造成一次傷害（數值越小傷害越密集）")]
    public float damageInterval = 0.1f;

    private float _nextDamageTime;

    void OnTriggerStay2D(Collider2D other)
    {
        if (Time.time < _nextDamageTime) return;

        EnemyController enemy = other.GetComponent<EnemyController>();
        if (enemy != null)
        {
            enemy.TakeDamage(damagePerTick);
            _nextDamageTime = Time.time + damageInterval;
        }
        BossController boss = other.GetComponentInParent<BossController>(); if (boss != null) boss.TakeDamage(damagePerTick);
    }
}