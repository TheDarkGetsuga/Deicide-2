using UnityEngine;
using System.IO;

public static class SaveLoadSystem
{
    private static readonly string SAVE_FOLDER = Application.persistentDataPath + "/SaveData/";
    public const string DEFAULT_PLAYER_NAME = "Player";

    public static System.Action OnDataSaved;
    public static System.Action OnDataLoaded;

    static SaveLoadSystem()
    {
        if (!Directory.Exists(SAVE_FOLDER))
        {
            Directory.CreateDirectory(SAVE_FOLDER);
        }
    }

    private static string GetSaveFilePath(string playerName = DEFAULT_PLAYER_NAME)
    {
        return SAVE_FOLDER + playerName + "_Save.json";
    }

    private static string GetInventoryFilePath(string playerName = DEFAULT_PLAYER_NAME)
    {
        return SAVE_FOLDER + playerName + "_Inv.json";
    }

    // ---------------- PLAYER DATA ----------------
    public static void SavePlayerData(PlayerData data)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            string playerName = string.IsNullOrEmpty(data.playerName) ? DEFAULT_PLAYER_NAME : data.playerName;
            string filePath = GetSaveFilePath(playerName);

            File.WriteAllText(filePath, json);
            Debug.Log($"Player data saved to {filePath}");
            OnDataSaved?.Invoke();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save player data: {e.Message}");
        }
    }

    public static PlayerData LoadPlayerData(string playerName = DEFAULT_PLAYER_NAME)
    {
        string filePath = GetSaveFilePath(playerName);

        if (!File.Exists(filePath))
        {
            Debug.Log($"No save file found for '{playerName}', creating new player data with defaults");
            return new PlayerData { playerName = playerName };
        }

        try
        {
            string json = File.ReadAllText(filePath);
            PlayerData data = JsonUtility.FromJson<PlayerData>(json);
            OnDataLoaded?.Invoke();
            return data;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load player data: {e.Message}");
            return new PlayerData { playerName = playerName };
        }
    }

    // ---------------- INVENTORY DATA ----------------
    public static void SaveInventory(SimpleInventory inventory, string playerName = DEFAULT_PLAYER_NAME)
    {
        try
        {
            string json = JsonUtility.ToJson(inventory, true);
            string filePath = GetInventoryFilePath(playerName);

            File.WriteAllText(filePath, json);
            Debug.Log($"Inventory saved to {filePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save inventory: {e.Message}");
        }
    }

    public static SimpleInventory LoadInventory(string playerName = DEFAULT_PLAYER_NAME)
    {
        string filePath = GetInventoryFilePath(playerName);

        if (!File.Exists(filePath))
        {
            Debug.Log($"No inventory file found for '{playerName}', creating new inventory.");
            return new SimpleInventory();
        }

        try
        {
            string json = File.ReadAllText(filePath);
            SimpleInventory inventory = JsonUtility.FromJson<SimpleInventory>(json);
            return inventory ?? new SimpleInventory();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load inventory: {e.Message}");
            return new SimpleInventory();
        }
    }

    // ---------------- UTILS ----------------
    public static bool SaveFileExists(string playerName = DEFAULT_PLAYER_NAME)
    {
        return File.Exists(GetSaveFilePath(playerName));
    }

    public static void DeleteSaveFile(string playerName = DEFAULT_PLAYER_NAME)
    {
        string filePath = GetSaveFilePath(playerName);
        if (File.Exists(filePath)) File.Delete(filePath);
    }

    public static string GetSavePath(string playerName = DEFAULT_PLAYER_NAME)
    {
        return GetSaveFilePath(playerName);
    }
}
