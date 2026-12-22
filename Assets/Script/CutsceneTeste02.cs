using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

// Cutscene "Primeira Cena / Teste 02" (horizontal)
// Silvia (silhueta preta) entra por baixo, andando até ficar visível.
// Ao ver a Elara, se assusta: "!" + pulinho (DOTween).
// Depois anda em direção à Elara e a tela faz fade para preto.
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
    public float exclamationPopDuration = 0.18f;
    public float exclamationHold = 0.25f;
    public float hopHeight = 0.10f;
    public float hopDuration = 0.28f;
    public float fadeDelay = 0.35f;   // após chegar perto da Elara
    public float fadeDuration = 1.0f;

    [Header("Fade para preto (tela)")]
    public Image fadeImage;

    [Header("Música (opcional)")]
    public AudioSource musicSource;
    public AudioClip musicClip;
    [Range(0f, 1f)] public float musicVolume = 0.20f;
    public float musicFadeIn = 1.2f;

    [Header("UI (opcional)")]
    public TextMeshProUGUI hintText;
    public bool allowRestart = true;
    public KeyCode restartKey = KeyCode.R;

    private const string HintPlaying = "R: reiniciar cutscene";
    private const string HintEnded = "Tela preta - R: reiniciar";

    private enum Stage { Intro, Entering, React, Approaching, WaitingFade, Fading, Ended }
    private Stage _stage = Stage.Intro;
    private float _timer;
    private float _stepTimer;
    private Vector3 _exclamationBaseScale = Vector3.one;
    private Sequence _reactSequence;
    private Vector3 _approachTarget;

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
    }

    private void Start()
    {
        Begin();
    }

    public void Begin()
    {
        KillTweens();

        _stage = Stage.Intro;
        _timer = 0f;
        _stepTimer = 0f;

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
    }

    private void UpdateMoveTowards(Vector3 target, float speed, float dt, bool isEntering)
    {
        if (silvia == null) return;

        Vector3 pos = silvia.position;
        Vector3 next = Vector3.MoveTowards(pos, target, speed * dt);
        // mantém Z original
        next.z = pos.z;
        silvia.position = next;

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
                SetIdleFacingTarget();
                _stage = Stage.WaitingFade;
                _timer = 0f;
            }
        }
    }

    private void StartReaction()
    {
        _stage = Stage.React;
        _timer = 0f;
        KillTweens(false); // mantém música

        // Exclamação: pop acima da cabeça
        if (exclamationMark != null)
        {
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

        // Pulinho de susto (no lugar)
        if (silvia != null)
        {
            float baseY = silvia.position.y;
            _reactSequence = DOTween.Sequence();
            _reactSequence.AppendInterval(reactDelay);
            _reactSequence.Append(silvia.DOMoveY(baseY + hopHeight, hopDuration * 0.45f).SetEase(Ease.OutQuad));
            _reactSequence.Append(silvia.DOMoveY(baseY, hopDuration * 0.55f).SetEase(Ease.InQuad));
            _reactSequence.AppendInterval(exclamationHold);
            _reactSequence.OnComplete(StartApproach);
        }
        else
        {
            StartApproach();
        }
    }

    private void StartApproach()
    {
        if (silvia == null)
        {
            _stage = Stage.WaitingFade;
            _timer = 0f;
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
    }

    private void StartFadeToBlack()
    {
        _stage = Stage.Fading;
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
        fadeImage.DOFade(1f, Mathf.Max(0.05f, fadeDuration)).SetEase(Ease.InOutQuad).OnComplete(EndCutscene);
    }

    private void EndCutscene()
    {
        _stage = Stage.Ended;
        if (hintText != null) hintText.text = HintEnded;
        if (exclamationMark != null) exclamationMark.SetActive(false);
        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = 1f;
            fadeImage.color = c;
        }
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

    private void SetIdleFacingTarget()
    {
        if (silviaAnimator == null) return;
        // ao chegar perto da Elara (acima), fica de costas/idle back ou side conforme direção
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
    }
}
