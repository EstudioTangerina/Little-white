// Arquivo: DialoguePlayableAsset.cs

using UnityEngine.Playables;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DialoguePlayableAsset : PlayableAsset
{
    // --- MODIFICADO ---
    // Trocamos List<string> por List<DialogueLine>
    public List<DialogueLine> dialogueLines = new List<DialogueLine>();
    // -------------------

    public float secondsBetweenCharacters = 0.05f;
    public bool waitForInput = true;

    public Vector2 dialogueBoxPosition = new Vector2(0, 0);

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<DialoguePlayableBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();

        // Passa a lista de 'DialogueLine' para o Behaviour
        behaviour.dialogueLines = dialogueLines; 
        behaviour.secondsBetweenCharacters = secondsBetweenCharacters;
        behaviour.waitForInput = waitForInput;
        behaviour.dialogueBoxPosition = dialogueBoxPosition;

        return playable;
    }
}