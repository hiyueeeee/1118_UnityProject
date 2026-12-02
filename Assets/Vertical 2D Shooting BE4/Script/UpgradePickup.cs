using UnityEngine;
using DG.Tweening;

public class UpgradePickup : MonoBehaviour
{
    public enum UpgradeType
    {
        WeaponLevelUp, // 累積升級條經驗，滿了才升級武器
        TimedLaser,    // 限時大面積貫穿雷射
        AddWingmen     // 召喚左右兩側小機組
    }

    public UpgradeType upgradeType = UpgradeType.WeaponLevelUp;
    [Tooltip("若為武器升級水晶，吃到時增加的升級條點數")]
    public float expAmount = 1f;
    [Tooltip("吃到此獎勵時恢復的血量")]
    public int healAmount = 1;
    public float fallSpeed = 2.2f;
    public float despawnY = -6.5f;

    [Tooltip("若為限時雷射，持續幾秒")]
    public float laserDuration = 6f;
    [Tooltip("若為召喚小機組，每顆道具持續幾秒")]
    public float wingmenDuration = 10f;

    void Start()
    {
        transform.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6, 0.6f);
    }

    void Update()
    {
        transform.Translate(Vector3.down * (fallSpeed * Time.deltaTime), Space.World);

        if (transform.position.y < despawnY)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            NewPlayerController player = other.GetComponentInParent<NewPlayerController>();
            if (player != null)
            {
                float duration = (upgradeType == UpgradePickup.UpgradeType.AddWingmen) ? wingmenDuration : laserDuration;
                player.ApplyUpgrade(upgradeType, duration, expAmount);
            }

            // 拿到任何獎勵都會恢復一點血量
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.Heal(healAmount);
            }

            Destroy(gameObject);
        }
    }
}