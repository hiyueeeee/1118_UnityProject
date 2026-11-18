using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Stage1Builder
{
    private const string ART_DIR = "Assets/CustomArt";
    private const string PREFAB_DIR = "Assets/Prefabs";
    private const string SCENE_PATH = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Game/Build Stage 1 Assets and Scene")]
    public static void BuildAll()
    {
        Debug.Log("[Stage1Builder] 1. 生成專屬高質感 Sprite 素材...");
        AssetTextureGenerator.GenerateAllSprites();

        Debug.Log("[Stage1Builder] 2. 建立 Prefabs (Player, Bullet, Enemy, Explosion)...");
        if (!AssetDatabase.IsValidFolder(PREFAB_DIR))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        GameObject explosionPrefab = BuildExplosionPrefab();
        GameObject bulletPrefab = BuildBulletPrefab();
        GameObject enemyPrefab = BuildEnemyPrefab(explosionPrefab);
        GameObject playerPrefab = BuildPlayerPrefab(bulletPrefab);

        Debug.Log("[Stage1Builder] 3. 建置遊戲場景 (對齊附圖 2 版面與雙欄架構)...");
        BuildScene(playerPrefab, enemyPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Stage1Builder] ★ 階段 1 建置圓滿完成！");
    }

    private static Sprite LoadCustomSprite(string fileName)
    {
        string path = $"{ART_DIR}/{fileName}";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning($"[Stage1Builder] 無法載入 Sprite: {path}");
        }
        return sprite;
    }

    private static GameObject BuildBulletPrefab()
    {
        string path = $"{PREFAB_DIR}/Bullet.prefab";
        GameObject go = new GameObject("Bullet");
        go.tag = "Bullet";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadCustomSprite("Bullet_Vulcan.png");
        sr.sortingOrder = 15;
        go.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.35f, 0.7f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        var bullet = go.AddComponent<Bullet>();
        bullet.Speed = 15f;
        bullet.Damage = 1;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildExplosionPrefab()
    {
        string matPath = $"{ART_DIR}/M_Explosion_Particle.mat";
        Material vfxMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (vfxMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            vfxMat = new Material(shader);
            var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ART_DIR}/Particle_Glow.png");
            if (glowTex != null)
            {
                vfxMat.mainTexture = glowTex;
            }
            vfxMat.color = new Color(1f, 0.85f, 0.25f, 1f);
            AssetDatabase.CreateAsset(vfxMat, matPath);
        }

        string path = $"{PREFAB_DIR}/ExplosionVFX.prefab";
        GameObject go = new GameObject("ExplosionVFX");

        var renderer = go.AddComponent<ParticleSystemRenderer>();
        renderer.material = vfxMat;
        renderer.sortingOrder = 25;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.20f; // 0.2 秒短促爆炸
        main.startSpeed = 5f;
        main.startSize = 0.22f;
        main.startColor = new Color(1f, 0.75f, 0.2f, 1f);
        main.loop = false;
        main.playOnAwake = true;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 15) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildEnemyPrefab(GameObject explosionPrefab)
    {
        string path = $"{PREFAB_DIR}/Enemy.prefab";
        GameObject go = new GameObject("Enemy");
        go.tag = "Enemy";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadCustomSprite("Enemy_SolarDisc.png");
        sr.sortingOrder = 8;
        go.transform.localScale = new Vector3(1.2f, 1.2f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.9f, 0.9f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        var enemy = go.AddComponent<EnemyBase>();
        enemy.Speed = 3f;
        enemy.MaxHp = 1;
        enemy.ExplosionPrefab = explosionPrefab;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildPlayerPrefab(GameObject bulletPrefab)
    {
        string path = $"{PREFAB_DIR}/Player.prefab";
        GameObject go = new GameObject("Player");

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadCustomSprite("Ship_Player.png");
        sr.sortingOrder = 20;
        go.transform.localScale = new Vector3(1.25f, 1.25f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.7f, 0.85f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var controller = go.AddComponent<PlayerController>();
        controller.MoveSpeed = 9f;
        controller.MinViewport = new Vector2(0.06f, 0.06f);
        controller.MaxViewport = new Vector2(0.94f, 0.92f);

        var weapon = go.AddComponent<PlayerWeapon>();
        weapon.BulletPrefab = bulletPrefab;

        GameObject firePointGo = new GameObject("FirePoint");
        firePointGo.transform.SetParent(go.transform);
        firePointGo.transform.localPosition = new Vector3(0, 0.75f, 0);
        weapon.FirePoint = firePointGo.transform;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void BuildScene(GameObject playerPrefab, GameObject enemyPrefab)
    {
        var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

        var rootObjects = scene.GetRootGameObjects();
        foreach (var obj in rootObjects)
        {
            if (obj.name != "Main Camera" && obj.name != "Global Light 2D")
            {
                Object.DestroyImmediate(obj);
            }
        }

        // 1. 設定相機：Viewport 鎖定在右側遊戲區域 (X: 0.28 ~ 1.0, Y: 0 ~ 1.0)
        var camGo = GameObject.Find("Main Camera");
        if (camGo == null)
        {
            camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
        }
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        // 設定相機渲染範圍為右側 72% 畫面
        cam.rect = new Rect(0.28f, 0f, 0.72f, 1f);
        cam.backgroundColor = new Color(0.46f, 0.77f, 0.94f, 1f); // 亮麗碧空藍

        // 2. 建立動態背景
        GameObject bgParent = new GameObject("BackgroundGroup");
        var scroller = bgParent.AddComponent<BackgroundScroller>();

        Sprite skySprite = LoadCustomSprite("Bg_Sky_Seamless.png");
        Sprite islandSprite = LoadCustomSprite("Island_Windmill.png");
        Sprite cloudSprite = LoadCustomSprite("Cloud_Puff.png");

        // 遠景：無縫光束天空航道 (雙圖循環)
        float bgHeight = 16f;
        GameObject skyA = new GameObject("SkyTrack_A");
        skyA.transform.SetParent(bgParent.transform);
        var srSkyA = skyA.AddComponent<SpriteRenderer>();
        srSkyA.sprite = skySprite;
        srSkyA.sortingOrder = -20;
        skyA.transform.position = new Vector3(0, 0, 0);
        skyA.transform.localScale = new Vector3(3.2f, 3.2f, 1f);

        GameObject skyB = new GameObject("SkyTrack_B");
        skyB.transform.SetParent(bgParent.transform);
        var srSkyB = skyB.AddComponent<SpriteRenderer>();
        srSkyB.sprite = skySprite;
        srSkyB.sortingOrder = -20;
        skyB.transform.position = new Vector3(0, bgHeight, 0);
        skyB.transform.localScale = new Vector3(3.2f, 3.2f, 1f);

        // 中景：風車碧空浮島 (雙圖循環)
        GameObject islandGroupA = new GameObject("IslandGroup_A");
        islandGroupA.transform.SetParent(bgParent.transform);
        islandGroupA.transform.position = new Vector3(0, 0, 0);

        GameObject is1 = new GameObject("Island_1");
        is1.transform.SetParent(islandGroupA.transform);
        var srIs1 = is1.AddComponent<SpriteRenderer>();
        srIs1.sprite = islandSprite;
        srIs1.sortingOrder = -10;
        is1.transform.localPosition = new Vector3(0f, 2f, 0);
        is1.transform.localScale = new Vector3(1.4f, 1.4f, 1f);

        GameObject islandGroupB = new GameObject("IslandGroup_B");
        islandGroupB.transform.SetParent(bgParent.transform);
        islandGroupB.transform.position = new Vector3(0, bgHeight, 0);

        GameObject is2 = new GameObject("Island_2");
        is2.transform.SetParent(islandGroupB.transform);
        var srIs2 = is2.AddComponent<SpriteRenderer>();
        srIs2.sprite = islandSprite;
        srIs2.sortingOrder = -10;
        is2.transform.localPosition = new Vector3(0f, 3f, 0);
        is2.transform.localScale = new Vector3(1.4f, 1.4f, 1f);

        // 前景：漂浮白雲
        GameObject cloudGroupA = new GameObject("CloudGroup_A");
        cloudGroupA.transform.SetParent(bgParent.transform);
        cloudGroupA.transform.position = new Vector3(0, 0, 0);

        GameObject cl1 = new GameObject("Cloud_L");
        cl1.transform.SetParent(cloudGroupA.transform);
        var srCl1 = cl1.AddComponent<SpriteRenderer>();
        srCl1.sprite = cloudSprite;
        srCl1.sortingOrder = -5;
        cl1.transform.localPosition = new Vector3(-2.8f, -2f, 0);
        cl1.transform.localScale = new Vector3(1.8f, 1.8f, 1f);

        GameObject cl2 = new GameObject("Cloud_R");
        cl2.transform.SetParent(cloudGroupA.transform);
        var srCl2 = cl2.AddComponent<SpriteRenderer>();
        srCl2.sprite = cloudSprite;
        srCl2.sortingOrder = -5;
        cl2.transform.localPosition = new Vector3(2.5f, 4.5f, 0);
        cl2.transform.localScale = new Vector3(1.6f, 1.6f, 1f);

        GameObject cloudGroupB = new GameObject("CloudGroup_B");
        cloudGroupB.transform.SetParent(bgParent.transform);
        cloudGroupB.transform.position = new Vector3(0, bgHeight, 0);

        GameObject cl3 = new GameObject("Cloud_L2");
        cl3.transform.SetParent(cloudGroupB.transform);
        var srCl3 = cl3.AddComponent<SpriteRenderer>();
        srCl3.sprite = cloudSprite;
        srCl3.sortingOrder = -5;
        cl3.transform.localPosition = new Vector3(2.6f, 1f, 0);
        cl3.transform.localScale = new Vector3(1.7f, 1.7f, 1f);

        // 設定 BackgroundScroller layers
        var layerField = typeof(BackgroundScroller).GetField("layers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (layerField != null)
        {
            var layers = new BackgroundScroller.ScrollLayer[]
            {
                new BackgroundScroller.ScrollLayer { layerName = "SkyTrack", partA = skyA.transform, partB = skyB.transform, scrollSpeed = 1.2f, height = bgHeight },
                new BackgroundScroller.ScrollLayer { layerName = "Islands", partA = islandGroupA.transform, partB = islandGroupB.transform, scrollSpeed = 2.2f, height = bgHeight },
                new BackgroundScroller.ScrollLayer { layerName = "Clouds", partA = cloudGroupA.transform, partB = cloudGroupB.transform, scrollSpeed = 3.2f, height = bgHeight }
            };
            layerField.SetValue(scroller, layers);
        }

        // 3. 生成玩家戰機實例 (位於遊戲相機正中央下方)
        GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        playerInstance.name = "Player";
        playerInstance.transform.position = new Vector3(0f, -4.2f, 0f);

        // 4. 生成敵機生成器 (在遊戲相機頂部生成，ViewPort X: 0.15 ~ 0.85 剛好都在遊戲畫面內！)
        GameObject spawnerGo = new GameObject("EnemySpawner");
        var spawner = spawnerGo.AddComponent<EnemySpawner>();
        spawner.EnemyPrefab = enemyPrefab;
        spawner.SpawnInterval = 1.2f;

        // 5. 建立完美對齊附圖 2 的雙欄響應式 UI
        BuildDualColumnUI();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildDualColumnUI()
    {
        GameObject canvasGo = new GameObject("GameCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // ------------------ 左側控制面板 (佔寬度 28%) ------------------
        GameObject leftPanel = new GameObject("LeftControlDashboard");
        leftPanel.transform.SetParent(canvasGo.transform, false);
        var leftRect = leftPanel.AddComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0f, 0f);
        leftRect.anchorMax = new Vector2(0.28f, 1f);
        leftRect.offsetMin = new Vector2(10, 10);
        leftRect.offsetMax = new Vector2(-6, -10);

        var leftImg = leftPanel.AddComponent<Image>();
        // 深紫色科技質感卡片底色 (同附圖 2)
        leftImg.color = new Color(0.12f, 0.10f, 0.22f, 0.96f);

        // 1. 主標題區
        GameObject titleCard = CreateCard(leftPanel.transform, "TitleCard", new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.98f), new Color(0.18f, 0.15f, 0.32f, 0.9f));
        CreateText(titleCard.transform, "雲端奇兵：星辰脈衝\n<size=11><color=#6ee7b7>STAGE 1：碧空浮島 (3倍長征強化版)</color></size>", 16, FontStyle.Bold, new Color(0.45f, 0.85f, 1f), TextAnchor.MiddleCenter);

        // 2. 快捷按鈕區 (音效、暫停、圖鑑)
        GameObject btnRow = new GameObject("ButtonRow");
        btnRow.transform.SetParent(leftPanel.transform, false);
        var btnRowRect = btnRow.AddComponent<RectTransform>();
        btnRowRect.anchorMin = new Vector2(0.04f, 0.79f);
        btnRowRect.anchorMax = new Vector2(0.96f, 0.85f);
        btnRowRect.offsetMin = Vector2.zero;
        btnRowRect.offsetMax = Vector2.zero;

        CreateMiniButton(btnRow.transform, "BtnSound", "音效: 開啟", new Vector2(0f, 0f), new Vector2(0.31f, 1f));
        CreateMiniButton(btnRow.transform, "BtnPause", "暫停 (P)", new Vector2(0.34f, 0f), new Vector2(0.65f, 1f));
        CreateMiniButton(btnRow.transform, "BtnGallery", "SVG 圖鑑\n(16)", new Vector2(0.68f, 0f), new Vector2(1f, 1f));

        // 3. 鍵盤操作指南卡片
        GameObject guideCard = CreateCard(leftPanel.transform, "GuideCard", new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.77f), new Color(0.16f, 0.13f, 0.28f, 0.9f));
        string guideContent = "<b><color=#a78bfa>鍵盤操作指南</color></b>\n" +
                              "<color=#cbd5e1>移動機體 (1P)</color>    <b><color=#38bdf8>[WASD] 或 方向鍵</color></b>\n" +
                              "<color=#cbd5e1>連發射擊 / 蓄力</color>  <b><color=#fde047>[Space] / [Z] / [J]</color></b>\n" +
                              "<color=#cbd5e1>釋放蓄力重擊</color>    <b><color=#f472b6>放開射擊 或 [X] / [K]</color></b>\n" +
                              "<color=#cbd5e1>EMP 脈衝炸彈</color>    <b><color=#34d399>[Shift] / [C] / [L]</color></b>\n" +
                              "<size=10><color=#94a3b8>雙人模式：1P 用 WASD+JKL，2P 用 方向鍵+ZXC</color></size>";
        CreateText(guideCard.transform, guideContent, 11, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(10, 8));

        // 4. 水晶進化說明卡片 (同附圖 2)
        GameObject crystalCard = CreateCard(leftPanel.transform, "CrystalCard", new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.52f), new Color(0.16f, 0.13f, 0.28f, 0.9f));
        string crystalContent = "<b><color=#fbbf24>彈跳水晶進化系統 (Lv.1~Lv.8 MAX)</color></b>\n" +
                                "<size=10><color=#e2e8f0>擊破氣球浮標掉落核心水晶！射擊水晶可彈跳並變色：</color></size>\n" +
                                "  <color=#f87171>● 紅色：火神連射砲</color> (1~8路扇形散彈)\n" +
                                "  <color=#60a5fa>● 藍色：電漿聚焦雷射</color> (1~8道貫穿直擊)\n" +
                                "  <color=#facc15>● 黃色：蜂巢追蹤飛彈</color> (1~8枚自動尋標)";
        CreateText(crystalCard.transform, crystalContent, 10, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(10, 6));

        // 5. 敵軍情報卡片 (同附圖 2)
        GameObject enemyCard = CreateCard(leftPanel.transform, "EnemyCard", new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.23f), new Color(0.16f, 0.13f, 0.28f, 0.9f));
        string enemyContent = "<b><color=#f43f5e>第一關敵軍情報 (12種敵機)</color></b>\n" +
                              "<size=10><color=#cbd5e1>• <b>能量護盾</b>：受擊時無敵並震開圓周彈幕。\n" +
                              "• <b>重盾守衛&中Boss</b>：切換藍色雷射或蓄力破甲！擊毀中Boss可拾取維修扳手 (+35 HP)。</color></size>";
        CreateText(enemyCard.transform, enemyContent, 10, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(10, 6));

        // ------------------ 右側頂部 HUD (佔寬度 28% ~ 100%) ------------------
        GameObject topHud = new GameObject("TopHUD");
        topHud.transform.SetParent(canvasGo.transform, false);
        var hudRect = topHud.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0.28f, 0.89f);
        hudRect.anchorMax = new Vector2(1f, 1f);
        hudRect.offsetMin = new Vector2(6, 6);
        hudRect.offsetMax = new Vector2(-10, -6);

        var hudImg = topHud.AddComponent<Image>();
        hudImg.color = new Color(0.10f, 0.09f, 0.20f, 0.95f); // 頂欄深藍紫底色

        // HUD 內容文字：護盾、裝甲、蓄力、航程、分數、武器狀態 (完全對齊附圖 2)
        GameObject hudTextGo = new GameObject("HUDText");
        hudTextGo.transform.SetParent(topHud.transform, false);
        var hudTextRect = hudTextGo.AddComponent<RectTransform>();
        hudTextRect.anchorMin = Vector2.zero;
        hudTextRect.anchorMax = Vector2.one;
        hudTextRect.offsetMin = new Vector2(16, 0);
        hudTextRect.offsetMax = new Vector2(-16, 0);

        var hudText = hudTextGo.AddComponent<Text>();
        hudText.text = "護盾  <color=#38bdf8>[========  ] 100%</color>    裝甲  <color=#4ade80>[==========] 100%</color>      <color=#fde047><size=20><b>067560</b></size></color>\n" +
                       "蓄力  <color=#f97316>[==        ] 20%</color>     航程  <color=#a78bfa>[======    ] 60%</color>      <color=#93c5fd>火神連射砲 Lv.1 | EMP: 3</color>";
        hudText.fontSize = 12;
        hudText.font = defaultFont;
        hudText.alignment = TextAnchor.MiddleLeft;
        hudText.color = Color.white;
    }

    private static GameObject CreateCard(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color bgColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.AddComponent<Image>();
        img.color = bgColor;
        return go;
    }

    private static Text CreateText(Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment, Vector2 padding = default)
    {
        GameObject txtGo = new GameObject("Text");
        txtGo.transform.SetParent(parent, false);
        var rt = txtGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = padding != default ? padding : new Vector2(8, 6);
        rt.offsetMax = padding != default ? -padding : new Vector2(-8, -6);

        var txt = txtGo.AddComponent<Text>();
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.color = color;
        txt.alignment = alignment;
        txt.supportRichText = true;
        return txt;
    }

    private static void CreateMiniButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject btnGo = new GameObject(name);
        btnGo.transform.SetParent(parent, false);
        var rt = btnGo.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = btnGo.AddComponent<Image>();
        img.color = new Color(0.22f, 0.20f, 0.42f, 1f);
        btnGo.AddComponent<Button>();

        CreateText(btnGo.transform, label, 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
    }
}
