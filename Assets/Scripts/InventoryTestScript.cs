using UnityEngine;

public class InventoryTestScript : MonoBehaviour
{
    [ContextMenu("Test 1: Direct Save Test")]
    public void TestDirectSave()
    {
        Debug.Log("=== DIRECT SAVE TEST ===");
        
        // Create a brand new PlayerData
        PlayerData testData = new PlayerData();
        
        // Add items directly to the inventory
        testData.inventory.itemIds.Add("test_potion");
        testData.inventory.quantities.Add(5);
        
        testData.inventory.itemIds.Add("sword");
        testData.inventory.quantities.Add(1);
        
        // Show what we're about to save
        Debug.Log($"About to save {testData.inventory.itemIds.Count} items:");
        for (int i = 0; i < testData.inventory.itemIds.Count; i++)
        {
            Debug.Log($"  {testData.inventory.itemIds[i]}: {testData.inventory.quantities[i]}");
        }
        
        // Test JSON serialization
        string json = JsonUtility.ToJson(testData, true);
        Debug.Log($"Generated JSON:\n{json}");
        
        // Save it
        SaveLoadSystem.SavePlayerData(testData);
        Debug.Log("Save completed");
    }
    
    [ContextMenu("Test 2: Load and Check")]
    public void TestLoadAndCheck()
    {
        Debug.Log("=== LOAD TEST ===");
        
        // Load the data
        PlayerData loadedData = SaveLoadSystem.LoadPlayerData();
        
        if (loadedData.inventory == null)
        {
            Debug.LogError("Loaded inventory is NULL!");
            return;
        }
        
        Debug.Log($"Loaded {loadedData.inventory.itemIds.Count} items:");
        for (int i = 0; i < loadedData.inventory.itemIds.Count; i++)
        {
            Debug.Log($"  {loadedData.inventory.itemIds[i]}: {loadedData.inventory.quantities[i]}");
        }
        
        // Test the methods
        Debug.Log($"test_potion quantity: {loadedData.inventory.GetQuantity("test_potion")}");
        Debug.Log($"sword quantity: {loadedData.inventory.GetQuantity("sword")}");
    }
    
    [ContextMenu("Test 3: Check Save File Directly")]
    public void TestSaveFileDirectly()
    {
        Debug.Log("=== SAVE FILE CHECK ===");
        
        string savePath = SaveLoadSystem.GetSavePath();
        Debug.Log($"Save file path: {savePath}");
        
        if (System.IO.File.Exists(savePath))
        {
            string fileContent = System.IO.File.ReadAllText(savePath);
            Debug.Log($"Save file content:\n{fileContent}");
        }
        else
        {
            Debug.LogError("Save file does not exist!");
        }
    }
    
    [ContextMenu("Test 4: Full Cycle Test")]
    public void TestFullCycle()
    {
        Debug.Log("=== FULL CYCLE TEST ===");
        
        // Step 1: Create and save data
        PlayerData testData = new PlayerData();
        testData.souls = 999; // Test if other data saves
        testData.inventory.SetQuantity("full_cycle_test", 10);
        
        Debug.Log("Step 1: Saving test data...");
        SaveLoadSystem.SavePlayerData(testData);
        
        // Step 2: Load it back
        Debug.Log("Step 2: Loading data back...");
        PlayerData loadedData = SaveLoadSystem.LoadPlayerData();
        
        // Step 3: Compare
        Debug.Log($"Souls saved correctly? {loadedData.souls == 999}");
        Debug.Log($"Test item quantity: {loadedData.inventory.GetQuantity("full_cycle_test")}");
        
        if (loadedData.inventory.GetQuantity("full_cycle_test") == 10)
        {
            Debug.Log("✅ SUCCESS: Full cycle test passed!");
        }
        else
        {
            Debug.LogError("❌ FAILED: Full cycle test failed!");
        }
    }
}