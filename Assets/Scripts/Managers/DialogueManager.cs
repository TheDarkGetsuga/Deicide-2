using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance; // Singleton for easy access

    [Header("UI References")]
    public GameObject dialoguePanel;        // The whole panel covering lower quarter
    public TMP_Text nameText;
    public TMP_Text dialogueText;

    [Header("Typing Settings")]
    public float typingSpeed = 0.03f;
    public AudioSource typeSound;

    private DialogueContainer currentDialogue;
    private int currentLineIndex;
    private bool isTyping;
    private bool dialogueActive;
    private Coroutine typingCoroutine;
    public bool IsDialogueActive => dialogueActive;
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        dialoguePanel.SetActive(false);
    }

    private void Update()
    {
        if (!dialogueActive) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            if (isTyping)
            {
                // Skip typing and show full line instantly
                StopCoroutine(typingCoroutine);
                dialogueText.text = currentDialogue.lines[currentLineIndex].text;
                isTyping = false;
            }
            else
            {
                // Next line or end
                NextLine();
            }
        }
    }

    public void StartDialogue(DialogueContainer dialogue)
    {
        PlayerControlManager.Instance.DisableAllControls();
        dialogueActive = true;
        dialoguePanel.SetActive(true);
        currentDialogue = dialogue;
        currentLineIndex = 0;
        ShowLine();
    }

    private void ShowLine()
    {
        DialogueLine line = currentDialogue.lines[currentLineIndex];
        nameText.text = line.characterName;
        dialogueText.text = "";

        typingCoroutine = StartCoroutine(TypeLine(line.text));
    }

    IEnumerator TypeLine(string text)
    {
        isTyping = true;
        foreach (char c in text)
        {
            dialogueText.text += c;
            if (typeSound != null) typeSound.Play();
            yield return new WaitForSeconds(typingSpeed);
        }
        isTyping = false;
    }

    private void NextLine()
    {
        currentLineIndex++;
        if (currentLineIndex < currentDialogue.lines.Count)
        {
            ShowLine();
        }
        else
        {
            EndDialogue();
        }
    }

    private void EndDialogue()
    {
        PlayerControlManager.Instance.EnableAllControls();
        dialogueActive = false;
        dialoguePanel.SetActive(false);
    }

    public void ForceEndDialogue()
    {
        PlayerControlManager.Instance.EnableAllControls();
        if (!dialogueActive) return;
        StopAllCoroutines();
        dialogueActive = false;
        dialoguePanel.SetActive(false);
    }
}
