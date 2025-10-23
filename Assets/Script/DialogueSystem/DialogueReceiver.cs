// Arquivo: DialogueReceiver.cs
// (VERSÃO FINAL COM ÁUDIO POR PERSONAGEM)

using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq; 

// --- MODIFICADO (Passo 1) ---
[System.Serializable]
public class CharacterProfile // Renomeado de CharacterColor
{
    public CharacterID character;
    public Color color = Color.white;
    public AudioClip blipSound; // Novo campo para o som
}

public class DialogueReceiver : MonoBehaviour
{
    public TextMeshProUGUI dialogueText;
    public KeyCode continueKey = KeyCode.Space;
    public RectTransform dialogueBoxTransform;
    
    // --- MODIFICADO (Passo 1) ---
    // Renomeado para 'characterProfiles' para fazer mais sentido
    public List<CharacterProfile> characterProfiles; 

    // --- VARIÁVEIS DE ÁUDIO (NOVAS) ---
    public AudioSource dialogueAudioSource; // Arraste o seu AudioSource para aqui
    public AudioClip defaultBlipSound;      // Um som "blip" padrão se o personagem não tiver um
    public bool stopSoundOnPunctuation = true; // Para não fazer "blip" em espaços ou vírgulas
    
    // --- Dicionários de Cache ---
    private Dictionary<CharacterID, Color> colorMap;
    private Dictionary<CharacterID, AudioClip> soundMap; // NOVO
    
    private int _frameCount;
    private const float WaveAmount = 0.1f;
    private const float WaveSpeed = 0.1f;
    private const float WaveSeparation = 20f;
    private const float DefaultShakeAmount = 1f;
    private readonly Dictionary<int, Vector3[]> _defaultShakeVertices = new Dictionary<int, Vector3[]>();
    private bool isDialogueActive = false;
    

    void Awake()
    {
        InitializeMaps(); // Renomeado de InitializeColorMap
        if (dialogueText != null)
        {
            dialogueText.richText = true;
        }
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
        RestoreAllVertices();
        ClearDialogue(); 
    }
    
    public IEnumerator DisplayString(DialogueLine line, float speed)
    {
        RestoreAllVertices();
        dialogueText.text = string.Empty;
        dialogueText.ForceMeshUpdate(true); 

        dialogueText.richText = true;
        InitializeMaps(); 
        
        dialogueText.text = line.text;
        Parse();
        dialogueText.ForceMeshUpdate(true); 

        // --- LÓGICA DE COR E SOM (MODIFICADA) ---
        dialogueText.color = GetColorForCharacter(line.character);

        AudioClip soundToPlay = defaultBlipSound; // Começa com o padrão
        if (soundMap.TryGetValue(line.character, out AudioClip charSound))
        {
            soundToPlay = charSound; // Troca pelo som específico do personagem
        }
        // ----------------------------------------
        
        if (line.character == CharacterID.Narrador)
            dialogueText.fontStyle = FontStyles.Italic;
        else
            dialogueText.fontStyle = FontStyles.Normal;
        
        dialogueText.maxVisibleCharacters = 0; 
        
        int totalVisibleCharacters = dialogueText.textInfo.characterCount;
        var textInfo = dialogueText.textInfo; // Pega a referência para o textInfo
        int counter = 0;

        while (counter <= totalVisibleCharacters)
        {
            dialogueText.maxVisibleCharacters = counter;
            
            // --- LÓGICA DE SOM (NOVA) ---
            if (counter > 0 && soundToPlay != null && dialogueAudioSource != null)
            {
                bool playSound = true;
                
                // Verifica se o caracter atual é pontuação/espaço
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
            // --- FIM DA LÓGICA DE SOM ---
            
            counter++;
            yield return new WaitForSeconds(speed);
        }

        dialogueText.maxVisibleCharacters = totalVisibleCharacters;
    }

    // --- LÓGICA DE INPUT (MODIFICADA) ---
    // (Corrigido o bug do "clique duplo")
    public IEnumerator WaitForPlayerInput()
    {
        // 1. Espera pelo primeiro clique
        while (!Input.GetKeyDown(continueKey))
        {
            yield return null;
        }

        // 2. O clique aconteceu. Verifica se o texto ainda está a aparecer
        bool isSkipping = (dialogueText.maxVisibleCharacters < dialogueText.textInfo.characterCount);

        if (isSkipping)
        {
            // 2a. O texto ESTÁ a aparecer. Completa-o...
            dialogueText.maxVisibleCharacters = dialogueText.textInfo.characterCount;
            
            // ...e agora espera por um SEGUNDO clique
            while (!Input.GetKeyDown(continueKey))
            {
                yield return null;
            }
        }

        // 2b. Se o texto JÁ ESTAVA completo, o 'if' é ignorado
        // e o primeiro clique é suficiente para avançar.
        
        yield return null; 
    }

    // --- MODIFICADO ---
    private void InitializeMaps()
    {
        if (colorMap != null) return; // Assume que se um mapa existe, o outro também
        
        colorMap = new Dictionary<CharacterID, Color>();
        soundMap = new Dictionary<CharacterID, AudioClip>(); // NOVO
        
        if (characterProfiles == null) // Nome da lista atualizado
        {
            characterProfiles = new List<CharacterProfile>();
        }

        // Popula os dois dicionários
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