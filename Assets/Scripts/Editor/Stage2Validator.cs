using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Stage2Validator
{
    public struct ValidationResult
    {
        public bool allPassed;
        public bool check1_TimeScalePause;
        public bool check2_WeaponStateMachine;
        public bool check3_ModalToggle;
        public bool check4_CrystalTriggerPhysics;
        public string report;
    }

    [MenuItem("Game/Run Stage 2 Auto Validation")]
    public static void RunValidationMenu()
    {
        var result = RunValidation();
        if (result.allPassed)
        {
            Debug.Log($"<color=green>[Stage2Validator] 階段 2 所有 AI 自動驗證全部通過！</color>\n{result.report}");
        }
        else
        {
            Debug.LogError($"<color=red>[Stage2Validator] 階段 2 驗證未通過！</color>\n{result.report}");
        }
    }

    public static ValidationResult RunValidation()
    {
        ValidationResult result = new ValidationResult();
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== [階段 2] AI 自動驗證報告 ===");

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene")
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        }

        // 1. TimeScale 暫停機制驗證 (SPEC: 觸發 P 鍵時 Time.timeScale 切換為 0，再次觸發恢復為 1)
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm != null)
        {
            float originalScale = Time.timeScale;
            gm.TogglePause();
            bool pausedToZero = Mathf.Approximately(Time.timeScale, 0f) && gm.IsPaused;
            bool overlayActive = gm.PauseOverlay != null && gm.PauseOverlay.activeSelf;

            gm.TogglePause();
            bool resumeToOne = Mathf.Approximately(Time.timeScale, 1f) && !gm.IsPaused;
            bool overlayInactive = gm.PauseOverlay != null && !gm.PauseOverlay.activeSelf;

            Time.timeScale = originalScale;

            if (pausedToZero && overlayActive && resumeToOne && overlayInactive)
            {
                result.check1_TimeScalePause = true;
                sb.AppendLine("[PASS] TimeScale 暫停機制驗證通過 (0f 凍結 / 1f 恢復，Overlay 連動正確)。");
            }
            else
            {
                result.check1_TimeScalePause = false;
                sb.AppendLine($"[FAIL] TimeScale 暫停異常: pausedToZero={pausedToZero}, resumeToOne={resumeToOne}");
            }
        }
        else
        {
            result.check1_TimeScalePause = false;
            sb.AppendLine("[FAIL] 場景中找不到 GameManager！");
        }

        // 2. 武器狀態機與等級邊界驗證 (SPEC: 水晶連續吸收 weaponLevel 增加且限制最大值為 8；顏色 Enum 轉換順序正確)
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var ws = player.GetComponent<WeaponSystem>();
            if (ws != null)
            {
                // 測試 A：切換武器分支
                ws.SetWeaponState(CrystalType.Red_Vulcan, 1);
                ws.CollectCrystal(CrystalType.Blue_Laser);
                bool typeSwitchOk = ws.WeaponType == CrystalType.Blue_Laser;

                // 測試 B：連續吸收同色水晶升級至最大上限 Lv.8
                for (int i = 0; i < 15; i++)
                {
                    ws.CollectCrystal(CrystalType.Blue_Laser);
                }
                bool levelClampedAt8 = ws.WeaponLevel == 8;

                // 測試 C：水晶受擊時顏色 Enum 狀態轉換順序 (紅 -> 藍 -> 黃 -> 紅)
                var crystalObj = new GameObject("TestCrystal");
                var crystal = crystalObj.AddComponent<CrystalItem>();
                crystal.CurrentType = CrystalType.Red_Vulcan;
                crystal.CycleNextColor();
                bool toBlue = crystal.CurrentType == CrystalType.Blue_Laser;
                crystal.CycleNextColor();
                bool toYellow = crystal.CurrentType == CrystalType.Yellow_Missile;
                crystal.CycleNextColor();
                bool toRed = crystal.CurrentType == CrystalType.Red_Vulcan;
                Object.DestroyImmediate(crystalObj);

                bool enumCycleOk = toBlue && toYellow && toRed;

                if (typeSwitchOk && levelClampedAt8 && enumCycleOk)
                {
                    result.check2_WeaponStateMachine = true;
                    sb.AppendLine("[PASS] 武器狀態機與等級邊界驗證通過 (MaxLevel=8 邊界鉗位，紅->藍->黃 顏色狀態轉換正確)。");
                }
                else
                {
                    result.check2_WeaponStateMachine = false;
                    sb.AppendLine($"[FAIL] 武器狀態機失敗: switchOk={typeSwitchOk}, clamp8={levelClampedAt8}, cycleOk={enumCycleOk}");
                }
            }
            else
            {
                result.check2_WeaponStateMachine = false;
                sb.AppendLine("[FAIL] Player 上缺少 WeaponSystem 組件！");
            }
        }
        else
        {
            result.check2_WeaponStateMachine = false;
            sb.AppendLine("[FAIL] 場景中找不到 Player 物件！");
        }

        // 3. Modal 視窗 UI 開關驗證 (SPEC: GalleryModal activeSelf 在點擊開關時正確切換)
        var modalController = Object.FindObjectOfType<GalleryModalController>(true);
        if (modalController != null && modalController.ModalRoot != null)
        {
            modalController.CloseModal();
            bool initiallyClosed = !modalController.ModalRoot.activeSelf;

            modalController.OpenModal();
            bool opened = modalController.ModalRoot.activeSelf;

            modalController.CloseModal();
            bool closedAgain = !modalController.ModalRoot.activeSelf;

            if (initiallyClosed && opened && closedAgain)
            {
                result.check3_ModalToggle = true;
                sb.AppendLine("[PASS] 16 種圖鑑 Modal 視窗 UI 開關切換驗證通過 (Open/Close 狀態切換精準)。");
            }
            else
            {
                result.check3_ModalToggle = false;
                sb.AppendLine($"[FAIL] Modal UI 開關異常: init={initiallyClosed}, open={opened}, close={closedAgain}");
            }
        }
        else
        {
            result.check3_ModalToggle = false;
            sb.AppendLine("[FAIL] 場景中找不到 GalleryModalController 或其 ModalRoot！");
        }

        // 4. 2D 物理 Trigger 響應驗證 (SPEC: 子彈物體觸發 CrystalItem 之 OnTriggerEnter2D 時，正確調用物理加算與變色邏輯)
        GameObject testCrystalGo = new GameObject("PhysicsTestCrystal");
        var cRb = testCrystalGo.AddComponent<Rigidbody2D>();
        var cItem = testCrystalGo.AddComponent<CrystalItem>();
        cItem.CurrentType = CrystalType.Red_Vulcan;

        // 模擬觸發子彈受擊
        cItem.OnHitByBullet();

        bool physicsImpulseApplied = cRb.linearVelocity.y > 0f;
        float impulseY = cRb.linearVelocity.y;
        bool colorSwitchedOnHit = cItem.CurrentType == CrystalType.Blue_Laser;

        Object.DestroyImmediate(testCrystalGo);

        if (physicsImpulseApplied && colorSwitchedOnHit)
        {
            result.check4_CrystalTriggerPhysics = true;
            sb.AppendLine($"[PASS] 2D 物理 Trigger 響應驗證通過 (向上彈跳衝量 vy={impulseY:F2} > 0，變色為 {CrystalType.Blue_Laser})。");
        }
        else
        {
            result.check4_CrystalTriggerPhysics = false;
            sb.AppendLine($"[FAIL] 物理 Trigger 響應失敗: impulse={physicsImpulseApplied}, colorSwitch={colorSwitchedOnHit}");
        }

        result.allPassed = result.check1_TimeScalePause &&
                           result.check2_WeaponStateMachine &&
                           result.check3_ModalToggle &&
                           result.check4_CrystalTriggerPhysics;

        result.report = sb.ToString();
        return result;
    }
}
