using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Item Database")]
    [Tooltip("List of all available items in the game.")]
    public List<ItemSO> allItems; // Drag all your item ScriptableObjects here in the inspector

    private Dictionary<string, ItemSO> itemDatabase; // Quick lookup by ID
    private SimpleInventory inventory;
    private string currentPlayerName;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildItemDatabase();

        // Load inventory from file
        currentPlayerName = SaveLoadSystem.DEFAULT_PLAYER_NAME; 
        inventory = SaveLoadSystem.LoadInventory(currentPlayerName);

        if (inventory == null)
        {
            inventory = new SimpleInventory();
            Debug.Log("Created new inventory");
        }

        Debug.Log($"Loaded inventory with {inventory.Count} items");
        foreach (var item in inventory.GetAllItems())
        {
            Debug.Log($"Loaded: {item.Key} x{item.Value}");
        }
    }

    private void BuildItemDatabase()
    {
        itemDatabase = new Dictionary<string, ItemSO>();
        foreach (var item in allItems)
        {
            if (item != null && !string.IsNullOrEmpty(item.itemID))
            {
                if (!itemDatabase.ContainsKey(item.itemID))
                {
                    itemDatabase[item.itemID] = item;
                }
                else
                {
                    Debug.LogWarning($"Duplicate itemId detected in ItemDatabase: {item.itemID}");
                }
            }
        }
    }

    public void AddItem(string itemId, int quantity = 1)
    {
        if (string.IsNullOrEmpty(itemId) || quantity <= 0)
        {
            Debug.LogWarning("Invalid AddItem request.");
            return;
        }

        if (!itemDatabase.TryGetValue(itemId, out ItemSO itemData))
        {
            Debug.LogWarning($"Item ID {itemId} not found in database.");
            return;
        }

        int current = inventory.GetQuantity(itemId);
        int maxAllowed = itemData.maxStack;

        if (current >= maxAllowed)
        {
            Debug.Log($"{itemId} is already at max capacity ({maxAllowed}). Cannot add more.");
            return;
        }

        int addableAmount = Mathf.Min(quantity, maxAllowed - current);

        if (addableAmount <= 0)
        {
            Debug.Log($"{itemId} cannot accept any more items.");
            return;
        }

        Debug.Log($"Adding {addableAmount}x {itemId}");

        int before = current;
        inventory.AddQuantity(itemId, addableAmount);
        int after = inventory.GetQuantity(itemId);

        Debug.Log($"{itemId}: {before} → {after}");
        Debug.Log($"Total items in inventory: {inventory.Count}");

        AutoSave();
    }

    public bool RemoveItem(string itemId, int quantity = 1)
    {
        if (string.IsNullOrEmpty(itemId) || quantity <= 0)
        {
            Debug.LogWarning("Invalid RemoveItem request.");
            return false;
        }

        bool success = inventory.RemoveQuantity(itemId, quantity);

        if (success)
        {
            Debug.Log($"Removed {quantity}x {itemId}");
            AutoSave();
        }
        else
        {
            Debug.LogWarning($"Failed to remove {quantity}x {itemId} — not enough in inventory.");
        }

        return success;
    }

    public bool HasItem(string itemId, int quantity = 1)
    {
        return inventory.HasItem(itemId, quantity);
    }

    public int GetItemQuantity(string itemId)
    {
        return inventory.GetQuantity(itemId);
    }

    private void AutoSave()
    {
        Debug.Log("=== SAVING INVENTORY ===");

        foreach (var item in inventory.GetAllItems())
        {
            Debug.Log($"Saving: {item.Key} x{item.Value}");
        }

        SaveLoadSystem.SaveInventory(inventory, currentPlayerName);
        Debug.Log("Inventory save completed");
    }

    public IReadOnlyDictionary<string, int> GetInventory()
    {
        return inventory.ToDictionary();
    }

    // ===== TEST METHODS =====
    [ContextMenu("Test Add Item")]
    public void TestAddItem()
    {
        AddItem("test_potion", 5);
    }

    [ContextMenu("Test Remove Item")]
    public void TestRemoveItem()
    {
        RemoveItem("test_potion", 2);
    }

    [ContextMenu("Show All Items")]
    public void ShowAllItems()
    {
        Debug.Log($"=== INVENTORY ({inventory.Count} items) ===");
        foreach (var item in inventory.GetAllItems())
        {
            Debug.Log($"{item.Key}: {item.Value}");
        }
    }
}
