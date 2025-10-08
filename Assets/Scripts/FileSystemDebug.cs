using UnityEngine;
using System.IO;

public class FileSystemDebug : MonoBehaviour
{
    [ContextMenu("Test 1: Check File System Access")]
    public void TestFileSystemAccess()
    {
        Debug.Log("=== FILE SYSTEM ACCESS TEST ===");
        
        string persistentPath = Application.persistentDataPath;
        Debug.Log($"Persistent data path: {persistentPath}");
        Debug.Log($"Persistent path exists: {Directory.Exists(persistentPath)}");
        
        string saveFolder = persistentPath + "/SaveData/";
        Debug.Log($"Save folder path: {saveFolder}");
        Debug.Log($"Save folder exists: {Directory.Exists(saveFolder)}");
        
        // Try to create save folder if it doesn't exist
        try
        {
            if (!Directory.Exists(saveFolder))
            {
                Directory.CreateDirectory(saveFolder);
                Debug.Log("Created save folder");
            }
            Debug.Log($"Save folder exists after creation: {Directory.Exists(saveFolder)}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to create save folder: {e.Message}");
        }
    }
    
    [ContextMenu("Test 2: Direct File Write Test")]
    public void TestDirectFileWrite()
    {
        Debug.Log("=== DIRECT FILE WRITE TEST ===");
        
        string testFilePath = Application.persistentDataPath + "/test_file.txt";
        string testContent = "Hello, this is a test file!";
        
        try
        {
            File.WriteAllText(testFilePath, testContent);
            Debug.Log($"Test file written to: {testFilePath}");
            
            if (File.Exists(testFilePath))
            {
                string readContent = File.ReadAllText(testFilePath);
                Debug.Log($"File exists and contains: '{readContent}'");
                
                if (readContent == testContent)
                {
                    Debug.Log("✅ File write/read test PASSED");
                }
                else
                {
                    Debug.LogError("❌ File content doesn't match!");
                }
            }
            else
            {
                Debug.LogError("❌ File doesn't exist after writing!");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"File write failed: {e.Message}");
        }
    }
    
    [ContextMenu("Test 3: Test SaveLoadSystem Directly")]
    public void TestSaveLoadSystemDirectly()
    {
        Debug.Log("=== SAVELOADSYSTEM DIRECT TEST ===");
        
        // Create minimal PlayerData
        PlayerData testData = new PlayerData();
        testData.souls = 12345;
        testData.playerName = "TEST_PLAYER";
        
        Debug.Log("Created test PlayerData");
        Debug.Log($"  Name: {testData.playerName}");
        Debug.Log($"  Souls: {testData.souls}");
        
        // Get save path
        string savePath = Application.persistentDataPath + "/SaveData/" + "Player" + "_Save.json";
        Debug.Log($"Expected save path: {savePath}");
        
        // Test JSON conversion
        string json = JsonUtility.ToJson(testData, true);
        Debug.Log($"Generated JSON:\n{json}");
        
        // Call SaveLoadSystem
        try
        {
            SaveLoadSystem.SavePlayerData(testData);
            Debug.Log("SaveLoadSystem.SavePlayerData() completed without error");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"SaveLoadSystem.SavePlayerData() threw exception: {e.Message}");
        }
        
        // Check if file actually exists
        Debug.Log($"File exists after save: {File.Exists(savePath)}");
        
        if (File.Exists(savePath))
        {
            try
            {
                string fileContent = File.ReadAllText(savePath);
                Debug.Log($"Actual file content:\n{fileContent}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to read file: {e.Message}");
            }
        }
        
        // Try to load it back
        try
        {
            PlayerData loadedData = SaveLoadSystem.LoadPlayerData();
            Debug.Log($"Loaded data - Name: {loadedData.playerName}, Souls: {loadedData.souls}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"LoadPlayerData threw exception: {e.Message}");
        }
    }
    
    [ContextMenu("Test 4: Manual Save Test")]
    public void TestManualSave()
    {
        Debug.Log("=== MANUAL SAVE TEST ===");
        
        // Create test data
        PlayerData testData = new PlayerData();
        testData.souls = 99999;
        
        // Add inventory items manually
        testData.inventory.itemIds.Add("manual_test_item");
        testData.inventory.quantities.Add(42);
        
        string json = JsonUtility.ToJson(testData, true);
        Debug.Log($"Manual JSON:\n{json}");
        
        // Save manually
        string manualSavePath = Application.persistentDataPath + "/manual_test_save.json";
        
        try
        {
            File.WriteAllText(manualSavePath, json);
            Debug.Log($"Manual save written to: {manualSavePath}");
            
            if (File.Exists(manualSavePath))
            {
                string readBack = File.ReadAllText(manualSavePath);
                Debug.Log($"Manual save file contains:\n{readBack}");
                
                // Try to parse it back
                PlayerData parsedData = JsonUtility.FromJson<PlayerData>(readBack);
                Debug.Log($"Parsed back - Souls: {parsedData.souls}");
                Debug.Log($"Parsed back - Items count: {parsedData.inventory.itemIds.Count}");
                
                if (parsedData.inventory.itemIds.Count > 0)
                {
                    Debug.Log($"First item: {parsedData.inventory.itemIds[0]} x{parsedData.inventory.quantities[0]}");
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Manual save failed: {e.Message}");
        }
    }
    
    [ContextMenu("Test 5: List All Files")]
    public void ListAllFiles()
    {
        Debug.Log("=== FILE LISTING ===");
        
        string persistentPath = Application.persistentDataPath;
        Debug.Log($"Listing files in: {persistentPath}");
        
        try
        {
            string[] files = Directory.GetFiles(persistentPath, "*", SearchOption.AllDirectories);
            Debug.Log($"Found {files.Length} files:");
            
            foreach (string file in files)
            {
                FileInfo info = new FileInfo(file);
                Debug.Log($"  {file} ({info.Length} bytes, modified: {info.LastWriteTime})");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to list files: {e.Message}");
        }
    }
}