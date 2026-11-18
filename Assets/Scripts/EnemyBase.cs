using System.Collections;
using UnityEngine;

public enum EnemyType
{
    Standard_SolarDisc, // 紫晶太陽圓盤機
    BalloonBuoy,        // 空中氣球浮標 (掉落水晶)
    ShieldGuard,        // 護盾巡洋艦 (3秒充能護盾)
    MidBoss             // Stage 1 Mid-Boss 巨型戰艦 (破甲機制，掉落維修扳手)
}

/// <summary>
/// 敵軍基類：支援 4 種主要型態（一般機、氣球浮標、護盾機、中 Boss）與護盾破甲機制。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyBase : MonoBehaviour
{
    [Header("敵機類型")]
    [SerializeField] private EnemyType enemyType = EnemyType.Standard_SolarDisc;

    [Header("飛行速度")]
    [SerializeField] private float speed = 2.8f;

    [Header("生命值")]
    [SerializeField] private int maxHp = 1;

    [Header("護盾值 (0 表示無護盾)")]
    [SerializeField] private int maxShield = 0;

    [Header("掉落 Prefab (水晶或維修扳手)")]
    [SerializeField] private GameObject dropItemPrefab;

    [Header("爆炸特效 Prefab")]
    [SerializeField] private GameObject explosionPrefab;

    [Header("敵機子彈 Prefab")]
    [SerializeField] private GameObject enemyBulletPrefab;

    [Header("射擊冷卻 (秒)")]
    [SerializeField] private float shootInterval = 2.0f;
    private float nextShootTime;

    private int currentHp;
    private int currentShield;
    private float lastHitTime = -99f;
    private Camera mainCamera;
    private SpriteRenderer sr;

    public EnemyType Type { get => enemyType; set => enemyType = value; }
    public float Speed { get => speed; set => speed = value; }
    public int MaxHp { get => maxHp; set => maxHp = value; }
    public int CurrentHp => currentHp;
    public int CurrentShield => currentShield;
    public GameObject DropItemPrefab { get => dropItemPrefab; set => dropItemPrefab = value; }
    public GameObject ExplosionPrefab { get => explosionPrefab; set => explosionPrefab = value; }

    private void Awake()
    {
        currentHp = maxHp;
        currentShield = maxShield;
        sr = GetComponent<SpriteRenderer>();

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

        gameObject.tag = "Enemy";
        mainCamera = Camera.main;
        nextShootTime = Time.time + Random.Range(0.8f, shootInterval);
    }

    private void Update()
    {
        transform.Translate(Vector3.down * (speed * Time.deltaTime));

        // 週期性發射敵彈 (MidBoss 與一般機)
        if (enemyBulletPrefab != null && Time.time >= nextShootTime)
        {
            Instantiate(enemyBulletPrefab, transform.position, Quaternion.identity);
            nextShootTime = Time.time + shootInterval;
        }

        // 護盾敵機機制：未受擊 3 秒後自動充能恢復護盾
        if (enemyType == EnemyType.ShieldGuard && maxShield > 0)
        {
            if (currentShield < maxShield && Time.time - lastHitTime >= 3.0f)
            {
                currentShield = maxShield;
                Debug.Log($"[EnemyBase] {gameObject.name} 護盾已重新充能完畢！");
            }
        }

        CheckBounds();
    }

    private void CheckBounds()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        Vector3 vp = mainCamera.WorldToViewportPoint(transform.position);
        if (vp.y < -0.25f)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 普通子彈攻擊：受到護盾阻擋
    /// </summary>
    public void TakeDamage(int damage)
    {
        lastHitTime = Time.time;

        if (currentShield > 0)
        {
            currentShield -= damage;
            if (currentShield < 0) currentShield = 0;
            StartCoroutine(FlashColor(new Color(0.3f, 0.7f, 1f, 1f))); // 藍光護盾被擊提示
            return;
        }

        // Mid-Boss 對普通子彈有厚重裝甲抗性
        if (enemyType == EnemyType.MidBoss)
        {
            damage = Mathf.Max(1, damage / 2);
        }

        currentHp -= damage;
        StartCoroutine(FlashColor(Color.red));

        if (currentHp <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// 貫穿雷射 / 蓄力重擊：具備破甲 (Armor Piercing) 效果，無視普通護盾並造成全額傷害
    /// </summary>
    public void TakePiercingDamage(int damage)
    {
        lastHitTime = Time.time;
        currentShield = 0; // 直接破甲

        currentHp -= damage;
        StartCoroutine(FlashColor(new Color(1f, 0.9f, 0.2f, 1f))); // 破甲金光閃爍

        if (currentHp <= 0)
        {
            Die();
        }
    }

    private IEnumerator FlashColor(Color c)
    {
        if (sr != null)
        {
            Color old = sr.color;
            sr.color = c;
            yield return new WaitForSeconds(0.08f);
            if (sr != null) sr.color = old;
        }
    }

    private void Die()
    {
        // 加分
        if (GameManager.Instance != null)
        {
            int scoreAdd = enemyType == EnemyType.MidBoss ? 5000 : (enemyType == EnemyType.ShieldGuard ? 800 : 200);
            GameManager.Instance.AddScore(scoreAdd);
        }

        // 掉落道具 (氣球浮標掉水晶 / 中 Boss 掉維修扳手)
        if (dropItemPrefab != null)
        {
            Instantiate(dropItemPrefab, transform.position, Quaternion.identity);
        }

        PlayExplosion();
        Destroy(gameObject);
    }

    private void PlayExplosion()
    {
        if (explosionPrefab != null)
        {
            var exp = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(exp, 0.3f);
            return;
        }

        // 動態生成防粉色 URP 爆炸
        GameObject vfxObj = new GameObject("ExplosionParticles");
        vfxObj.transform.position = transform.position;

        var psRenderer = vfxObj.AddComponent<ParticleSystemRenderer>();
        Shader urpShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (urpShader != null)
        {
            Material vfxMat = new Material(urpShader);
            vfxMat.color = new Color(1f, 0.82f, 0.25f, 1f);
            psRenderer.material = vfxMat;
        }

        ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.20f;
        main.startSpeed = 4.5f;
        main.startSize = 0.16f;
        main.startColor = new Color(1f, 0.8f, 0.2f, 1f);
        main.loop = false;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 14) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        ps.Play();
        Destroy(vfxObj, 0.25f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Bullet"))
        {
            var laser = other.GetComponent<LaserBeam>();
            if (laser != null)
            {
                TakePiercingDamage(laser.Damage);
                return;
            }

            var bullet = other.GetComponent<Bullet>();
            int dmg = bullet != null ? bullet.Damage : 1;
            TakeDamage(dmg);
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("Player"))
        {
            var pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                pc.TakeHit(15);
            }
            if (enemyType != EnemyType.MidBoss)
            {
                Die();
            }
        }
    }
}
