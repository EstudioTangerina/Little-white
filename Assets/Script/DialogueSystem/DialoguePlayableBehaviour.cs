// Arquivo: DialoguePlayableBehaviour.cs
// (COLE ESTE CÓDIGO)

using UnityEngine.Playables;
using System.Collections.Generic;
using UnityEngine;

public class DialoguePlayableBehaviour : PlayableBehaviour
{
    public List<DialogueLine> dialogueLines;
    public float secondsBetweenCharacters;
    public bool waitForInput;
    public Vector2 dialogueBoxPosition;

    private DialogueReceiver receiver;
    private PlayableDirector director;
    private bool clipPlayed = false; 

    public override void OnGraphStart(Playable playable)
    {
        receiver = Object.FindFirstObjectByType<DialogueReceiver>();
        director = playable.GetGraph().GetResolver() as PlayableDirector;
    }

    public override void OnBehaviourPlay(Playable playable, FrameData info)
    {
        if (receiver == null) return;

        clipPlayed = true; 
        receiver.StartDialogueAnimation(); // LIGA o 'Update' de animação
        
        if (director != null)
        {
            director.playableGraph.GetRootPlayable(0).SetSpeed(0f); // Pausa
        }
        
        receiver.SetDialogueBoxPosition(dialogueBoxPosition);
        receiver.StartCoroutine(PlayDialogue(playable));
    }

    private System.Collections.IEnumerator PlayDialogue(Playable playable)
    {
        // Esta corrotina agora SÓ lida com as linhas de texto
        foreach (DialogueLine line in dialogueLines)
        {
            yield return receiver.StartCoroutine(receiver.DisplayString(line, secondsBetweenCharacters));

            if (waitForInput)
            {
                yield return receiver.StartCoroutine(receiver.WaitForPlayerInput());
            }
        }
        
        // Despausa a timeline
        if (director != null && director.playableGraph.IsValid())
        {
            director.playableGraph.GetRootPlayable(0).SetSpeed(1f);
        }
        
        // (Nota: O 'StopDialogueAnimation' foi movido para OnBehaviourPause
        // para garantir que ele é chamado mesmo se o clip for interrompido)
    }
    
    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        // OnPause é chamado SEMPRE que o clip termina ou é interrompido
        if (receiver == null || !clipPlayed) return;

        // DESLIGA o 'Update' de animação e limpa tudo
        receiver.StopDialogueAnimation(); 
        clipPlayed = false;
    }
}