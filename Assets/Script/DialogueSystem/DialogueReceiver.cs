// Arquivo: DialogueReceiver.cs
// (VERSÃO COMPLETA com Áudio + Indicador de "Próximo")

using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq; 

[System.Serializable]
public class CharacterProfile
{
    public CharacterID character;
    public Color color = Color.white;
    public AudioClip blipSound; 
}

public class DialogueReceiver : MonoBehaviour
{
    [Header("Componentes de UI")]
    public TextMeshProUGUI dialogueText;
    public RectTransform dialogueBoxTransform;
    public GameObject nextIndicator; // Arraste a sua Seta/Ícone para aqui
    
    [Header("Configurações de Input")]
    public KeyCode continueKey = KeyCode.Space;

    [Header("Configurações de Áudio")]
    public AudioSource dialogueAudioSource; 
    public AudioClip defaultBlipSound;      
    public bool stopSoundOnPunctuation = true; 
    
    [Header("Perfis dos Personagens")]
    public List<CharacterProfile> characterProfiles; 
    
    // --- Dicionários de Cache ---
    private Dictionary<CharacterID, Color> colorMap;
    private Dictionary<CharacterID, AudioClip> soundMap; 
    
    // --- Variáveis de Animação ---
    private int _frameCount;
    private const float WaveAmount = 0.1f;
    private const float WaveSpeed = 0.1f;
    private const float WaveSeparation = 20f;
    private const float DefaultShakeAmount = 1f;
    private readonly Dictionary<int, Vector3[]> _defaultShakeVertices = new Dictionary<int, Vector3[]>();
    
    // --- Controlo de Estado ---
    private bool isDialogueActive = false;
    

    void Awake()
    {
        InitializeMaps(); 
        if (dialogueText != null)
        {
            dialogueText.richText = true;
        }
        // Garante que o indicador começa desligado
        if (nextIndicator != null) nextIndicator.SetActive(false);
    }

    private void Update()
    {
        if (!isDialogueActive || dialogueText == null || !dialogueText.gameObject.activeInHierarchy || dialogueText.textInfo == null)
            return;
        
        var textInfo = dialogueText.textInfo;

        if (textInfo.linkInfo == null || textInfo.linkInfo.Length == 0)
        {
            if (_defaultShakeVertices.Count > 0)
            {
                RestoreAllVertices();
            }
            return; 
        }
        
        foreach (var link in dialogueText.textInfo.linkInfo)
        {
            Animate(textInfo, link);
        }
        _frameCount++;
    }
    
    public void StartDialogueAnimation()
    {
        isDialogueActive = true;
        _frameCount = 0; 
    }

    public void StopDialogueAnimation()
    {
        isDialogueActive = false;
        if (nextIndicator != null) nextIndicator.SetActive(false); // Esconde ao parar
        RestoreAllVertices();
        ClearDialogue(); 
    }
    
    public IEnumerator DisplayString(DialogueLine line, float speed)
    {
        // Esconde o indicador no início de cada linha
        if (nextIndicator != null) nextIndicator.SetActive(false);
        
        RestoreAllVertices();
        dialogueText.text = string.Empty;
        dialogueText.ForceMeshUpdate(true); 

        dialogueText.richText = true;
        InitializeMaps(); 
        
        dialogueText.text = line.text;
        Parse();
        dialogueText.ForceMeshUpdate(true); 

        // Define Cor e Som
        dialogueText.color = GetColorForCharacter(line.character);
        AudioClip soundToPlay = defaultBlipSound; 
        if (soundMap.TryGetValue(line.character, out AudioClip charSound))
        {
            soundToPlay = charSound; 
        }
        
        if (line.character == CharacterID.Narrador)
            dialogueText.fontStyle = FontStyles.Italic;
        else
            dialogueText.fontStyle = FontStyles.Normal;
        
        dialogueText.maxVisibleCharacters = 0; 
        
        int totalVisibleCharacters = dialogueText.textInfo.characterCount;
        var textInfo = dialogueText.textInfo; 
        int counter = 0;

        while (counter <= totalVisibleCharacters)
        {
            dialogueText.maxVisibleCharacters = counter;
            
            // Toca o som (lógica de áudio)
            if (counter > 0 && soundToPlay != null && dialogueAudioSource != null)
            {
                bool playSound = true;
                if (stopSoundOnPunctuation && counter - 1 < textInfo.characterInfo.Length)
                {
                    char c = textInfo.characterInfo[counter - 1].character;
                    if (char.IsWhiteSpace(c) || char.IsPunctuation(c))
                    {
                        playSound = false;
                    }
                }
                if (playSound)
                {
                    dialogueAudioSource.PlayOneShot(soundToPlay);
                }
            }
            
            counter++;
            yield return new WaitForSeconds(speed);
        }

        dialogueText.maxVisibleCharacters = totalVisibleCharacters;
        
        // MOSTRA o indicador quando o typewriter termina
        if (nextIndicator != null) nextIndicator.SetActive(true);
    }

    public IEnumerator WaitForPlayerInput()
    {
        // 1. Espera pelo primeiro clique
        while (!Input.GetKeyDown(continueKey))
        {
            yield return null;
        }

        // 2. O clique aconteceu. Verifica se o texto ainda está a aparecer
        bool isSkipping = (dialogueText.maxVisibleCharacters < dialogueText.textInfo.characterCount);
        
        // ESCONDE o indicador no primeiro clique
        if (nextIndicator != null) nextIndicator.SetActive(false);

        if (isSkipping)
        {
            // 2a. O texto ESTÁ a aparecer. Completa-o...
            dialogueText.maxVisibleCharacters = dialogueText.textInfo.characterCount;
            
            // ...e RE-MOSTRA o indicador, pois o jogador ainda precisa de clicar
            if (nextIndicator != null) nextIndicator.SetActive(true);

            // ...e agora espera por um SEGUNDO clique
            while (!Input.GetKeyDown(continueKey))
            {
                yield return null;
            }
            
            // ESCONDE o indicador no segundo clique
            if (nextIndicator != null) nextIndicator.SetActive(false);
        }

        yield return null; 
    }

    private void InitializeMaps()
    {
        if (colorMap != null) return; 
        
        colorMap = new Dictionary<CharacterID, Color>();
        soundMap = new Dictionary<CharacterID, AudioClip>(); 
        
        if (characterProfiles == null) 
        {
            characterProfiles = new List<CharacterProfile>();
        }
        
        foreach (var profile in characterProfiles)
        {
            if (!colorMap.ContainsKey(profile.character))
            {
                colorMap.Add(profile.character, profile.color);
            }
            if (!soundMap.ContainsKey(profile.character) && profile.blipSound != null)
            {
                soundMap.Add(profile.character, profile.blipSound);
            }
        }
    }
    
    private Color GetColorForCharacter(CharacterID id)
    {
        if (colorMap == null)
            InitializeMaps();
        if (colorMap.TryGetValue(id, out Color color))
            return color;
        return Color.white;
    }

    public void ClearDialogue()
    {
        dialogueText.color = Color.white;
        dialogueText.text = string.Empty;
        dialogueText.maxVisibleCharacters = 99999;
    }
    
    public void SetDialogueBoxPosition(Vector2 position)
    {
        if (dialogueBoxTransform != null)
        {
            dialogueBoxTransform.anchoredPosition = position;
        }
    }

    // --- O resto do código (Parse, Animate, Shake, etc.) ---

    private void Parse()
    {
        var inputText = dialogueText.text;
        const string re1 = "(<)";
        const string re2 = "(shake|wave)"; 
        const string re3 = "(=)";
        const string re4 = "([+-]?\\d*\\.\\d+)(?![-+0-9\\.])";
        const string re5 = "(>)";
        const string re6 = "(</)";
        inputText = Regex.Replace(inputText, re1 + re2 + re3 + re4 + re5, "<link=$2|$4>");
        inputText = Regex.Replace(inputText, re1 + re2 + re5, "<link=$2>");
        inputText = Regex.Replace(inputText, re6 + re2 + re5, "</link>");
        dialogueText.text = inputText;
    }

    private void Animate(TMP_TextInfo textInfo, TMP_LinkInfo link)
    {
        var type = link.GetLinkID();
        var start = link.linkTextfirstCharacterIndex;
        var end = link.linkTextfirstCharacterIndex + link.linkTextLength;
        for (var i = start; i < end; i++)
        {
            if (i >= dialogueText.maxVisibleCharacters) break;
            if (!textInfo.characterInfo[i].isVisible) continue;

            var materialIndex = textInfo.characterInfo[i].materialReferenceIndex;
            var vertexIndex = textInfo.characterInfo[i].vertexIndex;
            var destinationVertices = textInfo.meshInfo[materialIndex].vertices;

            if (type == "wave")
            {
                Wave(destinationVertices, vertexIndex);
            }
            else if (type.Contains("shake"))
            {
                Shake(destinationVertices, vertexIndex, ShakeAmount(type));
            }
            
            textInfo.meshInfo[materialIndex].mesh.vertices = destinationVertices;
            dialogueText.UpdateGeometry(textInfo.meshInfo[materialIndex].mesh, materialIndex);
        }
    }
    
    private void Wave(IList<Vector3> destinationVertices, int vertexIndex)
    {
        for (byte corner = 0; corner < 4; corner++)
        {
            var offset = WaveVector(WaveAmount, _frameCount * WaveSpeed + destinationVertices[vertexIndex + corner].x / WaveSeparation);
            destinationVertices[vertexIndex + corner] += offset;
        }
    }
    
    private void Shake(IList<Vector3> destinationVertices, int vertexIndex, float shakeAmount)
    {
        if (!_defaultShakeVertices.ContainsKey(vertexIndex))
        {
            var originalVerts = new Vector3[4];
            for (byte corner = 0; corner < 4; corner++)
            {
                originalVerts[corner] = destinationVertices[vertexIndex + corner];
            }
            _defaultShakeVertices.Add(vertexIndex, originalVerts);
        }

        var offset = ShakeVector(shakeAmount);
        
        var defaults = _defaultShakeVertices[vertexIndex];
        for (byte corner = 0; corner < 4; corner++)
        {
            destinationVertices[vertexIndex + corner] = defaults[corner] + offset;
        }
    }
    
    private void RestoreAllVertices()
    {
        if (dialogueText.textInfo == null || _defaultShakeVertices.Count == 0) return;
        
        var textInfo = dialogueText.textInfo;

        foreach (var entry in _defaultShakeVertices)
        {
            int vertexIndex = entry.Key;
            Vector3[] defaultVerts = entry.Value;

            if (vertexIndex >= textInfo.characterCount) continue;
            var charInfo = textInfo.characterInfo[vertexIndex];
            if (!charInfo.isVisible) continue;

            var materialIndex = charInfo.materialReferenceIndex;
            if(materialIndex >= textInfo.meshInfo.Length) continue;
            
            var destinationVertices = textInfo.meshInfo[materialIndex].vertices;

            for (byte corner = 0; corner < 4; corner++)
            {
                destinationVertices[vertexIndex + corner] = defaultVerts[corner];
            }
            
            dialogueText.UpdateGeometry(textInfo.meshInfo[materialIndex].mesh, materialIndex);
        }
        
        _defaultShakeVertices.Clear();
    }
    
    private static float ShakeAmount(string shake)
    {
        if (shake == "shake") return DefaultShakeAmount;
        var regex = new Regex("(shake\\|)([+-]?\\d*\\.\\d+)(?![-+0-9\\.])", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        var match = regex.Match(shake);
        if (!match.Success) return DefaultShakeAmount;
        var intString = match.Groups[2].ToString();
        var hasInt = float.TryParse(intString, out var number);
        return !hasInt ? DefaultShakeAmount : number;
    }
    
    private static Vector3 WaveVector(float amount, float time)
    {
        return new Vector3(0, Mathf.Sin(time) * amount);
    }

    private static Vector3 ShakeVector(float amount)
    {
        return new Vector3(Random.Range(-amount, amount), Random.Range(-amount, amount));
    }
}