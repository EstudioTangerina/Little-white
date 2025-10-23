// Arquivo: DialoguePlayableAssetEditor.cs

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialoguePlayableAsset))]
public class DialoguePlayableAssetEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Desenha o inspector padrão
        base.OnInspectorGUI();

        DialoguePlayableAsset asset = (DialoguePlayableAsset)target;

        if (GUILayout.Button("Add New Line"))
        {
            // --- MODIFICADO ---
            // Adiciona um novo objeto DialogueLine() em vez de uma string
            asset.dialogueLines.Add(new DialogueLine());
            // -------------------
        }
    }
}