using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DialogueTrigger : MonoBehaviour
{
    public enum AfterDialogueAction
    {
        Lock,
        NextDialogue,
        Loop,
        AddItem
    }

    public enum AfterAllDialoguesAction
    {
        Lock,
        RandomFromList
    }

    [Header("Dialogue Settings")]
    [SerializeField] private List<DialogueContainer> dialogues = new List<DialogueContainer>();
    [SerializeField] private AfterDialogueAction afterDialogueAction = AfterDialogueAction.Lock;
    [SerializeField] private AfterAllDialoguesAction afterAllDialoguesAction = AfterAllDialoguesAction.Lock;
    [SerializeField] private List<DialogueContainer> fillerDialogues = new List<DialogueContainer>();

    [Header("UI Settings (Shared)")]
    [SerializeField] private GameObject uiPanel;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private string npcName = "NPC";
    [SerializeField] private string interactionMessage = "[E] Talk";

    [Header("Item Reward (For AddItem Action)")]
    [SerializeField] private string itemIdToAdd;
    [SerializeField] private int itemQuantityToAdd = 1;

    private int currentDialogueIndex = 0;
    private bool playerInRange = false;
    private bool interactionLocked = false;
    private bool itemGiven = false;

    private static DialogueTrigger currentActiveTrigger;

    private void Awake()
    {
        if (uiPanel != null)
            uiPanel.SetActive(false);
    }

    private void Update()
    {
        if (playerInRange && !interactionLocked)
        {
            if (currentActiveTrigger != this)
                currentActiveTrigger = this;

            if (currentActiveTrigger == this && uiPanel != null)
            {
                uiPanel.SetActive(!DialogueManager.Instance.IsDialogueActive);

                if (nameText != null)
                    nameText.text = npcName;

                if (messageText != null)
                    messageText.text = interactionMessage;
            }

            if (Input.GetKeyDown(KeyCode.E) && !DialogueManager.Instance.IsDialogueActive)
            {
                if (afterDialogueAction == AfterDialogueAction.AddItem && !string.IsNullOrEmpty(itemIdToAdd) && !itemGiven)
                {
                    if (InventoryManager.Instance != null)
                    {
                        InventoryManager.Instance.AddItem(itemIdToAdd, itemQuantityToAdd);
                        itemGiven = true;
                    }
                    else
                    {
                        GameObject inventoryManagerObj = new GameObject("InventoryManager");
                        inventoryManagerObj.AddComponent<InventoryManager>();

                        if (InventoryManager.Instance != null)
                        {
                            InventoryManager.Instance.AddItem(itemIdToAdd, itemQuantityToAdd);
                            itemGiven = true;
                        }
                    }
                }

                DialogueContainer toPlay = GetNextDialogue();
                if (toPlay != null)
                    DialogueManager.Instance.StartDialogue(toPlay);
            }
        }
        else if (currentActiveTrigger == this)
        {
            if (uiPanel != null && uiPanel.activeSelf)
                uiPanel.SetActive(false);

            currentActiveTrigger = null;
        }
    }

    private DialogueContainer GetNextDialogue()
    {
        if (currentDialogueIndex < dialogues.Count)
        {
            DialogueContainer next = dialogues[currentDialogueIndex];
            currentDialogueIndex++;

            switch (afterDialogueAction)
            {
                case AfterDialogueAction.Lock:
                    if (currentDialogueIndex >= dialogues.Count)
                        interactionLocked = true;
                    break;

                case AfterDialogueAction.Loop:
                    if (currentDialogueIndex >= dialogues.Count)
                        currentDialogueIndex = 0;
                    break;

                case AfterDialogueAction.NextDialogue:
                case AfterDialogueAction.AddItem:
                    break;
            }

            return next;
        }
        else
        {
            switch (afterAllDialoguesAction)
            {
                case AfterAllDialoguesAction.Lock:
                    interactionLocked = true;
                    return null;

                case AfterAllDialoguesAction.RandomFromList:
                    if (fillerDialogues.Count > 0)
                    {
                        int randomIndex = Random.Range(0, fillerDialogues.Count);
                        return fillerDialogues[randomIndex];
                    }
                    else
                        return null;

                default:
                    return null;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;

            if (currentActiveTrigger == this)
            {
                if (uiPanel != null && uiPanel.activeSelf)
                    uiPanel.SetActive(false);

                currentActiveTrigger = null;
            }
        }
    }
}
