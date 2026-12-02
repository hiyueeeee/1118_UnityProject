using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SquadFormationSpawner : MonoBehaviour
{
    [Header("1. 右下雙引擎敵機 Prefab")]
    public GameObject heavyEscortPrefab; // 拖入 Enemy C

    [Header("2. 緊密群體間距設定")]
    [Tooltip("橫向緊貼間距（依照你的 Sprite 寬度調整，約 0.85 ~ 1.0）")]
    public float tightSpacingX = 0.9f;
    [Tooltip("V 字型前後縱向間距")]
    public float tightSpacingY = 0.65f;
    public float spawnY = 6.5f;

    /// <summary>
    /// 階段二用：生成一排緊貼在一起的橫向牆壁編隊（3~4台緊貼）
    /// </summary>
    public void SpawnTightWallSquad(int count = 4)
    {
        if (heavyEscortPrefab == null) return;

        float totalWidth = (count - 1) * tightSpacingX;
        float maxCenterX = 2.8f - (totalWidth * 0.5f);
        float centerX = Random.Range(-maxCenterX, maxCenterX);

        for (int i = 0; i < count; i++)
        {
            float offsetX = (i - (count - 1) * 0.5f) * tightSpacingX;
            Vector3 pos = new Vector3(centerX + offsetX, spawnY, 0f);
            Instantiate(heavyEscortPrefab, pos, Quaternion.identity);
        }
    }

    /// 階段三 Boss 協同用：生成緊密 V 字型（箭頭陣）或雙側護盾編隊
    public void SpawnBossEscortVFormation()
    {
        if (heavyEscortPrefab == null) return;

        bool spawnOnLeft = Random.value > 0.5f;
        float wingCenterX = spawnOnLeft ? -4.8f : 4.8f;

        // 3 台緊密三角護衛小隊
        Vector2[] flankOffsets = new Vector2[]
        {
            new Vector2(0f, 0f),                                   // 前方尖兵
            new Vector2(-tightSpacingX * 0.55f, tightSpacingY),    // 左後機
            new Vector2(tightSpacingX * 0.55f, tightSpacingY)      // 右後機
        };

        for (int i = 0; i < flankOffsets.Length; i++)
        {
            Vector3 pos = new Vector3(wingCenterX + flankOffsets[i].x, spawnY + flankOffsets[i].y, 0f);
            Instantiate(heavyEscortPrefab, pos, Quaternion.identity);
        }
    }
}