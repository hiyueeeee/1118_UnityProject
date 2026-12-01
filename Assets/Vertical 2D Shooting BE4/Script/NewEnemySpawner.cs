using UnityEngine;

public class NewEnemySpawner : MonoBehaviour
{
    [Header("1. 敵機 Prefab 清單")]
    [Tooltip("可放入多種不同造型或血量的小敵機 Prefab")]
    public GameObject[] enemyPrefabs;

    [Header("2. 生成時間與範圍設定")]
    public float spawnInterval = 1.5f;
    public float minX = -7.5f;
    public float maxX = 7.5f;
    public float spawnY = 6.2f;

    private bool _isSpawning = false;
    private float _nextSpawnTime;

    /// <summary>
    /// 由 MainMenuController 在戰機就位後呼叫啟動
    /// </summary>
    public void StartSpawning()
    {
        _isSpawning = true;
        _nextSpawnTime = Time.time + 0.5f; // 就位後 0.5 秒出現第一波敵機
    }

    public void StopSpawning()
    {
        _isSpawning = false;
    }

    void Update()
    {
        if (!_isSpawning || enemyPrefabs == null || enemyPrefabs.Length == 0) return;

        if (Time.time >= _nextSpawnTime)
        {
            SpawnRandomEnemy();
            _nextSpawnTime = Time.time + spawnInterval;
        }
    }

    private void SpawnRandomEnemy()
    {
        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        float randomX = Random.Range(minX, maxX);
        Vector3 spawnPos = new Vector3(randomX, spawnY, 0f);

        Instantiate(prefab, spawnPos, Quaternion.identity);
    }
}