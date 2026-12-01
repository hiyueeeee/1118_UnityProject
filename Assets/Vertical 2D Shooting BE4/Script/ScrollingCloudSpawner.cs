using System.Collections.Generic;
using UnityEngine;

public class ScrollingCloudSpawner : MonoBehaviour
{
    [Header("1. 小雲朵圖庫與排序設定")]
    [Tooltip("把你的幾張小雲 Sprite 拖進來")]
    public Sprite[] cloudSprites;
    [Tooltip("小雲朵的 Sorting Layer（需高於大背景雲、低於戰機與子彈）")]
    public string sortingLayerName = "Default";
    public int sortingOrder = 5;

    [Header("2. 生成數量與範圍 (世界座標)")]
    [Tooltip("畫面上同時維持的小雲數量")]
    public int poolSize = 10;
    [Tooltip("左右生成 X 軸範圍")]
    public float minX = -3.2f;
    public float maxX = 3.2f;
    [Tooltip("上方出現點與下方回收點的 Y 軸座標")]
    public float spawnY = 6.5f;
    public float despawnY = -6.5f;

    [Header("3. 速度與遠近層次變化")]
    public float minSpeed = 1.5f;
    public float maxSpeed = 3.5f;
    public float minScale = 0.6f;
    public float maxScale = 1.1f;
    [Range(0.1f, 1f)]
    public float cloudAlpha = 0.85f;

    private class CloudUnit
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public float speed;
    }

    private readonly List<CloudUnit> _clouds = new List<CloudUnit>();
    private bool _isRunning = false;

    /// <summary>
    /// 由 MainMenuController 在戰機就位後呼叫啟動
    /// </summary>
    public void StartSpawning()
    {
        if (_isRunning || cloudSprites == null || cloudSprites.Length == 0) return;
        _isRunning = true;

        for (int i = 0; i < poolSize; i++)
        {
            GameObject go = new GameObject($"SmallCloud_{i}");
            go.transform.SetParent(transform);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;

            CloudUnit unit = new CloudUnit
            {
                transform = go.transform,
                renderer = sr
            };

            // 第一次生成時隨機分布在整個畫面高度內，避免開戰瞬間畫面全空
            ResetCloud(unit, initialFill: true);
            _clouds.Add(unit);
        }
    }

    void Update()
    {
        if (!_isRunning) return;

        for (int i = 0; i < _clouds.Count; i++)
        {
            CloudUnit unit = _clouds[i];
            unit.transform.Translate(Vector3.down * (unit.speed * Time.deltaTime), Space.World);

            // 飄出畫面底部後，重新回到畫面上方
            if (unit.transform.position.y < despawnY)
            {
                ResetCloud(unit, initialFill: false);
            }
        }
    }

    private void ResetCloud(CloudUnit unit, bool initialFill)
    {
        // 隨機挑一張小雲圖片
        unit.renderer.sprite = cloudSprites[Random.Range(0, cloudSprites.Length)];

        // 隨機決定大小，並讓「大雲飛得快、小雲飛得慢」產生自然景深
        float t = Random.value;
        float scale = Mathf.Lerp(minScale, maxScale, t);
        unit.speed = Mathf.Lerp(minSpeed, maxSpeed, t);

        unit.transform.localScale = new Vector3(scale, scale, 1f);

        // 設定半透明（可選，讓小雲不搶走子彈視覺焦點）
        Color c = unit.renderer.color;
        c.a = cloudAlpha;
        unit.renderer.color = c;

        float randomX = Random.Range(minX, maxX);
        float startY = initialFill ? Random.Range(despawnY, spawnY) : spawnY + Random.Range(0f, 1.5f);
        unit.transform.position = new Vector3(randomX, startY, 0f);
    }
}