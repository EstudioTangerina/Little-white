using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// Cutscene "Primeira Cena / Teste 02" (horizontal)
// Silvia (silhueta preta) entra por baixo, andando até ficar visível.
// Procura para os lados, vê a Elara, se assusta (! + pulinho).
// Anda em direção à Elara enquanto a tela faz fade para preto.
// Com a tela preta, aparecem textos interativos (DialogueReceiver).
public class CutsceneTeste02 : MonoBehaviour
{
    [Header("Atores")]
    public Transform silvia;
    public Animator silviaAnimator;
    public SpriteRenderer silviaRenderer;
    public Transform elara; // referência (Elara já está na cena)

    [Header("Exclamação")]
    public GameObject exclamationMark;
    public Vector3 exclamationOffset = new Vector3(0f, 0.42f, 0f);

    [Header("Posições / Movimento")]
    public Vector3 enterStartPos = new Vector3(0.05f, -1.55f, 0f); // fora da câmera (embaixo)
    public Vector3 visiblePos = new Vector3(0.05f, -1.05f, 0f);    // visível na parte de baixo
    public Vector3 approachOffset = new Vector3(-0.10f, -0.30f, 0f); // para perto da Elara (offset)
    public float walkSpeed = 0.45f;
    public float approachSpeed = 0.55f;

    [Header("Tempos")]
    public float startDelay = 0.6f;
    public float reactDelay = 0.15f;
    public float searchStepDistance = 0.22f; // quanto anda para cada lado ao procurar
    public float searchWalkSpeed = 0.35f;    // velocidade ao procurar
    public float searchPause = 0.12f;        // pausa entre os movimentos de procura
    public float lookSideDuration = 0.35f;   // (legado) tempo olhando para cada lado
    public float lookFrontPause = 0.12f;    // pausa antes do susto
    public float exclamationPopDuration = 0.18f;
    public float exclamationHold = 0.25f;
    public float hopHeight = 0.10f;
    public float hopDuration = 0.28f;
    public float fadeDelay = 0.35f;   // (legado) pausa antes do fade
    public float fadeDuration = 1.0f;

    [Header("Fade para preto (tela)")]
    public Image fadeImage;

    [Header("Diálogo pós-fade")]
    public DialogueReceiver dialogueReceiver;
    public CanvasGroup dialogueGroup;
    public float dialogueStartDelay = 0.4f;
    public float secondsBetweenCharacters = 0.03f;
    public List<DialogueLine> dialogueLines = new List<DialogueLine>();

        [Header("Música (opcional)")]
    public AudioSource musicSource;
    public AudioClip musicClip;
    [Range(0f, 1f)] public float musicVolume = 0.20f;
    public float musicFadeIn = 1.2f;

    [Header("SFX (opcional)")]
    public AudioSource sfxSource;
    public AudioClip[] footstepClips;
    [Range(0f, 1f)] public float footstepVolume = 0.45f;
    public float footstepInterval = 0.32f;
    public AudioClip scareClip;
    [Range(0f, 1f)] public float scareVolume = 0.85f;

    [Header("UI (opcional)")]
    public TextMeshProUGUI hintText;
    public bool allowRestart = true;
    public KeyCode restartKey = KeyCode.R;

    [Header("Cena seguinte")]
    public string nextSceneName = "Casa da Silvia";
    public float nextSceneDelay = 0.2f;

    private const string HintPlaying = "R: reiniciar cutscene";
    private const string HintDialogue = "ESPAÇO: mostrar tudo / avançar   ·   R: reiniciar";
    private const string HintEnded = "Fim   ·   R: reiniciar";

    private enum Stage { Intro, Entering, React, Approaching, WaitingFade, Fading, Dialogue, Ended }
    private Stage _stage = Stage.Intro;
    private float _timer;
    private Vector3 _exclamationBaseScale = Vector3.one;
    private Sequence _reactSequence;
    private Vector3 _approachTarget;
    private bool _fadeStarted;
    private Coroutine _dialogueRoutine;
    private float _stepTimer;

    private void Awake()
    {
        if (silvia == null)
        {
            GameObject s = GameObject.Find("Silvia");
            if (s != null) silvia = s.transform;
        }
        if (silvia != null)
        {
            if (silviaAnimator == null) silviaAnimator = silvia.GetComponent<Animator>();
            if (silviaRenderer == null) silviaRenderer = silvia.GetComponent<SpriteRenderer>();
        }
        if (elara == null)
        {
            GameObject e = GameObject.Find("Elara");
            if (e != null) elara = e.transform;
        }

        if (exclamationMark != null)
        {
            _exclamationBaseScale = exclamationMark.transform.localScale;
            exclamationMark.SetActive(false);
        }

        if (musicSource != null)
        {
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            if (musicClip == null) musicClip = musicSource.clip;
            else if (musicSource.clip == null) musicSource.clip = musicClip;
        }

        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
            fadeImage.gameObject.SetActive(true);
        }

        EnsureDefaultDialogueLines();
    }

    private void Start()
    {
        Begin();
    }

    public void Begin()
    {
        KillTweens();

        if (_dialogueRoutine != null)
        {
            StopCoroutine(_dialogueRoutine);
            _dialogueRoutine = null;
        }

        _stage = Stage.Intro;
        _timer = 0f;
        _stepTimer = 0f;
        _fadeStarted = false;

        // Silvia começa fora da tela (embaixo), silhueta preta
        if (silvia != null)
        {
            silvia.position = enterStartPos;
        }
        if (silviaRenderer != null)
        {
            silviaRenderer.color = Color.black;
            silviaRenderer.flipX = false;
        }
        SetIdleFront();

        // Exclamação escondida
        if (exclamationMark != null)
        {
            exclamationMark.SetActive(false);
            exclamationMark.transform.localScale = _exclamationBaseScale;
            PositionExclamation();
        }

        // Fade transparente
        if (fadeImage != null)
        {
            fadeImage.DOKill();
            Color c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
            fadeImage.gameObject.SetActive(true);
        }

        // Diálogo escondido
        if (dialogueReceiver != null)
        {
            dialogueReceiver.StopDialogueAnimation();
        }
        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = 0f;
            dialogueGroup.blocksRaycasts = false;
        }

        if (hintText != null) hintText.text = HintPlaying;

        // Música
        if (musicSource != null && musicClip != null)
        {
            musicSource.Stop();
            musicSource.clip = musicClip;
            musicSource.loop = true;
            musicSource.volume = 0f;
            musicSource.Play();
            musicSource.DOFade(musicVolume, Mathf.Max(0.05f, musicFadeIn)).SetEase(Ease.OutQuad);
        }
    }

    private void Update()
    {
        if (allowRestart && Input.GetKeyDown(restartKey))
        {
            Begin();
            return;
        }

        float dt = Time.deltaTime;
        UpdateExclamationPosition();

        switch (_stage)
        {
            case Stage.Intro:
                _timer += dt;
                if (_timer >= startDelay)
                {
                    StartEntering();
                }
                break;

            case Stage.Entering:
                UpdateMoveTowards(visiblePos, walkSpeed, dt, true);
                break;

            case Stage.React:
                // controlado pela Sequence do DOTween
                break;

            case Stage.Approaching:
                UpdateMoveTowards(_approachTarget, approachSpeed, dt, false);
                break;

            case Stage.WaitingFade:
                _timer += dt;
                if (_timer >= fadeDelay)
                {
                    StartFadeToBlack();
                }
                break;
        }
    }

    private void StartEntering()
    {
        _stage = Stage.Entering;
        PlayWalkForDirection(visiblePos - (silvia != null ? silvia.position : enterStartPos));
        _stepTimer = 0f;
        TickFootsteps(0f);
    }

    private void UpdateMoveTowards(Vector3 target, float speed, float dt, bool isEntering)
    {
        if (silvia == null) return;

        Vector3 pos = silvia.position;
        Vector3 next = Vector3.MoveTowards(pos, target, speed * dt);
        next.z = pos.z;
        silvia.position = next;
        TickFootsteps(dt);

        if (Vector3.Distance(new Vector3(silvia.position.x, silvia.position.y, 0f), new Vector3(target.x, target.y, 0f)) <= 0.01f)
        {
            silvia.position = new Vector3(target.x, target.y, silvia.position.z);
            if (isEntering)
            {
                SetIdleFront();
                StartReaction();
            }
            else
            {
                // Chegou perto da Elara: para em idle; o fade já está acontecendo.
                SetIdleFacingTarget();
            }
        }
    }

    private void StartReaction()
    {
        _stage = Stage.React;
        _timer = 0f;
        KillTweens(false); // mantém música

        if (silvia == null)
        {
            StartApproach();
            return;
        }

        float baseY = silvia.position.y;
        float baseX = silvia.position.x;
        float rightX = baseX + searchStepDistance;
        float leftX = baseX - searchStepDistance;
        float stepDur = Mathf.Max(0.05f, Mathf.Abs(searchStepDistance) / Mathf.Max(0.01f, searchWalkSpeed));

        // Procura: anda um pouco para a direita, depois um pouco para a esquerda,
        // então olha para a Elara (cima) e leva o susto.
        _reactSequence = DOTween.Sequence();
        _reactSequence.AppendInterval(reactDelay);

        // Anda um pouco para a direita
        _reactSequence.AppendCallback(() => { PlaySideWalk(true); _stepTimer = 0f; TickFootsteps(0f); });
        _reactSequence.Append(silvia.DOMoveX(rightX, stepDur).SetEase(Ease.Linear).OnUpdate(() => TickFootsteps(Time.deltaTime)));
        _reactSequence.AppendCallback(() => SetSideIdle(true));
        _reactSequence.AppendInterval(searchPause);

        // Anda um pouco para a esquerda
        _reactSequence.AppendCallback(() => { PlaySideWalk(false); _stepTimer = 0f; TickFootsteps(0f); });
        _reactSequence.Append(silvia.DOMoveX(leftX, stepDur * 2f).SetEase(Ease.Linear).OnUpdate(() => TickFootsteps(Time.deltaTime)));
        _reactSequence.AppendCallback(() => SetSideIdle(false));
        _reactSequence.AppendInterval(searchPause);

        // Olha para a Elara (para cima) e dá o pulo de susto
        _reactSequence.AppendCallback(() => SetIdleBack());
        _reactSequence.AppendInterval(lookFrontPause);
        _reactSequence.AppendCallback(() =>
        {
            ShowExclamation();
            PlayScareSfx();
        });
        _reactSequence.Append(silvia.DOMoveY(baseY + hopHeight, hopDuration * 0.45f).SetEase(Ease.OutQuad));
        _reactSequence.Append(silvia.DOMoveY(baseY, hopDuration * 0.55f).SetEase(Ease.InQuad));
        _reactSequence.AppendInterval(exclamationHold);
        _reactSequence.OnComplete(StartApproach);
    }

    private void StartApproach()
    {
        if (silvia == null)
        {
            StartFadeToBlack();
            return;
        }

        // esconde a exclamação e segue em direção à Elara
        if (exclamationMark != null)
        {
            exclamationMark.SetActive(false);
        }

        // destino: perto da Elara
        if (elara != null)
        {
            _approachTarget = elara.position + approachOffset;
            _approachTarget.z = silvia.position.z;
        }
        else
        {
            _approachTarget = silvia.position + new Vector3(0f, 0.6f, 0f);
        }

        _stage = Stage.Approaching;
        PlayWalkForDirection(_approachTarget - silvia.position);
        _stepTimer = 0f;

        // Fade para preto enquanto anda em direção à Elara
        StartFadeToBlack();
    }

    private void StartFadeToBlack()
    {
        // pode ser chamado durante a aproximação (fade enquanto anda)
        if (_fadeStarted || _stage == Stage.Ended || _stage == Stage.Dialogue) return;
        _fadeStarted = true;
        if (fadeImage == null)
        {
            EndCutscene();
            return;
        }

        fadeImage.DOKill();
        Color c = fadeImage.color;
        c.a = 0f;
        fadeImage.color = c;
        fadeImage.gameObject.SetActive(true);
        fadeImage.DOFade(1f, Mathf.Max(0.05f, fadeDuration)).SetEase(Ease.InOutQuad).OnComplete(OnFadeComplete);
    }

    private void OnFadeComplete()
    {
        // garante preto total
        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = 1f;
            fadeImage.color = c;
        }

        if (dialogueReceiver != null && dialogueLines != null && dialogueLines.Count > 0)
        {
            if (_dialogueRoutine != null) StopCoroutine(_dialogueRoutine);
            _dialogueRoutine = StartCoroutine(RunDialogue());
        }
        else
        {
            EndCutscene();
        }
    }

    private IEnumerator RunDialogue()
    {
        _stage = Stage.Dialogue;
        if (hintText != null) hintText.text = HintDialogue;

        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = 1f;
            dialogueGroup.blocksRaycasts = true;
        }

        if (dialogueStartDelay > 0f)
        {
            yield return new WaitForSeconds(dialogueStartDelay);
        }

        dialogueReceiver.StartDialogueAnimation();
        for (int i = 0; i < dialogueLines.Count; i++)
        {
            DialogueLine line = dialogueLines[i];
            yield return StartCoroutine(dialogueReceiver.DisplayString(line, secondsBetweenCharacters));
            yield return StartCoroutine(dialogueReceiver.WaitForPlayerInput());
        }

        if (dialogueReceiver != null) dialogueReceiver.StopDialogueAnimation();
        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = 0f;
            dialogueGroup.blocksRaycasts = false;
        }

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            if (nextSceneDelay > 0f)
                yield return new WaitForSeconds(nextSceneDelay);
            SceneManager.LoadScene(nextSceneName);
            yield break;
        }

        EndCutscene();
    }

    private void EndCutscene()
    {
        _stage = Stage.Ended;
        if (dialogueReceiver != null) dialogueReceiver.StopDialogueAnimation();
        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = 0f;
            dialogueGroup.blocksRaycasts = false;
        }
        if (hintText != null) hintText.text = HintEnded;
        if (exclamationMark != null) exclamationMark.SetActive(false);
        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = 1f;
            fadeImage.color = c;
        }
    }

    private void EnsureDefaultDialogueLines()
    {
        if (dialogueLines != null && dialogueLines.Count > 0) return;

        dialogueLines = new List<DialogueLine>();

        DialogueLine l1 = new DialogueLine();
        l1.character = CharacterID.Narrador;
        l1.text = "Pessoal, encontrei uma menina... perto da Grande Árvore. Parece que está bem, mas... algo não me cheira bem.";
        dialogueLines.Add(l1);

        DialogueLine l2 = new DialogueLine();
        l2.character = CharacterID.Narrador;
        l2.text = "<color=#8B5A2B>Ela estava sozinha? E por que sua roupa está tão limpa, se ela veio da floresta? Muito estranho...</color>";
        dialogueLines.Add(l2);

        DialogueLine l3 = new DialogueLine();
        l3.character = CharacterID.Narrador;
        l3.text = "Estranho ou não, não podíamos deixá-la ali. Não com... eles tão próximos.";
        dialogueLines.Add(l3);

        DialogueLine l4 = new DialogueLine();
        l4.character = CharacterID.Narrador;
        l4.text = "<color=#D64545>ELES?! ELA PODE ESTAR COM ELES! PRECISAMOS PRENDÊ-LA, CHAMAR OS SOLDADOS DO REINO. AGORA!</color>";
        dialogueLines.Add(l4);

        DialogueLine l5 = new DialogueLine();
        l5.character = CharacterID.Narrador;
        l5.text = "<color=#6FAF6A><shake>Milia, por favor. Vamos esperar até que ela acorde... não saberemos quem ela é até que possamos perguntar.</shake></color>";
        dialogueLines.Add(l5);

        DialogueLine l6 = new DialogueLine();
        l6.character = CharacterID.Narrador;
        l6.text = "</shake>Concordo com Ofélia. Ela ficará sob minha vigilância, até que possamos entender sua situação.";
        dialogueLines.Add(l6);
    }

    private void PlayWalkForDirection(Vector3 dir)
    {
        if (silviaAnimator == null) return;

        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            if (silviaRenderer != null) silviaRenderer.flipX = dir.x < 0f;
            silviaAnimator.Play("Side Walking", 0, 0f);
        }
        else
        {
            if (silviaRenderer != null) silviaRenderer.flipX = false;
            if (dir.y >= 0f) silviaAnimator.Play("Back Walking", 0, 0f);
            else silviaAnimator.Play("Front Walk", 0, 0f);
        }
    }

    private void SetIdleFront()
    {
        if (silviaAnimator == null) return;
        if (silviaRenderer != null) silviaRenderer.flipX = false;
        silviaAnimator.Play("Front Idle", 0, 0f);
    }

    private void SetSideIdle(bool faceRight)
    {
        // Silvia: por padrão o sprite olha para a direita (flipX=false = direita, flipX=true = esquerda)
        if (silviaRenderer != null) silviaRenderer.flipX = !faceRight;
        if (silviaAnimator != null) silviaAnimator.Play("Side Idle", 0, 0f);
    }

    private void PlaySideWalk(bool faceRight)
    {
        // Silvia: por padrão o sprite olha para a direita (flipX=false = direita, flipX=true = esquerda)
        if (silviaRenderer != null) silviaRenderer.flipX = !faceRight;
        if (silviaAnimator != null) silviaAnimator.Play("Side Walking", 0, 0f);
    }

    private void SetIdleBack()
    {
        if (silviaRenderer != null) silviaRenderer.flipX = false;
        if (silviaAnimator != null) silviaAnimator.Play("Back Idle", 0, 0f);
    }

    private void ShowExclamation()
    {
        if (exclamationMark == null) return;
        PositionExclamation();
        exclamationMark.transform.localScale = Vector3.zero;
        exclamationMark.SetActive(true);
        exclamationMark.transform.DOScale(_exclamationBaseScale * 1.15f, exclamationPopDuration)
            .SetEase(Ease.OutBack)
            .OnComplete(() =>
            {
                if (exclamationMark != null)
                {
                    exclamationMark.transform.DOScale(_exclamationBaseScale, 0.08f).SetEase(Ease.OutQuad);
                }
            });
    }

    private void SetIdleFacingTarget()
    {
        if (silviaAnimator == null) return;
        Vector3 dir = _approachTarget - (silvia != null ? silvia.position : _approachTarget);
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            if (silviaRenderer != null) silviaRenderer.flipX = dir.x < 0f;
            silviaAnimator.Play("Side Idle", 0, 0f);
        }
        else
        {
            if (silviaRenderer != null) silviaRenderer.flipX = false;
            if (dir.y >= 0f) silviaAnimator.Play("Back Idle", 0, 0f);
            else silviaAnimator.Play("Front Idle", 0, 0f);
        }
    }

    private void PositionExclamation()
    {
        if (exclamationMark == null || silvia == null) return;
        exclamationMark.transform.position = silvia.position + exclamationOffset;
    }

    private void UpdateExclamationPosition()
    {
        if (exclamationMark != null && exclamationMark.activeSelf)
        {
            PositionExclamation();
        }
    }

    private void TickFootsteps(float dt)
    {
        if (sfxSource == null || footstepClips == null || footstepClips.Length == 0) return;
        _stepTimer -= dt;
        if (_stepTimer > 0f) return;

        int idx = Random.Range(0, footstepClips.Length);
        AudioClip clip = footstepClips[idx];
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip, footstepVolume);
        }
        _stepTimer = Mathf.Max(0.05f, footstepInterval);
    }

    private void PlayScareSfx()
    {
        if (sfxSource == null || scareClip == null) return;
        sfxSource.PlayOneShot(scareClip, scareVolume);
    }

    private void KillTweens(bool killMusic = true)
    {
        if (_reactSequence != null)
        {
            _reactSequence.Kill();
            _reactSequence = null;
        }
        if (silvia != null) silvia.DOKill();
        if (exclamationMark != null)
        {
            exclamationMark.transform.DOKill();
            SpriteRenderer exSr = exclamationMark.GetComponent<SpriteRenderer>();
            if (exSr != null) exSr.DOKill();
        }
        if (fadeImage != null) fadeImage.DOKill();
        if (killMusic && musicSource != null) musicSource.DOKill();
        _stepTimer = 0f;
    }
}
