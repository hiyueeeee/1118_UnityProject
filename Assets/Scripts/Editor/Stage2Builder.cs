using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Stage2Builder
{
    private const string ART_DIR = "Assets/CustomArt";
    private const string PREFAB_DIR = "Assets/Prefabs";
    private const string SCENE_PATH = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Game/Build Stage 2 Full Features")]
    public static void BuildAll()
    {
        Debug.Log("[Stage2Builder] 1. 生成專屬高質感 Sprite 素材 (含階段 2)...");
        AssetTextureGenerator.GenerateAllSprites();

        if (!AssetDatabase.IsValidFolder(PREFAB_DIR))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        Debug.Log("[Stage2Builder] 2. 建立特效與道具 Prefabs...");
        GameObject expVfx = BuildExplosionPrefab();
        GameObject crystalPrefab = BuildCrystalPrefab();
        GameObject wrenchPrefab = BuildWrenchPrefab();

        Debug.Log("[Stage2Builder] 3. 建立三大子彈 Prefabs (火神砲、電漿雷射、蜂巢飛彈)...");
        GameObject vulcanBullet = BuildVulcanBulletPrefab();
        GameObject laserBullet = BuildLaserBulletPrefab();
        GameObject missileBullet = BuildMissileBulletPrefab();
        GameObject enemyBullet = BuildEnemyBulletPrefab();

        Debug.Log("[Stage2Builder] 4. 建立敵軍 Prefabs (圓盤機、氣球浮標、護盾守衛、中Boss)...");
        GameObject solarDiscPrefab = BuildEnemyPrefab("Enemy_SolarDisc", "Enemy_SolarDisc.png", EnemyType.Standard_SolarDisc, 1, 0, null, expVfx, new Vector3(1.2f, 1.2f, 1f), enemyBullet);
        GameObject balloonBuoyPrefab = BuildEnemyPrefab("Enemy_BalloonBuoy", "Enemy_BalloonBuoy.png", EnemyType.BalloonBuoy, 2, 0, crystalPrefab, expVfx, new Vector3(1.3f, 1.3f, 1f), null);
        GameObject shieldGuardPrefab = BuildEnemyPrefab("Enemy_ShieldGuard", "Enemy_ShieldGuard.png", EnemyType.ShieldGuard, 3, 2, null, expVfx, new Vector3(1.3f, 1.3f, 1f), enemyBullet);
        GameObject midBossPrefab = BuildEnemyPrefab("Enemy_MidBoss", "Enemy_MidBoss.png", EnemyType.MidBoss, 25, 0, wrenchPrefab, expVfx, new Vector3(1.6f, 1.6f, 1f), enemyBullet);

        Debug.Log("[Stage2Builder] 5. 建立完整升級戰機 Prefab...");
        GameObject playerPrefab = BuildPlayerPrefab(vulcanBullet, laserBullet, missileBullet, expVfx);

        Debug.Log("[Stage2Builder] 6. 建置階段 2 完整場景與 Modal 圖鑑...");
        BuildScene(playerPrefab, solarDiscPrefab, balloonBuoyPrefab, shieldGuardPrefab, midBossPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Stage2Builder] ★ 階段 2 完整功能建置圓滿成功！");
    }

    private static Sprite LoadSprite(string fileName)
    {
        string path = $"{ART_DIR}/{fileName}";
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning($"[Stage2Builder] 找不到 Sprite: {path}");
        return s;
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
            if (glowTex != null) vfxMat.mainTexture = glowTex;
            vfxMat.color = new Color(1f, 0.85f, 0.25f, 1f);
            AssetDatabase.CreateAsset(vfxMat, matPath);
        }

        string path = $"{PREFAB_DIR}/ExplosionVFX.prefab";
        GameObject go = new GameObject("ExplosionVFX");
        var renderer = go.AddComponent<ParticleSystemRenderer>();
        renderer.material = vfxMat;
        renderer.sortingOrder = 30;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.20f;
        main.startSpeed = 5.0f;
        main.startSize = 0.2f;
        main.startColor = new Color(1f, 0.8f, 0.2f, 1f);
        main.loop = false;
        main.playOnAwake = true;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 15) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildCrystalPrefab()
    {
        string path = $"{PREFAB_DIR}/CrystalItem.prefab";
        GameObject go = new GameObject("CrystalItem");
        go.tag = "Crystal";

        var sr = go.AddComponent<SpriteRenderer>();
        Sprite redSp = LoadSprite("Crystal_Red.png");
        sr.sprite = redSp;
        sr.sortingOrder = 16;
        go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.38f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0.35f;
        rb.freezeRotation = true;

        var crystal = go.AddComponent<CrystalItem>();
        crystal.RedSprite = redSp;
        crystal.BlueSprite = LoadSprite("Crystal_Blue.png");
        crystal.YellowSprite = LoadSprite("Crystal_Yellow.png");
        crystal.CurrentType = CrystalType.Red_Vulcan;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildWrenchPrefab()
    {
        string path = $"{PREFAB_DIR}/ItemWrench.prefab";
        GameObject go = new GameObject("ItemWrench");
        go.tag = "Item";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("Item_Wrench.png");
        sr.sortingOrder = 16;
        go.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.35f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0.35f;
        rb.freezeRotation = true;

        go.AddComponent<ItemWrench>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildVulcanBulletPrefab()
    {
        string path = $"{PREFAB_DIR}/Bullet_Vulcan.prefab";
        GameObject go = new GameObject("Bullet_Vulcan");
        go.tag = "Bullet";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("Bullet_Vulcan.png");
        sr.sortingOrder = 22;
        go.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.35f, 0.7f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        var b = go.AddComponent<Bullet>();
        b.Speed = 15f;
        b.Damage = 1;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildLaserBulletPrefab()
    {
        string path = $"{PREFAB_DIR}/Bullet_Laser.prefab";
        GameObject go = new GameObject("Bullet_Laser");
        go.tag = "Bullet";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("Bullet_Laser.png");
        sr.sortingOrder = 22;
        go.transform.localScale = new Vector3(1.1f, 1.3f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.35f, 1.1f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        go.AddComponent<LaserBeam>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildMissileBulletPrefab()
    {
        string path = $"{PREFAB_DIR}/Bullet_Missile.prefab";
        GameObject go = new GameObject("Bullet_Missile");
        go.tag = "Bullet";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("Bullet_Missile.png");
        sr.sortingOrder = 22;
        go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.45f, 0.7f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        go.AddComponent<HomingMissile>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildEnemyBulletPrefab()
    {
        string path = $"{PREFAB_DIR}/Bullet_Enemy.prefab";
        GameObject go = new GameObject("Bullet_Enemy");
        go.tag = "EnemyBullet";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("Particle_Glow.png");
        sr.color = new Color(1f, 0.25f, 0.2f, 1f); // 亮紅發光光球
        sr.sortingOrder = 20;
        go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.25f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        go.AddComponent<EnemyBullet>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildEnemyPrefab(string prefabName, string spriteName, EnemyType type, int hp, int shield, GameObject dropItem, GameObject expVfx, Vector3 scale, GameObject enemyBullet = null)
    {
        string path = $"{PREFAB_DIR}/{prefabName}.prefab";
        GameObject go = new GameObject(prefabName);
        go.tag = "Enemy";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(spriteName);
        sr.sortingOrder = 10;
        go.transform.localScale = scale;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1f, 1f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        var enemy = go.AddComponent<EnemyBase>();
        enemy.Type = type;
        enemy.MaxHp = hp;
        enemy.Speed = type == EnemyType.MidBoss ? 1.0f : (type == EnemyType.BalloonBuoy ? 2.0f : 2.6f);
        enemy.DropItemPrefab = dropItem;
        enemy.ExplosionPrefab = expVfx;

        var bulletField = typeof(EnemyBase).GetField("enemyBulletPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (bulletField != null) bulletField.SetValue(enemy, enemyBullet);

        var shieldField = typeof(EnemyBase).GetField("maxShield", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (shieldField != null) shieldField.SetValue(enemy, shield);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildPlayerPrefab(GameObject vulcan, GameObject laser, GameObject missile, GameObject expVfx)
    {
        string path = $"{PREFAB_DIR}/Player.prefab";
        GameObject go = new GameObject("Player");
        go.tag = "Player";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("Ship_Player.png");
        sr.sortingOrder = 25;
        go.transform.localScale = new Vector3(1.25f, 1.25f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.7f, 0.85f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var pc = go.AddComponent<PlayerController>();
        pc.MoveSpeed = 9f;
        pc.MinViewport = new Vector2(0.06f, 0.06f);
        pc.MaxViewport = new Vector2(0.94f, 0.92f);

        var ws = go.AddComponent<WeaponSystem>();
        ws.VulcanBulletPrefab = vulcan;
        ws.LaserBulletPrefab = laser;
        ws.MissileBulletPrefab = missile;

        var charge = go.AddComponent<ChargeWeapon>();
        var emp = go.AddComponent<EMPBomb>();

        var pw = go.AddComponent<PlayerWeapon>();
        pw.BulletPrefab = vulcan;

        GameObject firePointGo = new GameObject("FirePoint");
        firePointGo.transform.SetParent(go.transform);
        firePointGo.transform.localPosition = new Vector3(0, 0.75f, 0);
        pw.FirePoint = firePointGo.transform;
        ws.FirePoint = firePointGo.transform;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void BuildScene(GameObject playerPrefab, GameObject solarDisc, GameObject balloonBuoy, GameObject shieldGuard, GameObject midBoss)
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

        // 1. 相機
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
        cam.rect = new Rect(0.28f, 0f, 0.72f, 1f);
        cam.backgroundColor = new Color(0.46f, 0.77f, 0.94f, 1f);

        // 2. 動態雙層背景
        GameObject bgParent = new GameObject("BackgroundGroup");
        var scroller = bgParent.AddComponent<BackgroundScroller>();
        Sprite skySprite = LoadSprite("Bg_Sky_Seamless.png");
        Sprite islandSprite = LoadSprite("Island_Windmill.png");
        Sprite cloudSprite = LoadSprite("Cloud_Puff.png");
        float bgHeight = 16f;

        GameObject skyA = new GameObject("SkyTrack_A");
        skyA.transform.SetParent(bgParent.transform);
        var srSkyA = skyA.AddComponent<SpriteRenderer>();
        srSkyA.sprite = skySprite;
        srSkyA.sortingOrder = -20;
        skyA.transform.localScale = new Vector3(3.2f, 3.2f, 1f);

        GameObject skyB = new GameObject("SkyTrack_B");
        skyB.transform.SetParent(bgParent.transform);
        var srSkyB = skyB.AddComponent<SpriteRenderer>();
        srSkyB.sprite = skySprite;
        srSkyB.sortingOrder = -20;
        skyB.transform.position = new Vector3(0, bgHeight, 0);
        skyB.transform.localScale = new Vector3(3.2f, 3.2f, 1f);

        GameObject islandGroupA = new GameObject("IslandGroup_A");
        islandGroupA.transform.SetParent(bgParent.transform);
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

        var layerField = typeof(BackgroundScroller).GetField("layers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (layerField != null)
        {
            var layers = new BackgroundScroller.ScrollLayer[]
            {
                new BackgroundScroller.ScrollLayer { layerName = "SkyTrack", partA = skyA.transform, partB = skyB.transform, scrollSpeed = 1.2f, height = bgHeight },
                new BackgroundScroller.ScrollLayer { layerName = "Islands", partA = islandGroupA.transform, partB = islandGroupB.transform, scrollSpeed = 2.2f, height = bgHeight }
            };
            layerField.SetValue(scroller, layers);
        }

        // 3. 生成玩家戰機
        GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        playerInstance.name = "Player";
        playerInstance.transform.position = new Vector3(0f, -4.2f, 0f);

        // 4. 生成敵機生成器 (隨機生成圓盤機、氣球浮標、護盾巡洋艦)
        GameObject spawnerGo = new GameObject("EnemySpawner");
        var spawner = spawnerGo.AddComponent<EnemySpawner>();
        spawner.EnemyPrefab = solarDisc; // 預設基礎
        spawner.EnemyPrefabs = new GameObject[] { solarDisc, solarDisc, balloonBuoy, shieldGuard };
        spawner.SpawnInterval = 1.3f;

        // 5. 遊戲管理器 GameManager
        GameObject gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();

        // 6. 建置完整雙欄 UI、HUD 與 16 種圖鑑 Modal
        BuildFullUI(gm, solarDisc, balloonBuoy, shieldGuard, midBoss);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildFullUI(GameManager gm, GameObject solarDisc, GameObject buoy, GameObject shield, GameObject boss)
    {
        GameObject canvasGo = new GameObject("GameCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // 確保 EventSystem 相容 New Input System
        var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            es = esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
        }

        var standalone = es.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        if (standalone != null) Object.DestroyImmediate(standalone);

        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
        {
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // --- 左側控制面板 ---
        GameObject leftPanel = CreateCard(canvasGo.transform, "LeftControlDashboard", new Vector2(0f, 0f), new Vector2(0.28f, 1f), new Color(0.12f, 0.10f, 0.22f, 0.96f));
        var lpRt = leftPanel.GetComponent<RectTransform>();
        lpRt.offsetMin = new Vector2(10, 10);
        lpRt.offsetMax = new Vector2(-6, -10);

        // 標題
        GameObject titleCard = CreateCard(leftPanel.transform, "TitleCard", new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.98f), new Color(0.18f, 0.15f, 0.32f, 0.9f));
        CreateText(titleCard.transform, "雲端奇兵：星辰脈衝\n<size=11><color=#6ee7b7>STAGE 1：碧空浮島 (3倍長征強化版)</color></size>", 16, FontStyle.Bold, new Color(0.45f, 0.85f, 1f), TextAnchor.MiddleCenter);

        // 快捷按鈕
        GameObject btnRow = new GameObject("ButtonRow");
        btnRow.transform.SetParent(leftPanel.transform, false);
        var btnRowRect = btnRow.AddComponent<RectTransform>();
        btnRowRect.anchorMin = new Vector2(0.04f, 0.79f);
        btnRowRect.anchorMax = new Vector2(0.96f, 0.85f);
        btnRowRect.offsetMin = Vector2.zero;
        btnRowRect.offsetMax = Vector2.zero;

        var btnSound = CreateButton(btnRow.transform, "BtnSound", "音效: 開啟", new Vector2(0f, 0f), new Vector2(0.31f, 1f));
        var btnPause = CreateButton(btnRow.transform, "BtnPause", "暫停 (P)", new Vector2(0.34f, 0f), new Vector2(0.65f, 1f));
        var btnGallery = CreateButton(btnRow.transform, "BtnGallery", "SVG 圖鑑\n(16)", new Vector2(0.68f, 0f), new Vector2(1f, 1f));

        btnPause.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.TogglePause(); });

        // 指南卡片
        GameObject guideCard = CreateCard(leftPanel.transform, "GuideCard", new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.77f), new Color(0.16f, 0.13f, 0.28f, 0.9f));
        string guideContent = "<b><color=#a78bfa>鍵盤操作指南</color></b>\n" +
                              "<color=#cbd5e1>移動機體 (1P)</color>    <b><color=#38bdf8>[WASD] 或 方向鍵</color></b>\n" +
                              "<color=#cbd5e1>連發射擊 / 蓄力</color>  <b><color=#fde047>[Space] / [Z] / [J]</color></b>\n" +
                              "<color=#cbd5e1>釋放蓄力重擊</color>    <b><color=#f472b6>放開射擊 或 [X] / [K]</color></b>\n" +
                              "<color=#cbd5e1>EMP 脈衝炸彈</color>    <b><color=#34d399>[Shift] / [C] / [L]</color></b>\n" +
                              "<size=10><color=#94a3b8>雙人模式：1P 用 WASD+JKL，2P 用 方向鍵+ZXC</color></size>";
        CreateText(guideCard.transform, guideContent, 11, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(10, 8));

        // 水晶進化卡片
        GameObject crystalCard = CreateCard(leftPanel.transform, "CrystalCard", new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.52f), new Color(0.16f, 0.13f, 0.28f, 0.9f));
        string crystalContent = "<b><color=#fbbf24>彈跳水晶進化系統 (Lv.1~Lv.8 MAX)</color></b>\n" +
                                "<size=10><color=#e2e8f0>擊破氣球浮標掉落核心水晶！射擊水晶可彈跳並變色：</color></size>\n" +
                                "  <color=#f87171>● 紅色：火神連射砲</color> (1~8路扇形散彈)\n" +
                                "  <color=#60a5fa>● 藍色：電漿聚焦雷射</color> (1~8道貫穿直擊)\n" +
                                "  <color=#facc15>● 黃色：蜂巢追蹤飛彈</color> (1~8枚自動尋標)";
        CreateText(crystalCard.transform, crystalContent, 10, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(10, 6));

        // 敵軍情報卡片
        GameObject enemyCard = CreateCard(leftPanel.transform, "EnemyCard", new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.23f), new Color(0.16f, 0.13f, 0.28f, 0.9f));
        string enemyContent = "<b><color=#f43f5e>第一關敵軍情報 (12種敵機)</color></b>\n" +
                              "<size=10><color=#cbd5e1>• <b>能量護盾</b>：受擊時無敵並震開圓周彈幕。\n" +
                              "• <b>重盾守衛&中Boss</b>：切換藍色雷射或蓄力破甲！擊毀中Boss可拾取維修扳手 (+35 HP)。</color></size>";
        CreateText(enemyCard.transform, enemyContent, 10, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(10, 6));

        // --- 右側頂部 HUD ---
        GameObject topHud = CreateCard(canvasGo.transform, "TopHUD", new Vector2(0.28f, 0.89f), new Vector2(1f, 1f), new Color(0.10f, 0.09f, 0.20f, 0.95f));
        var hudRt = topHud.GetComponent<RectTransform>();
        hudRt.offsetMin = new Vector2(6, 6);
        hudRt.offsetMax = new Vector2(-10, -6);

        string initialHud = "護盾  <color=#38bdf8>[==========] 100%</color>    裝甲  <color=#4ade80>[==========] 100%</color>      <color=#fde047><size=18><b>000000</b></size></color>\n" +
                            "蓄力  <color=#f97316>[          ] 0%</color>     航程  <color=#a78bfa>[          ] 0%</color>      <color=#93c5fd>火神連射砲 Lv.1 | EMP: 3</color>";
        var hudText = CreateText(topHud.transform, initialHud, 12, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(16, 0));
        var hudMgr = topHud.AddComponent<HUDManager>();
        var hudTextField = typeof(HUDManager).GetField("hudDisplayText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (hudTextField != null) hudTextField.SetValue(hudMgr, hudText);

        // --- 暫停 Overlay ---
        GameObject pauseOverlay = CreateCard(canvasGo.transform, "PauseOverlay", new Vector2(0.28f, 0.4f), new Vector2(1f, 0.6f), new Color(0.05f, 0.05f, 0.1f, 0.85f));
        CreateText(pauseOverlay.transform, "<size=24><b><color=#fbbf24>⏸ 遊戲已暫停</color></b></size>\n<size=14><color=#cbd5e1>按下 [P] 鍵或點擊上方「暫停 (P)」按鈕繼續作戰</color></size>", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        pauseOverlay.SetActive(false);
        gm.PauseOverlay = pauseOverlay;

        // --- 16 種圖鑑 Modal 視窗 ---
        BuildGalleryModal(canvasGo.transform, btnGallery);
    }

    private static void BuildGalleryModal(Transform canvasTransform, Button openBtn)
    {
        GameObject modalRoot = CreateCard(canvasTransform, "GalleryModal", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f), new Color(0.09f, 0.07f, 0.18f, 0.98f));
        var controller = modalRoot.AddComponent<GalleryModalController>();

        // 頂部標題與關閉按鈕
        GameObject header = CreateCard(modalRoot.transform, "ModalHeader", new Vector2(0f, 0.9f), new Vector2(1f, 1f), new Color(0.15f, 0.12f, 0.28f, 1f));
        CreateText(header.transform, "★ 單位與戰備圖鑑 (全 16 種單位)", 18, FontStyle.Bold, new Color(0.4f, 0.85f, 1f), TextAnchor.MiddleCenter);

        var closeBtn = CreateButton(header.transform, "CloseBtn", "✕ 關閉圖鑑", new Vector2(0.85f, 0.15f), new Vector2(0.98f, 0.85f));

        // 圖鑑 16 格單位 Grid 展示卡片
        GameObject grid = new GameObject("UnitGrid");
        grid.transform.SetParent(modalRoot.transform, false);
        var gridRt = grid.AddComponent<RectTransform>();
        gridRt.anchorMin = new Vector2(0.03f, 0.04f);
        gridRt.anchorMax = new Vector2(0.97f, 0.88f);
        gridRt.offsetMin = Vector2.zero;
        gridRt.offsetMax = Vector2.zero;

        var glg = grid.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(130, 95);
        glg.spacing = new Vector2(12, 10);
        glg.childAlignment = TextAnchor.UpperCenter;

        string[] units = new string[]
        {
            "星辰飛燕號 (1P)", "星辰飛燕號 (2P)", "紫晶太陽圓盤機", "空中氣球浮標",
            "鋼翼螺旋槳機", "發條飛蟲自走機", "齒輪旋刃攔截機", "熱氣球轟炸機",
            "星芒後鏡浮游砲", "雙頭蒸汽重砲艇", "重盾守衛", "護盾巡洋艦",
            "Mid-Boss 巨型戰艦", "核心水晶 (紅)", "核心水晶 (藍/黃)", "維修扳手 (+35HP)"
        };

        for (int i = 0; i < units.Length; i++)
        {
            GameObject card = CreateCard(grid.transform, $"Card_{i}", Vector2.zero, Vector2.one, new Color(0.18f, 0.15f, 0.32f, 0.9f));
            CreateText(card.transform, $"<color=#facc15>#{i + 1:D2}</color>\n<b>{units[i]}</b>", 11, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
        }

        // 綁定 Controller 欄位
        var mRootField = typeof(GalleryModalController).GetField("modalRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var openField = typeof(GalleryModalController).GetField("openButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var closeField = typeof(GalleryModalController).GetField("closeButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (mRootField != null) mRootField.SetValue(controller, modalRoot);
        if (openField != null) openField.SetValue(controller, openBtn);
        if (closeField != null) closeField.SetValue(controller, closeBtn);

        openBtn.onClick.AddListener(controller.OpenModal);
        closeBtn.onClick.AddListener(controller.CloseModal);

        modalRoot.SetActive(false);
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

    private static Button CreateButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax)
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
        var btn = btnGo.AddComponent<Button>();

        var txt = CreateText(btnGo.transform, label, 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        txt.raycastTarget = false;
        return btn;
    }
}
