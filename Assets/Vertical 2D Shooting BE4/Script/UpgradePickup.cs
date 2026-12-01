using UnityEngine;
using DG.Tweening;

public class UpgradePickup : MonoBehaviour
{
    public enum UpgradeType
    {
        WeaponLevelUp, // 子彈攻擊模式升級 (Lv.1 -> Lv.2 -> Lv.3)
        TimedLaser,    // 限時大面積貫穿雷射
        AddWingmen     // 召喚左右兩側小機組
    }

    public UpgradeType upgradeType = UpgradeType.WeaponLevelUp;
    public float fallSpeed = 2.2f;
    public float despawnY = -6.5f;

    [Tooltip("若為限時雷射，持續幾秒")]
    public float laserDuration = 6f;

    void Start()
    {
        // 生成時先 Q 彈微跳一下，增加掉落吸睛感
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
                player.ApplyUpgrade(upgradeType, laserDuration);
            }
            Destroy(gameObject);
        }
    }
}