using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Stage1Validator
{
    public struct ValidationResult
    {
        public bool allPassed;
        public bool check1_Components;
        public bool check2_RigidbodyType;
        public bool check3_PrefabReferences;
        public bool check4_MovementAndClamp;
        public string report;
    }

    [MenuItem("Game/Run Stage 1 Auto Validation")]
    public static void RunValidationMenu()
    {
        var result = RunValidation();
        if (result.allPassed)
        {
            Debug.Log($"<color=green>[Stage1Validator] 所有 AI 自動驗證項目均通過！</color>\n{result.report}");
        }
        else
        {
            Debug.LogError($"<color=red>[Stage1Validator] 驗證失敗！</color>\n{result.report}");
        }
    }

    public static ValidationResult RunValidation()
    {
        ValidationResult result = new ValidationResult();
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== [階段 1] AI 自動驗證報告 ===");

        // 確保打開目前測試場景
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene")
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        }

        // 1. GameObject & Component 掛載驗證
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            result.check1_Components = false;
            sb.AppendLine("[FAIL] 場景中找不到 'Player' GameObject！");
        }
        else
        {
            var pc = player.GetComponent<PlayerController>();
            var rb = player.GetComponent<Rigidbody2D>();
            var col = player.GetComponent<BoxCollider2D>();

            if (pc != null && rb != null && col != null)
            {
                result.check1_Components = true;
                sb.AppendLine("[PASS] Player 掛載 PlayerController, Rigidbody2D, BoxCollider2D 驗證通過。");
            }
            else
            {
                result.check1_Components = false;
                sb.AppendLine($"[FAIL] Player 缺少必要組件：PC={pc != null}, RB={rb != null}, Col={col != null}");
            }

            // 2. Rigidbody2D 重力與模式驗證
            if (rb != null)
            {
                bool isZeroGravity = Mathf.Approximately(rb.gravityScale, 0f);
                bool validBodyType = rb.bodyType == RigidbodyType2D.Kinematic || rb.bodyType == RigidbodyType2D.Dynamic;
                if (isZeroGravity && validBodyType)
                {
                    result.check2_RigidbodyType = true;
                    sb.AppendLine($"[PASS] Rigidbody2D bodyType={rb.bodyType}, gravityScale={rb.gravityScale} (不受重力影響) 驗證通過。");
                }
                else
                {
                    result.check2_RigidbodyType = false;
                    sb.AppendLine($"[FAIL] Rigidbody2D 重力未歸零或模式異常：bodyType={rb.bodyType}, gravityScale={rb.gravityScale}");
                }
            }
        }

        // 3. Prefab 關聯正確性驗證
        bool weaponValid = false;
        bool spawnerValid = false;

        var weapon = Object.FindObjectOfType<PlayerWeapon>();
        if (weapon != null && weapon.BulletPrefab != null)
        {
            weaponValid = true;
            sb.AppendLine($"[PASS] PlayerWeapon.bulletPrefab 已正確綁定: {weapon.BulletPrefab.name}");
        }
        else
        {
            sb.AppendLine($"[FAIL] PlayerWeapon 或其 BulletPrefab 未綁定！(Weapon={weapon != null})");
        }

        var spawner = Object.FindObjectOfType<EnemySpawner>();
        if (spawner != null && spawner.EnemyPrefab != null)
        {
            spawnerValid = true;
            sb.AppendLine($"[PASS] EnemySpawner.enemyPrefab 已正確綁定: {spawner.EnemyPrefab.name}");
        }
        else
        {
            sb.AppendLine($"[FAIL] EnemySpawner 或其 EnemyPrefab 未綁定！(Spawner={spawner != null})");
        }

        result.check3_PrefabReferences = weaponValid && spawnerValid;

        // 4. 移動與邊界邏輯單元測試 (模擬輸入與 Viewport 邊界限制)
        if (player != null)
        {
            var pc = player.GetComponent<PlayerController>();
            var cam = Camera.main;

            if (pc != null && cam != null)
            {
                // 測試 A：平移輸入響應
                Vector3 initialPos = player.transform.position;
                pc.SimulateStep(Vector2.right, 0.1f);
                bool movedRight = player.transform.position.x > initialPos.x;

                // 測試 B：強行移動至極右邊界外 (例如 Viewport X > 1.0)，確認被 Clamp 在 [0.0, 1.0] 範圍內
                player.transform.position = cam.ViewportToWorldPoint(new Vector3(5.0f, 5.0f, 10f));
                pc.ClampPosition();

                Vector3 vp = cam.WorldToViewportPoint(player.transform.position);
                bool clampedWithinX = vp.x >= 0.0f && vp.x <= 1.0f;
                bool clampedWithinY = vp.y >= 0.0f && vp.y <= 1.0f;

                // 測試 C：強行移動至極左下邊界外 (Viewport < 0.0)
                player.transform.position = cam.ViewportToWorldPoint(new Vector3(-5.0f, -5.0f, 10f));
                pc.ClampPosition();
                Vector3 vpMin = cam.WorldToViewportPoint(player.transform.position);
                bool clampedMinWithinX = vpMin.x >= 0.0f && vpMin.x <= 1.0f;
                bool clampedMinWithinY = vpMin.y >= 0.0f && vpMin.y <= 1.0f;

                // 復原玩家位置
                player.transform.position = initialPos;

                if (movedRight && clampedWithinX && clampedWithinY && clampedMinWithinX && clampedMinWithinY)
                {
                    result.check4_MovementAndClamp = true;
                    sb.AppendLine($"[PASS] 戰機八向移動與 Camera Viewport 邊界限制單元測試通過 (Clamped VP: Max={vp:F2}, Min={vpMin:F2})。");
                }
                else
                {
                    result.check4_MovementAndClamp = false;
                    sb.AppendLine($"[FAIL] 移動或邊界 Clamp 失敗：movedRight={movedRight}, vpMax={vp}, vpMin={vpMin}");
                }
            }
            else
            {
                result.check4_MovementAndClamp = false;
                sb.AppendLine("[FAIL] 單元測試無法執行：找不到 PlayerController 或 Camera.main！");
            }
        }

        result.allPassed = result.check1_Components &&
                           result.check2_RigidbodyType &&
                           result.check3_PrefabReferences &&
                           result.check4_MovementAndClamp;

        result.report = sb.ToString();
        return result;
    }
}

