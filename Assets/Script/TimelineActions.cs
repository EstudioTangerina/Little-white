// Arquivo: TimelineActions.cs
// (Pode adicionar este script ao seu objeto 'TimelineCutscene')

using UnityEngine;
using UnityEngine.SceneManagement;

public class TimelineActions : MonoBehaviour
{
    // Esta é a função que o Signal vai chamar
    public void LoadScene(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            Debug.Log("Signal recebido! Carregando cena: " + sceneName);
            SceneManager.LoadScene(sceneName);
        }
    }
}