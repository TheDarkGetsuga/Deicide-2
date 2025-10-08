using System.Collections;
using UnityEngine;

public class CutsceneManager : MonoBehaviour
{
    public static CutsceneManager Instance;

    private bool cutsceneActive;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// Starts a cutscene with dialogue and disables player control until it ends.
    /// </summary>
    public void StartCutscene(DialogueContainer dialogue)
    {
        if (cutsceneActive) return;

        cutsceneActive = true;
        PlayerControlManager.Instance.DisableAllControls(); // Freeze player

        DialogueManager.Instance.StartDialogue(dialogue);

        // Start monitoring until dialogue ends
        StartCoroutine(WaitForDialogueToEnd());
    }

    private IEnumerator WaitForDialogueToEnd()
    {
        yield return new WaitUntil(() => !DialogueManager.Instance.IsDialogueActive);

        // Dialogue is finished
        PlayerControlManager.Instance.EnableAllControls();
        cutsceneActive = false;
    }

    public void ForceEndCutscene()
    {
        if (!cutsceneActive) return;

        DialogueManager.Instance.ForceEndDialogue();
        PlayerControlManager.Instance.EnableAllControls();
        cutsceneActive = false;
    }
}
