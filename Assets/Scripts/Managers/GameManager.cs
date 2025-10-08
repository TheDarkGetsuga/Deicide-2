using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    public PlayerMovement2D playerMovement;
    public PlayerHealth playerHealth;  // Reference to PlayerHealth component
    public InventoryManager inventoryManager; // <-- added (auto-assigned in Awake if null)

    [Header("Currency")]
    [SerializeField] private int currentSouls = 0;

    [Header("Auto Save Settings")]
    public bool autoSaveEnabled = true;
    public float autoSaveInterval = 60f; // Auto save every 60 seconds

    [Header("Debug")]
    public bool showDebugLogs = true;

    private PlayerData currentPlayerData;
    private Coroutine autoSaveCoroutine;

    private void Awake()
    {
        // Find player if not assigned
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement2D>();
        }
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }
        if (inventoryManager == null)
        {
            inventoryManager = FindFirstObjectByType<InventoryManager>();
        }

        if (playerMovement == null)
        {
            Debug.LogError("GameManager: PlayerMovement2D not found!");
            return;
        }
        if (playerHealth == null)
        {
            Debug.LogError("GameManager: PlayerHealth not found!");
            return;
        }
        if (inventoryManager == null)
        {
            Debug.LogWarning("GameManager: InventoryManager not found! Inventory will not be saved/loaded by GameManager.");
            // We continue; inventory functionality will be skipped if missing.
        }

        // Subscribe to save/load events
        SaveLoadSystem.OnDataSaved += OnDataSaved;
        SaveLoadSystem.OnDataLoaded += OnDataLoaded;
    }

    private void Start()
    {
        LoadGame();

        if (autoSaveEnabled)
        {
            StartAutoSave();
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe from events
        SaveLoadSystem.OnDataSaved -= OnDataSaved;
        SaveLoadSystem.OnDataLoaded -= OnDataLoaded;

        // Save before destroying
        if (currentPlayerData != null)
        {
            SaveGame();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveGame();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            SaveGame();
        }
    }

    public void SaveGame()
    {
        if (playerMovement == null || playerHealth == null)
        {
            Debug.LogWarning("Cannot save: PlayerMovement2D or PlayerHealth reference is null");
            return;
        }

        // Update current data with player's current stats, including health and shield
        currentPlayerData = new PlayerData(
            playerMovement,
            currentSouls,
            playerHealth.CurrentHealth,
            playerHealth.MaxHealth,
            playerHealth.CurrentShield,
            playerHealth.MaxShield);

        // --- Inventory: snapshot from InventoryManager (if available) into PlayerData.inventory ---
        if (inventoryManager != null)
        {
            // Create SimpleInventory from the dictionary returned by InventoryManager
            var runtimeDict = inventoryManager.GetInventory(); // IReadOnlyDictionary<string,int>
            SimpleInventory snap = new SimpleInventory();
            snap.Clear();
            if (runtimeDict != null)
            {
                foreach (var kv in runtimeDict)
                {
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value > 0)
                    {
                        snap.itemIds.Add(kv.Key);
                        snap.quantities.Add(kv.Value);
                    }
                }
            }

            currentPlayerData.inventory = snap;

            // Save inventory separately (if SaveLoadSystem has SaveInventory implemented)
            // This call assumes your SaveLoadSystem has SaveInventory(SimpleInventory, string) from the inventory-splitting changes.
            try
            {
                SaveLoadSystem.SaveInventory(currentPlayerData.inventory, currentPlayerData.playerName);
            }
            catch (System.MissingMethodException)
            {
                // If SaveInventory doesn't exist in your version of SaveLoadSystem, ignore quietly.
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"SaveGame: SaveInventory threw exception: {e.Message}");
            }
        }

        // Save to file (player data)
        SaveLoadSystem.SavePlayerData(currentPlayerData);

        if (showDebugLogs)
        {
            int invCount = 0;
            try { invCount = inventoryManager != null ? inventoryManager.GetInventory().Count : currentPlayerData.inventory?.Count ?? 0; } catch { invCount = currentPlayerData.inventory?.Count ?? 0; }
            Debug.Log($"Game saved! Souls: {currentSouls}, HP: {playerHealth.CurrentHealth}/{playerHealth.MaxHealth}, Shield: {playerHealth.CurrentShield}/{playerHealth.MaxShield}, Inventory Items: {invCount}");
        }
    }

    public void LoadGame()
    {
        if (playerMovement == null || playerHealth == null)
        {
            Debug.LogWarning("Cannot load: PlayerMovement2D or PlayerHealth reference is null");
            return;
        }

        // Load data from file
        currentPlayerData = SaveLoadSystem.LoadPlayerData();

        // Apply to player and souls and health/shield
        currentPlayerData.ApplyToPlayer(playerMovement, playerHealth);
        currentSouls = currentPlayerData.souls;

        // --- Inventory: try to load separate inventory file, fallback to PlayerData.inventory ---
        SimpleInventory loadedInv = null;
        if (currentPlayerData != null)
        {
            // First try LoadInventory (separate file)
            try
            {
                loadedInv = SaveLoadSystem.LoadInventory(currentPlayerData.playerName);
            }
            catch (System.MissingMethodException)
            {
                // If LoadInventory isn't present, fallback to embedded inventory
                loadedInv = currentPlayerData.inventory ?? new SimpleInventory();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"LoadGame: LoadInventory threw exception: {e.Message}. Falling back to embedded inventory.");
                loadedInv = currentPlayerData.inventory ?? new SimpleInventory();
            }
        }

        // If InventoryManager exists, replace runtime inventory with loadedInv
        if (inventoryManager != null && loadedInv != null)
        {
            // Remove all existing items
            var existing = inventoryManager.GetInventory();
            if (existing != null)
            {
                // Copy keys to list to avoid modifying during iteration
                var keys = new List<string>(existing.Keys);
                foreach (var k in keys)
                {
                    int qty = 0;
                    existing.TryGetValue(k, out qty);
                    if (qty > 0)
                    {
                        inventoryManager.RemoveItem(k, qty);
                    }
                }
            }

            // Add loaded items
            var loadedItems = loadedInv.GetAllItems();
            foreach (var kv in loadedItems)
            {
                if (!string.IsNullOrEmpty(kv.Key) && kv.Value > 0)
                {
                    inventoryManager.AddItem(kv.Key, kv.Value);
                }
            }
        }

        if (showDebugLogs)
        {
            int invCount = loadedInv != null ? loadedInv.Count : (inventoryManager != null ? inventoryManager.GetInventory().Count : 0);
            Debug.Log($"Game loaded! Souls: {currentSouls}, HP: {playerHealth.CurrentHealth}/{playerHealth.MaxHealth}, Shield: {playerHealth.CurrentShield}/{playerHealth.MaxShield}, Inventory Items: {invCount}");
        }
    }

    public void ResetToDefaults()
    {
        currentPlayerData = new PlayerData();
        currentPlayerData.ApplyToPlayer(playerMovement, playerHealth);

        // Reset souls
        currentSouls = 0;

        // Clear runtime inventory if present
        if (inventoryManager != null)
        {
            var existing = inventoryManager.GetInventory();
            if (existing != null)
            {
                var keys = new List<string>(existing.Keys);
                foreach (var k in keys)
                {
                    int qty = 0;
                    existing.TryGetValue(k, out qty);
                    if (qty > 0)
                    {
                        inventoryManager.RemoveItem(k, qty);
                    }
                }
            }
        }

        SaveGame();

        if (showDebugLogs)
        {
            Debug.Log("Player data reset to defaults and saved!");
        }
    }

    public void DeleteSave()
    {
        SaveLoadSystem.DeleteSaveFile();
        ResetToDefaults();

        if (showDebugLogs)
        {
            Debug.Log("Save file deleted and data reset!");
        }
    }

    private void StartAutoSave()
    {
        if (autoSaveCoroutine != null)
        {
            StopCoroutine(autoSaveCoroutine);
        }

        autoSaveCoroutine = StartCoroutine(AutoSaveRoutine());
    }

    private void StopAutoSave()
    {
        if (autoSaveCoroutine != null)
        {
            StopCoroutine(autoSaveCoroutine);
            autoSaveCoroutine = null;
        }
    }

    private IEnumerator AutoSaveRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(autoSaveInterval);

            if (autoSaveEnabled)
            {
                SaveGame();
                if (showDebugLogs)
                {
                    Debug.Log("Auto-save completed");
                }
            }
        }
    }

    // Event callbacks
    private void OnDataSaved()
    {
        // You can add UI feedback here, like showing a "Game Saved" message
    }

    private void OnDataLoaded()
    {
        // You can add UI feedback here, like showing a "Game Loaded" message
    }

    // Public methods for UI buttons or other systems
    public void ToggleAutoSave()
    {
        autoSaveEnabled = !autoSaveEnabled;

        if (autoSaveEnabled)
        {
            StartAutoSave();
        }
        else
        {
            StopAutoSave();
        }
    }

    public bool HasSaveFile()
    {
        return SaveLoadSystem.SaveFileExists();
    }

    public string GetSaveFilePath()
    {
        return SaveLoadSystem.GetSavePath();
    }

    // Soul Management Methods
    public void AddSouls(int amount)
    {
        currentSouls += amount;
        if (showDebugLogs)
        {
            Debug.Log($"Added {amount} souls. Total: {currentSouls}");
        }
    }

    public bool SpendSouls(int amount)
    {
        if (currentSouls >= amount)
        {
            currentSouls -= amount;
            if (showDebugLogs)
            {
                Debug.Log($"Spent {amount} souls. Remaining: {currentSouls}");
            }
            return true;
        }

        if (showDebugLogs)
        {
            Debug.Log($"Not enough souls! Need {amount}, have {currentSouls}");
        }
        return false;
    }

    public int GetSouls()
    {
        return currentSouls;
    }

    public void SetSouls(int amount)
    {
        currentSouls = Mathf.Max(0, amount);
    }

    // New: Heal player by given amount (clamped)
    public void HealPlayer(int amount)
    {
        if (playerHealth == null)
        {
            Debug.LogWarning("PlayerHealth reference missing for healing.");
            return;
        }

        playerHealth.Heal(amount);

        if (showDebugLogs)
        {
            Debug.Log($"Healed player by {amount}. Current HP: {playerHealth.CurrentHealth}/{playerHealth.MaxHealth}");
        }
    }

    // New: Add shield to player by given amount (clamped)
    public void AddShieldToPlayer(int amount)
    {
        if (playerHealth == null)
        {
            Debug.LogWarning("PlayerHealth reference missing for adding shield.");
            return;
        }

        playerHealth.SetCurrentShield(Mathf.Min(playerHealth.CurrentShield + amount, playerHealth.MaxShield));

        if (showDebugLogs)
        {
            Debug.Log($"Added {amount} shield. Current Shield: {playerHealth.CurrentShield}/{playerHealth.MaxShield}");
        }
    }

    public void AddStaminaToPlayer(float amount)
    {
        if (playerMovement != null)
        {
            PlayerMovement2D movement = playerMovement.GetComponent<PlayerMovement2D>();
            if (movement != null)
            {
                movement.currentStamina = Mathf.Min(
                    movement.currentStamina + amount,
                    movement.maxStamina
                );
            }
            else
            {
                Debug.LogWarning("Player does not have PlayerMovement2D component!");
            }
        }
        else
        {
            Debug.LogWarning("Player reference in GameManager is missing!");
        }
    }

    // Keyboard shortcuts for testing (remove in production)
    private void Update()
    {
        if (Application.isEditor)
        {
            if (Input.GetKeyDown(KeyCode.F5))
            {
                SaveGame();
            }
            else if (Input.GetKeyDown(KeyCode.F9))
            {
                LoadGame();
            }
            else if (Input.GetKeyDown(KeyCode.F10))
            {
                ResetToDefaults();
            }
        }
    }
}
