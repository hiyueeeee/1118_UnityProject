using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 存檔系統：使用 PlayerPrefs 與 JsonUtility 實作資料持久化，並支援外部 JSON 檔案匯入/匯出。
/// </summary>
public static class SaveSystem
{
    private const string PREFS_KEY = "StarPulse_SaveData";
    public const string DEFAULT_FILE_NAME = "star_pulse_save.json";

    public static string DefaultSaveFilePath => Path.Combine(Application.persistentDataPath, DEFAULT_FILE_NAME);

    /// <summary>
    /// 儲存至本機 PlayerPrefs
    /// </summary>
    public static void Save(SaveData data)
    {
        if (data == null) data = new SaveData();
        data.saveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        string json = JsonUtility.ToJson(data, true);
        PlayerPrefs.SetString(PREFS_KEY, json);
        PlayerPrefs.Save();
        Debug.Log($"[SaveSystem] 存檔成功！HighScore: {data.highScore}, WeaponLv: {data.maxWeaponLevel}");
    }

    /// <summary>
    /// 從本機 PlayerPrefs 載入
    /// </summary>
    public static SaveData Load()
    {
        if (!PlayerPrefs.HasKey(PREFS_KEY))
        {
            Debug.Log("[SaveSystem] 查無歷史存檔，建立全新初始存檔。");
            var freshData = new SaveData();
            Save(freshData);
            return freshData;
        }

        string json = PlayerPrefs.GetString(PREFS_KEY);
        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            return data ?? new SaveData();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] 存檔解析失敗: {ex.Message}，回退至預設存檔。");
            return new SaveData();
        }
    }

    /// <summary>
    /// 將當前存檔匯出至指定路徑 JSON 檔案
    /// </summary>
    public static bool ExportSaveToFile(string targetPath, SaveData data = null)
    {
        try
        {
            if (data == null) data = Load();
            string json = JsonUtility.ToJson(data, true);

            string dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(targetPath, json);
            Debug.Log($"[SaveSystem] 存檔檔案匯出成功至: {targetPath}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] 匯出檔案失敗: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 從外部 JSON 檔案匯入存檔並校驗
    /// </summary>
    public static SaveData ImportSaveFromFile(string sourcePath)
    {
        try
        {
            if (!File.Exists(sourcePath))
            {
                Debug.LogWarning($"[SaveSystem] 找不到匯入檔案: {sourcePath}");
                return null;
            }

            string json = File.ReadAllText(sourcePath);
            SaveData imported = JsonUtility.FromJson<SaveData>(json);

            if (imported != null)
            {
                // 校驗成功，套用儲存至 PlayerPrefs
                Save(imported);
                Debug.Log($"[SaveSystem] 外部存檔匯入成功！HighScore: {imported.highScore}");
                return imported;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] 外部存檔解析失敗: {ex.Message}");
        }

        return null;
    }
}

