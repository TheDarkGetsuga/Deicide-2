using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DialogueLine
{
    public string characterName;
    [TextArea(2, 5)] public string text;
}

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Dialogue/Dialogue Container")]
public class DialogueContainer : ScriptableObject
{
    public List<DialogueLine> lines = new List<DialogueLine>();
}
