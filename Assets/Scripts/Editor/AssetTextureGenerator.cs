using System.IO;
using UnityEditor;
using UnityEngine;

public static class AssetTextureGenerator
{
    private const string ASSET_DIR = "Assets/CustomArt";

    [MenuItem("Game/Generate High Quality Game Sprites")]
    public static void GenerateAllSprites()
    {
        if (!Directory.Exists(ASSET_DIR))
        {
            Directory.CreateDirectory(ASSET_DIR);
        }

        CreatePlayerSprite();
        CreateEnemySprite();
        CreateBulletSprite();
        CreateSkyBackgroundSprite();
        CreateFloatingIslandSprite();
        CreateCloudSprite();
        CreateParticleGlowSprite();

        // 階段 2 新增素材
        CreateCrystalSprites();
        CreateLaserAndMissileSprites();
        CreateItemWrenchSprite();
        CreateStage2EnemySprites();
        CreatePlayer2PSprite();
        CreateAll16UnitIcons();

        AssetDatabase.Refresh();

        // 設定 Sprite 格式
        SetTextureAsSprite($"{ASSET_DIR}/Ship_Player.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Ship_Player_2P.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Enemy_SolarDisc.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Enemy_BalloonBuoy.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Enemy_ShieldGuard.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Enemy_MidBoss.png", 96);
        SetTextureAsSprite($"{ASSET_DIR}/Bullet_Vulcan.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Bullet_Laser.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Bullet_Missile.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Crystal_Red.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Crystal_Blue.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Crystal_Yellow.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Item_Wrench.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Bg_Sky_Seamless.png", 64, TextureWrapMode.Repeat);
        SetTextureAsSprite($"{ASSET_DIR}/Island_Windmill.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Cloud_Puff.png", 128);
        SetTextureAsSprite($"{ASSET_DIR}/Particle_Glow.png", 128);

        AssetDatabase.SaveAssets();
        Debug.Log("[AssetTextureGenerator] 所有專屬精美 Sprite 素材生成完畢！");
    }

    private static void SetTextureAsSprite(string path, int ppu, TextureWrapMode wrapMode = TextureWrapMode.Clamp)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = wrapMode;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    // 1. 玩家戰機：星辰飛燕號 (可愛流線型小火箭機身、駕駛艙、雙翼與尾翼)
    private static void CreatePlayerSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, clear);
            }
        }

        Vector2 center = new Vector2(size / 2f, size / 2f - 4f);

        // 機翼 (紅色/暗紅色雙翼)
        for (int y = 20; y <= 75; y++)
        {
            float span = Mathf.Lerp(52f, 15f, (y - 20f) / 55f);
            for (int x = (int)(center.x - span); x <= (int)(center.x + span); x++)
            {
                float distEdge = Mathf.Abs(x - center.x);
                if (distEdge > 14f)
                {
                    Color wingColor = (distEdge > span - 3f || y <= 23) 
                        ? new Color(0.25f, 0.1f, 0.15f, 1f) // 描邊
                        : new Color(0.92f, 0.32f, 0.38f, 1f); // 亮紅
                    tex.SetPixel(x, y, wingColor);
                }
            }
        }

        // 主機身 (白色圓潤火箭機身)
        for (int y = 20; y <= 112; y++)
        {
            float w;
            if (y < 45) w = 22f;
            else if (y < 95) w = Mathf.Lerp(22f, 16f, (y - 45f) / 50f);
            else w = Mathf.Lerp(16f, 2f, (y - 95f) / 17f);

            for (int x = (int)(center.x - w); x <= (int)(center.x + w); x++)
            {
                float distFromCenter = Mathf.Abs(x - center.x);
                if (distFromCenter > w - 2.5f || y <= 22 || y >= 110)
                {
                    tex.SetPixel(x, y, new Color(0.18f, 0.22f, 0.32f, 1f)); // 深色外框
                }
                else
                {
                    // 高光與漸層白
                    float shade = Mathf.Clamp01(1f - (distFromCenter / w) * 0.35f);
                    tex.SetPixel(x, y, new Color(shade * 0.95f, shade * 0.96f, shade * 1f, 1f));
                }
            }
        }

        // 圓形藍色駕駛艙罩
        Vector2 cockpitCenter = new Vector2(center.x, 70f);
        float cockpitRadius = 13f;
        for (int y = (int)(cockpitCenter.y - cockpitRadius); y <= (int)(cockpitCenter.y + cockpitRadius); y++)
        {
            for (int x = (int)(cockpitCenter.x - cockpitRadius); x <= (int)(cockpitCenter.x + cockpitRadius); x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), cockpitCenter);
                if (d <= cockpitRadius)
                {
                    if (d > cockpitRadius - 2f)
                    {
                        tex.SetPixel(x, y, new Color(0.1f, 0.25f, 0.45f, 1f));
                    }
                    else
                    {
                        // 亮藍漸層與反光
                        float gl = (x < cockpitCenter.x - 2f && y > cockpitCenter.y + 2f) ? 0.35f : 0f;
                        tex.SetPixel(x, y, new Color(0.2f + gl, 0.72f + gl, 0.95f, 1f));
                    }
                }
            }
        }

        // 尾翼/噴射口
        for (int y = 8; y < 20; y++)
        {
            for (int x = (int)(center.x - 12); x <= (int)(center.x + 12); x++)
            {
                if (Mathf.Abs(x - center.x) <= 10)
                {
                    tex.SetPixel(x, y, new Color(0.3f, 0.35f, 0.45f, 1f));
                }
            }
        }

        // 尾焰特效光 (微黃橙光)
        for (int y = 0; y < 14; y++)
        {
            float fw = Mathf.Lerp(8f, 1f, y / 14f);
            for (int x = (int)(center.x - fw); x <= (int)(center.x + fw); x++)
            {
                float alpha = (1f - (y / 14f));
                tex.SetPixel(x, y, new Color(1f, 0.65f, 0.1f, alpha * 0.9f));
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Ship_Player.png", tex.EncodeToPNG());
    }

    // 2. 紫晶太陽圓盤機 (金色邊框、紫紅主體、中央紫晶能量寶石)
    private static void CreateEnemySprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        Vector2 center = new Vector2(size / 2f, size / 2f);

        // 左右小翼
        for (int y = 35; y <= 95; y++)
        {
            for (int x = 10; x <= size - 10; x++)
            {
                float dx = Mathf.Abs(x - center.x);
                float dy = Mathf.Abs(y - center.y);
                if (dx <= 52 && dy <= 22)
                {
                    tex.SetPixel(x, y, new Color(0.9f, 0.65f, 0.2f, 1f)); // 金色裝甲
                }
            }
        }

        // 主圓盤外圈 (金色)
        float outerR = 40f;
        float innerR = 30f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                if (d <= outerR && d >= innerR)
                {
                    tex.SetPixel(x, y, new Color(0.95f, 0.72f, 0.22f, 1f)); // 金黃色外圈
                }
                else if (d < innerR)
                {
                    tex.SetPixel(x, y, new Color(0.65f, 0.2f, 0.35f, 1f)); // 紫紅主艙
                }
                // 外黑邊
                if (Mathf.Abs(d - outerR) < 1.5f || (d < outerR + 2f && Mathf.Abs(d - outerR) < 2f))
                {
                    tex.SetPixel(x, y, new Color(0.2f, 0.15f, 0.1f, 1f));
                }
            }
        }

        // 中央發光水晶寶石
        float gemR = 14f;
        for (int y = (int)(center.y - gemR); y <= (int)(center.y + gemR); y++)
        {
            for (int x = (int)(center.x - gemR); x <= (int)(center.x + gemR); x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                if (d <= gemR)
                {
                    if (d > gemR - 2f)
                    {
                        tex.SetPixel(x, y, new Color(0.3f, 0.05f, 0.1f, 1f));
                    }
                    else
                    {
                        // 亮粉紅晶瑩光芒
                        float gl = (x < center.x - 1f && y > center.y + 1f) ? 0.3f : 0f;
                        tex.SetPixel(x, y, new Color(1f, 0.2f + gl, 0.4f + gl, 1f));
                    }
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Enemy_SolarDisc.png", tex.EncodeToPNG());
    }

    // 3. 火神砲發光子彈 (明亮電漿發光光彈)
    private static void CreateBulletSprite()
    {
        int w = 32;
        int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, clear);

        Vector2 center = new Vector2(w / 2f, h * 0.6f);

        for (int y = 8; y < h - 8; y++)
        {
            for (int x = 4; x < w - 4; x++)
            {
                float dx = (x - center.x) / 9f;
                float dy = (y - center.y) / 20f;
                float d = dx * dx + dy * dy;
                if (d <= 1f)
                {
                    float factor = 1f - Mathf.Sqrt(d);
                    Color c = Color.Lerp(new Color(0.2f, 0.7f, 1f, 0.9f), new Color(1f, 1f, 1f, 1f), factor);
                    tex.SetPixel(x, y, c);
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Bullet_Vulcan.png", tex.EncodeToPNG());
    }

    // 4. 清澈天空底圖與中央微光光道 (Seamless Sky Background)
    private static void CreateSkyBackgroundSprite()
    {
        int w = 512;
        int h = 512;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

        Color baseSky = new Color(0.46f, 0.77f, 0.94f, 1f); // 亮麗碧空藍 (同附圖2)
        Color beamColor = new Color(0.68f, 0.88f, 0.98f, 1f); // 中央航道微光

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float distFromCenter = Mathf.Abs(x - w / 2f);
                float beamWidth = w * 0.26f;

                Color c = baseSky;
                if (distFromCenter < beamWidth)
                {
                    float t = 1f - (distFromCenter / beamWidth);
                    c = Color.Lerp(baseSky, beamColor, t * 0.55f);
                }

                // 兩側航道細微光束邊線
                if (Mathf.Abs(distFromCenter - beamWidth) < 3f)
                {
                    c = Color.Lerp(c, Color.white, 0.35f);
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Bg_Sky_Seamless.png", tex.EncodeToPNG());
    }

    // 5. 碧空風車浮島 (Floating Island with Windmill)
    private static void CreateFloatingIslandSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        Vector2 center = new Vector2(size / 2f, 40f);

        // 浮島底部岩石 (棕褐色倒錐形)
        for (int y = 15; y <= 45; y++)
        {
            float w = Mathf.Lerp(8f, 48f, (y - 15f) / 30f);
            for (int x = (int)(center.x - w); x <= (int)(center.x + w); x++)
            {
                Color rock = (Mathf.Abs(x - center.x) > w - 2.5f || y <= 17)
                    ? new Color(0.3f, 0.18f, 0.12f, 1f) // 描邊
                    : new Color(0.72f, 0.48f, 0.32f, 1f); // 岩石土黃
                tex.SetPixel(x, y, rock);
            }
        }

        // 浮島草地頂層 (嫩綠色橢圓)
        for (int y = 38; y <= 56; y++)
        {
            for (int x = 12; x <= size - 12; x++)
            {
                float dx = (x - center.x) / 50f;
                float dy = (y - 47f) / 9f;
                if (dx * dx + dy * dy <= 1f)
                {
                    Color grass = (dx * dx + dy * dy > 0.82f)
                        ? new Color(0.2f, 0.35f, 0.1f, 1f) // 邊界
                        : new Color(0.55f, 0.82f, 0.32f, 1f); // 翠綠
                    tex.SetPixel(x, y, grass);
                }
            }
        }

        // 小風車塔身
        for (int y = 52; y <= 76; y++)
        {
            float tw = Mathf.Lerp(6f, 3f, (y - 52f) / 24f);
            for (int x = (int)(center.x - tw); x <= (int)(center.x + tw); x++)
            {
                tex.SetPixel(x, y, new Color(0.92f, 0.88f, 0.82f, 1f));
            }
        }

        // 風車十字葉片 (黃/橙色風扇葉)
        Vector2 fanHub = new Vector2(center.x, 74f);
        for (int i = 0; i < 4; i++)
        {
            float angle = i * Mathf.PI / 2f + 0.4f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float d = 2; d <= 18; d += 0.8f)
            {
                Vector2 p = fanHub + dir * d;
                tex.SetPixel((int)p.x, (int)p.y, new Color(0.98f, 0.65f, 0.15f, 1f));
                tex.SetPixel((int)p.x + 1, (int)p.y, new Color(0.98f, 0.65f, 0.15f, 1f));
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Island_Windmill.png", tex.EncodeToPNG());
    }

    // 6. 蓬鬆白雲 (Puffy Cloud)
    private static void CreateCloudSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        // 由數個圓球重疊組合成可愛蓬鬆白雲
        Vector2[] puffs = new Vector2[]
        {
            new Vector2(40f, 45f),
            new Vector2(64f, 55f),
            new Vector2(88f, 45f),
            new Vector2(50f, 35f),
            new Vector2(76f, 35f)
        };
        float[] radii = new float[] { 22f, 26f, 20f, 20f, 19f };

        for (int y = 10; y < size - 10; y++)
        {
            for (int x = 10; x < size - 10; x++)
            {
                Vector2 p = new Vector2(x, y);
                float maxAlpha = 0f;

                for (int i = 0; i < puffs.Length; i++)
                {
                    float d = Vector2.Distance(p, puffs[i]);
                    if (d < radii[i])
                    {
                        float a = Mathf.Clamp01((1f - d / radii[i]) * 4f);
                        if (a > maxAlpha) maxAlpha = a;
                    }
                }

                if (maxAlpha > 0.05f)
                {
                    // 潔白蓬鬆，微帶半透明感
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, maxAlpha * 0.9f));
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Cloud_Puff.png", tex.EncodeToPNG());
    }

    // 7. 圓形柔和粒子光球 (Particle Glow)
    private static void CreateParticleGlowSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                if (d < radius)
                {
                    float factor = 1f - (d / radius);
                    float a = Mathf.SmoothStep(0f, 1f, factor);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Particle_Glow.png", tex.EncodeToPNG());
    }

    // 8. 彈跳核心水晶 (紅、藍、黃三色)
    private static void CreateCrystalSprites()
    {
        CreateSingleCrystal("Crystal_Red.png", new Color(1f, 0.25f, 0.35f, 1f), new Color(1f, 0.7f, 0.8f, 1f));
        CreateSingleCrystal("Crystal_Blue.png", new Color(0.2f, 0.6f, 1f, 1f), new Color(0.7f, 0.9f, 1f, 1f));
        CreateSingleCrystal("Crystal_Yellow.png", new Color(1f, 0.82f, 0.15f, 1f), new Color(1f, 0.96f, 0.6f, 1f));
    }

    private static void CreateSingleCrystal(string fileName, Color baseCol, Color highlightCol)
    {
        int size = 96;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = 32f;

        // 繪製八角發光菱形寶石
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - center.x);
                float dy = Mathf.Abs(y - center.y);
                float distManhattan = dx + dy;
                float distEuclid = Vector2.Distance(new Vector2(x, y), center);

                if (distManhattan <= radius * 1.25f && distEuclid <= radius)
                {
                    // 邊框
                    if (distManhattan > radius * 1.25f - 3f || distEuclid > radius - 2.5f)
                    {
                        tex.SetPixel(x, y, new Color(0.15f, 0.15f, 0.25f, 1f));
                    }
                    else
                    {
                        // 寶石切面折射光
                        float hg = (x < center.x && y > center.y) ? 0.35f : 0f;
                        Color c = Color.Lerp(baseCol, highlightCol, hg + (1f - distEuclid / radius) * 0.4f);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/{fileName}", tex.EncodeToPNG());
    }

    // 9. 電漿雷射與導引飛彈
    private static void CreateLaserAndMissileSprites()
    {
        // 藍色貫穿雷射光束
        int lw = 32, lh = 96;
        Texture2D laserTex = new Texture2D(lw, lh, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        for (int y = 0; y < lh; y++)
            for (int x = 0; x < lw; x++)
                laserTex.SetPixel(x, y, clear);

        for (int y = 0; y < lh; y++)
        {
            for (int x = 6; x < lw - 6; x++)
            {
                float distFromCenter = Mathf.Abs(x - lw / 2f);
                float t = 1f - distFromCenter / 10f;
                if (t > 0)
                {
                    Color c = Color.Lerp(new Color(0.1f, 0.6f, 1f, 0.9f), Color.white, t * t);
                    laserTex.SetPixel(x, y, c);
                }
            }
        }
        laserTex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Bullet_Laser.png", laserTex.EncodeToPNG());

        // 黃色蜂巢追蹤飛彈
        int mw = 40, mh = 64;
        Texture2D missileTex = new Texture2D(mw, mh, TextureFormat.RGBA32, false);
        for (int y = 0; y < mh; y++)
            for (int x = 0; x < mw; x++)
                missileTex.SetPixel(x, y, clear);

        Vector2 mCenter = new Vector2(mw / 2f, mh / 2f);
        for (int y = 8; y <= 56; y++)
        {
            float w = y > 45 ? Mathf.Lerp(10f, 1f, (y - 45f) / 11f) : 10f;
            for (int x = (int)(mCenter.x - w); x <= (int)(mCenter.x + w); x++)
            {
                if (Mathf.Abs(x - mCenter.x) > w - 2f || y <= 10 || y >= 55)
                    missileTex.SetPixel(x, y, new Color(0.2f, 0.18f, 0.1f, 1f));
                else
                    missileTex.SetPixel(x, y, new Color(1f, 0.85f, 0.2f, 1f));
            }
        }
        missileTex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Bullet_Missile.png", missileTex.EncodeToPNG());
    }

    // 10. 維修扳手道具 (+35 HP)
    private static void CreateItemWrenchSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        // 繪製斜角金屬扳手
        for (int i = 12; i <= 52; i++)
        {
            int x = i;
            int y = i;
            for (int dx = -3; dx <= 3; dx++)
            {
                for (int dy = -3; dy <= 3; dy++)
                {
                    tex.SetPixel(x + dx, y + dy, new Color(0.85f, 0.9f, 0.95f, 1f));
                }
            }
        }
        // 頭部開口
        Vector2 head = new Vector2(48, 48);
        for (int y = 38; y <= 58; y++)
        {
            for (int x = 38; x <= 58; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), head);
                if (d <= 9f && !(x > head.x - 2f && y > head.y - 2f))
                {
                    tex.SetPixel(x, y, new Color(0.95f, 0.85f, 0.2f, 1f)); // 金色扳手頭
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Item_Wrench.png", tex.EncodeToPNG());
    }

    // 11. 階段 2 新敵軍：氣球浮標、護盾守衛、Mid-Boss
    private static void CreateStage2EnemySprites()
    {
        // 氣球浮標敵機 (擊破掉水晶)
        int size = 96;
        Texture2D buoyTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                buoyTex.SetPixel(x, y, clear);

        Vector2 bCenter = new Vector2(size / 2f, 54f);
        float bRadius = 28f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), bCenter);
                if (d <= bRadius)
                {
                    if (d > bRadius - 2.5f)
                        buoyTex.SetPixel(x, y, new Color(0.2f, 0.1f, 0.1f, 1f));
                    else
                    {
                        // 條紋氣球 (紅白相間)
                        bool stripe = ((x / 8) % 2 == 0);
                        Color c = stripe ? new Color(0.95f, 0.35f, 0.3f, 1f) : new Color(0.95f, 0.95f, 0.95f, 1f);
                        buoyTex.SetPixel(x, y, c);
                    }
                }
            }
        }
        // 底部小吊籃
        for (int y = 12; y <= 24; y++)
        {
            for (int x = 40; x <= 56; x++)
            {
                buoyTex.SetPixel(x, y, new Color(0.7f, 0.5f, 0.3f, 1f));
            }
        }
        buoyTex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Enemy_BalloonBuoy.png", buoyTex.EncodeToPNG());

        // 護盾守衛 (Enemy_ShieldGuard)
        Texture2D guardTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                guardTex.SetPixel(x, y, clear);

        Vector2 gCenter = new Vector2(size / 2f, size / 2f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), gCenter);
                if (d <= 32f)
                {
                    // 鋼鐵青藍甲
                    guardTex.SetPixel(x, y, new Color(0.25f, 0.4f, 0.55f, 1f));
                }
                // 外環淡藍護盾輝光
                if (Mathf.Abs(d - 38f) < 3.5f)
                {
                    guardTex.SetPixel(x, y, new Color(0.3f, 0.85f, 1f, 0.8f));
                }
            }
        }
        guardTex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Enemy_ShieldGuard.png", guardTex.EncodeToPNG());

        // Stage 1 Mid-Boss 巨型戰艦 (192 x 128)
        int bw = 192, bh = 128;
        Texture2D bossTex = new Texture2D(bw, bh, TextureFormat.RGBA32, false);
        for (int y = 0; y < bh; y++)
            for (int x = 0; x < bw; x++)
                bossTex.SetPixel(x, y, clear);

        Vector2 bossCenter = new Vector2(bw / 2f, bh / 2f);
        for (int y = 20; y <= 108; y++)
        {
            float span = Mathf.Lerp(88f, 30f, (y - 20f) / 88f);
            for (int x = (int)(bossCenter.x - span); x <= (int)(bossCenter.x + span); x++)
            {
                float distEdge = Mathf.Abs(x - bossCenter.x);
                if (distEdge > span - 3f || y <= 22 || y >= 106)
                {
                    bossTex.SetPixel(x, y, new Color(0.15f, 0.12f, 0.22f, 1f));
                }
                else
                {
                    // 重裝甲紫金迷彩
                    Color armor = (y % 16 < 8) ? new Color(0.38f, 0.25f, 0.48f, 1f) : new Color(0.85f, 0.65f, 0.2f, 1f);
                    bossTex.SetPixel(x, y, armor);
                }
            }
        }
        bossTex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Enemy_MidBoss.png", bossTex.EncodeToPNG());
    }

    // 12. 2P 戰機 (綠/金塗裝)
    private static void CreatePlayer2PSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        Vector2 center = new Vector2(size / 2f, size / 2f - 4f);

        for (int y = 20; y <= 75; y++)
        {
            float span = Mathf.Lerp(52f, 15f, (y - 20f) / 55f);
            for (int x = (int)(center.x - span); x <= (int)(center.x + span); x++)
            {
                float distEdge = Mathf.Abs(x - center.x);
                if (distEdge > 14f)
                {
                    Color wingColor = (distEdge > span - 3f || y <= 23)
                        ? new Color(0.1f, 0.25f, 0.15f, 1f)
                        : new Color(0.2f, 0.85f, 0.45f, 1f); // 2P 翡翠綠
                    tex.SetPixel(x, y, wingColor);
                }
            }
        }

        for (int y = 20; y <= 112; y++)
        {
            float w = y < 45 ? 22f : (y < 95 ? Mathf.Lerp(22f, 16f, (y - 45f) / 50f) : Mathf.Lerp(16f, 2f, (y - 95f) / 17f));
            for (int x = (int)(center.x - w); x <= (int)(center.x + w); x++)
            {
                float dist = Mathf.Abs(x - center.x);
                if (dist > w - 2.5f || y <= 22 || y >= 110)
                    tex.SetPixel(x, y, new Color(0.15f, 0.2f, 0.15f, 1f));
                else
                    tex.SetPixel(x, y, new Color(0.9f, 0.98f, 0.92f, 1f));
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{ASSET_DIR}/Ship_Player_2P.png", tex.EncodeToPNG());
    }

    // 13. 產生 16 種圖鑑專屬單位 Sprite 圖標
    private static void CreateAll16UnitIcons()
    {
        Color[] themeColors = new Color[]
        {
            new Color(0.92f, 0.35f, 0.4f),  // 01: 1P 戰機
            new Color(0.2f, 0.85f, 0.45f),  // 02: 2P 戰機
            new Color(0.95f, 0.72f, 0.22f), // 03: 紫晶太陽圓盤機
            new Color(0.95f, 0.35f, 0.3f),  // 04: 空中氣球浮標
            new Color(0.65f, 0.7f, 0.75f),  // 05: 鋼翼螺旋槳機
            new Color(0.9f, 0.8f, 0.15f),   // 06: 發條飛蟲自走機
            new Color(0.7f, 0.4f, 0.2f),    // 07: 齒輪旋刃攔截機
            new Color(0.35f, 0.25f, 0.5f),  // 08: 熱氣球轟炸機
            new Color(0.3f, 0.85f, 0.95f),  // 09: 星芒後鏡浮游砲
            new Color(0.5f, 0.55f, 0.6f),   // 10: 雙頭蒸汽重砲艇
            new Color(0.35f, 0.45f, 0.65f), // 11: 重盾守衛
            new Color(0.25f, 0.75f, 0.95f), // 12: 護盾巡洋艦
            new Color(0.85f, 0.35f, 0.75f), // 13: Mid-Boss 巨型戰艦
            new Color(1f, 0.25f, 0.35f),    // 14: 核心水晶 (紅)
            new Color(0.2f, 0.6f, 1f),      // 15: 核心水晶 (藍/黃)
            new Color(0.95f, 0.85f, 0.2f)   // 16: 維修扳手
        };

        for (int i = 0; i < 16; i++)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);

            Vector2 center = new Vector2(size / 2f, size / 2f);
            Color col = themeColors[i];

            // 圓形/盾形徽章外底
            float r = 24f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d <= r)
                    {
                        if (d > r - 2.5f)
                        {
                            tex.SetPixel(x, y, new Color(0.12f, 0.10f, 0.22f, 1f)); // 深色外框
                        }
                        else
                        {
                            float shade = 1f - (d / r) * 0.4f;
                            tex.SetPixel(x, y, new Color(col.r * shade, col.g * shade, col.b * shade, 1f));
                        }
                    }
                }
            }

            // 內部發光核心幾何造型
            for (int y = (int)(center.y - 12); y <= (int)(center.y + 12); y++)
            {
                for (int x = (int)(center.x - 12); x <= (int)(center.x + 12); x++)
                {
                    float distCenter = Vector2.Distance(new Vector2(x, y), center);
                    if (distCenter <= 9f)
                    {
                        tex.SetPixel(x, y, Color.Lerp(Color.white, col, distCenter / 9f));
                    }
                }
            }

            tex.Apply();
            string fileName = $"Icon_Unit_{i + 1:D2}.png";
            File.WriteAllBytes($"{ASSET_DIR}/{fileName}", tex.EncodeToPNG());
            SetTextureAsSprite($"{ASSET_DIR}/{fileName}", 128);
        }
    }
}

