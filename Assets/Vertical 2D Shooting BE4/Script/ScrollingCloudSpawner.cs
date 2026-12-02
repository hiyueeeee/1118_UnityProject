using System.Collections.Generic;
using UnityEngine;

public class ScrollingCloudSpawner : MonoBehaviour
{
    [Header("1. 小雲朵圖庫與排序設定")]
    [Tooltip("第一關藍白小雲 Sprite")]
    public Sprite[] cloudSprites;
    [Tooltip("第二關黑白小雲 Sprite（數量與順序對應第一關）")]
    public Sprite[] stage2CloudSprites;
    [Tooltip("小雲朵的 Sorting Layer（需高於大背景雲、低於戰機與子彈）")]
    public string sortingLayerName = "Default";
    public int sortingOrder = 7;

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
        public int spriteIndex;
    }

    private readonly List<CloudUnit> _clouds = new List<CloudUnit>();
    private bool _isRunning = false;
    private bool _isDarkMode = false;

    /// <summary>
    /// 由 MainMenuController 在戰機就位後呼叫啟動
    /// </summary>
    public void StartSpawning()
    {
        if (_isRunning || cloudSprites == null || cloudSprites.Length == 0) return;
        _isRunning = true;
        _isDarkMode = false;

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

            ResetCloud(unit, initialFill: true);
            _clouds.Add(unit);
        }
    }

    /// <summary>
    /// 切換所有小雲為第二關黑白雲或第一關原色藍白雲（閃爍與轉場時呼叫）
    /// </summary>
    public void SetCloudDarkMode(bool isDark)
    {
        _isDarkMode = isDark;
        Sprite[] activeSprites = GetActiveSprites();
        if (activeSprites == null || activeSprites.Length == 0) return;

        for (int i = 0; i < _clouds.Count; i++)
        {
            if (_clouds[i].renderer != null)
            {
                int idx = _clouds[i].spriteIndex % activeSprites.Length;
                _clouds[i].renderer.sprite = activeSprites[idx];

                Color c = Color.white;
                c.a = cloudAlpha;
                _clouds[i].renderer.color = c;
            }
        }
    }

    private Sprite[] GetActiveSprites()
    {
        if (_isDarkMode && stage2CloudSprites != null && stage2CloudSprites.Length > 0)
        {
            return stage2CloudSprites;
        }
        return cloudSprites;
    }

    void Update()
    {
        if (!_isRunning) return;

        for (int i = 0; i < _clouds.Count; i++)
        {
            CloudUnit unit = _clouds[i];
            unit.transform.Translate(Vector3.down * (unit.speed * Time.deltaTime), Space.World);

            if (unit.transform.position.y < despawnY)
            {
                ResetCloud(unit, initialFill: false);
            }
        }
    }

    private void ResetCloud(CloudUnit unit, bool initialFill)
    {
        Sprite[] activeSprites = GetActiveSprites();
        if (activeSprites == null || activeSprites.Length == 0) return;

        unit.spriteIndex = Random.Range(0, activeSprites.Length);
        unit.renderer.sprite = activeSprites[unit.spriteIndex];

        float t = Random.value;
        float scale = Mathf.Lerp(minScale, maxScale, t);
        unit.speed = Mathf.Lerp(minSpeed, maxSpeed, t);

        unit.transform.localScale = new Vector3(scale, scale, 1f);

        // 保持原圖色彩 (Color.white) 並維持設定透明度，保留黑白雲的白色亮部
        Color c = Color.white;
        c.a = cloudAlpha;
        unit.renderer.color = c;

        float randomX = Random.Range(minX, maxX);
        float startY = initialFill ? Random.Range(despawnY, spawnY) : spawnY + Random.Range(0f, 1.5f);
        unit.transform.position = new Vector3(randomX, startY, 0f);
    }
}