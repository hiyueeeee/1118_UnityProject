using System;

/// <summary>
/// 存檔資料模型：支援最高得分、最高武器等級、音效設定與 JSON 序列化。
/// </summary>
[Serializable]
public class SaveData
{
    public long highScore = 0;
    public int maxWeaponLevel = 1;
    public bool soundEnabled = true;
    public int totalPlayCount = 0;
    public string saveDate = "";

    public SaveData()
    {
        highScore = 0;
        maxWeaponLevel = 1;
        soundEnabled = true;
        totalPlayCount = 1;
        saveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}

