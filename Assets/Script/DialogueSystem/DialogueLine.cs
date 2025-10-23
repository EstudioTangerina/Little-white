// Arquivo: DialogueLine.cs
// (Modifique o arquivo que você já tem)

[System.Serializable]
public class DialogueLine
{
    // --- MODIFICADO ---
    // Trocamos 'string speaker' por 'CharacterID character'
    // Isso vai lhe dar um dropdown no Inspector!
    public CharacterID character; 
    
    public string text;
}