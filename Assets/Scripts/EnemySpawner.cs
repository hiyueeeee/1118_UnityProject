using System.Collections;
using UnityEngine;

/// <summary>
/// 敵機生成器：於右側遊戲畫面上方隨機位置持續生成紫晶太陽圓盤機。
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("敵機 Prefab")]
    [SerializeField] private GameObject enemyPrefab;

    [Header("生成間隔 (秒)")]
    [SerializeField] private float spawnInterval = 1.2f;

    [Header("生成 Viewport X 軸範圍 (遊戲視窗內 0.15 ~ 0.85)")]
    [SerializeField] private float minViewportX = 0.15f;
    [SerializeField] private float maxViewportX = 0.85f;

    [Header("是否於 Start 自動開始生成")]
    [SerializeField] private bool autoStart = true;

    private Coroutine spawnCoroutine;
    private Camera targetCamera;

    public GameObject EnemyPrefab
    {
        get => enemyPrefab;
        set => enemyPrefab = value;
    }

    public float SpawnInterval
    {
        get => spawnInterval;
        set => spawnInterval = value;
    }

    private void Awake()
    {
        targetCamera = Camera.main;
    }

    private void Start()
    {
        if (autoStart)
        {
            StartSpawning();
        }
    }

    public void StartSpawning()
    {
        if (spawnCoroutine == null)
        {
            spawnCoroutine = StartCoroutine(SpawnRoutine());
        }
    }

    public void StopSpawning()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    private IEnumerator SpawnRoutine()
    {
        // 稍作緩衝後開始生成
        yield return new WaitForSeconds(0.5f);
        while (true)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    public GameObject SpawnEnemy()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning("[EnemySpawner] enemyPrefab 尚未指定！");
            return null;
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null) return null;
        }

        float randomX = Random.Range(minViewportX, maxViewportX);
        Vector3 spawnViewport = new Vector3(randomX, 1.05f, 10f);
        Vector3 worldPos = targetCamera.ViewportToWorldPoint(spawnViewport);
        worldPos.z = 0f;

        return Instantiate(enemyPrefab, worldPos, Quaternion.identity);
    }
}
