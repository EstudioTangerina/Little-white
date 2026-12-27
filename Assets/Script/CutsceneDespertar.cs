using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DG.Tweening;

// Cutscene de abertura da "Casa da Silvia":
// Elara dorme na cama do Quarto, acorda, se assusta com a exclamação (!),
// pula da cama, a câmera abre para a visão da casa inteira, os botões de
// movimento (Walk Indicator) aparecem e o controle da Elara é liberado.
public class CutsceneDespertar : MonoBehaviour
{
    [Header("Elara")]
    public Transform elara;
    public SpriteRenderer elaraRenderer;
    public Animator elaraAnimator;
    public Rigidbody2D elaraRigidbody;
    public ElaraScript elaraScript;
    public PlayerInput elaraInput;

    [Header("Sprites da Elara")]
    public Sprite sleepingHead;   // cabeca com olhos fechados, deitada no travesseiro
    public Sprite halfAwakeHead;  // olhos meio abertos
    public Sprite awakeHead;      // olhos abertos
    public Sprite fullBodySprite; // corpo inteiro (idle) usado ao pular da cama

    [Header("Posicoes")]
    [Tooltip("Posicao da base da cabeca deitada no travesseiro (mundo).")]
    public Vector3 bedPosition = new Vector3(-3.42f, 5.34f, 0f);
    [Tooltip("Onde a Elara pousa ao pular da cama (tambem e onde o controle comeca).")]
    public Vector3 landPosition = new Vector3(-3.12f, 5.14f, 0f);
    [Tooltip("Diferenca entre o pivo do corpo inteiro e a base da cabeca cortada (deitada).")]
    public float bedHeadToBodyOffset = 0.05f;
    public float jumpPower = 0.22f;
    public float jumpDuration = 0.55f;

    [Header("Exclamacao")]
    public GameObject exclamationMark;
    public Vector3 exclamationOffset = new Vector3(0f, 0.20f, 0f);
    public float exclamationPopDuration = 0.14f;
    public float exclamationHold = 0.5f;
    public float exclamationFadeDuration = 0.3f;
    public float startleHopPower = 0.022f;
    public float startleHopDuration = 0.22f;
    public float startleShiverDuration = 0.28f;
    public float startleShiverStrength = 0.022f;

    [Header("UI")]
    public Image fadeImage;             // Panel (preto) usado no fade de abertura
    public GameObject walkIndicator;    // Walk Indicator (A/D/W/S)
    public CanvasGroup walkIndicatorGroup;

    [Header("Ordem de desenho")]
    public int inBedSortingOrder = 5;   // acima dos moveis altos (4) e abaixo do Frame_1 (6)
    public int jumpSortingOrder = 8;    // acima de tudo durante o pulo para fora da cama

    [Header("Tempos")]
    public float fadeInDuration = 1.1f;
    public float sleepBeat = 0.8f;
    public float halfAwakeDuration = 0.16f;
    public float wakeBeat = 0.45f;
    public float landBeat = 0.4f;
    public float controlsFadeDuration = 0.6f;
    public float controlsDelay = 0.3f;

    private Vector3 _elaraBaseScale = Vector3.one;
    private Vector3 _exclamationBaseScale = Vector3.one;
    private int _elaraBaseOrder;
    private Coroutine _routine;
    private bool _finished;

    public bool Finished { get { return _finished; } }

    private void Awake()
    {
        if (elara != null) _elaraBaseScale = elara.localScale;
        if (exclamationMark != null) _exclamationBaseScale = exclamationMark.transform.localScale;
        if (elaraRenderer != null) _elaraBaseOrder = elaraRenderer.sortingOrder;
    }

    private void Start()
    {
        if (!PrepareCutscene())
        {
            enabled = false;
            return;
        }

        _routine = StartCoroutine(RunCutscene());
    }

    private bool PrepareCutscene()
    {
        if (elara == null || elaraRenderer == null || elaraAnimator == null || elaraScript == null ||
            exclamationMark == null || walkIndicator == null || fadeImage == null)
        {
            Debug.LogWarning("[CutsceneDespertar] Referencias faltando; a cutscene nao sera executada.");
            return false;
        }

        _finished = false;

        // --- Elara deitada na cama ---
        elaraScript.enabled = false;
        if (elaraInput != null) elaraInput.enabled = false;
        elaraAnimator.enabled = false;
        elara.DOKill();
        elara.localScale = _elaraBaseScale;
        elara.position = bedPosition;
        elaraRenderer.DOKill();
        elaraRenderer.sprite = sleepingHead;
        elaraRenderer.flipX = false;
        elaraRenderer.color = Color.white;
        elaraRenderer.sortingOrder = inBedSortingOrder;
        if (elaraRigidbody != null)
        {
            elaraRigidbody.simulated = false;
            elaraRigidbody.linearVelocity = Vector2.zero;
            elaraRigidbody.angularVelocity = 0f;
            elaraRigidbody.position = bedPosition;
        }

        // --- Exclamacao escondida ---
        NeutralizeDOTweenAnimations(exclamationMark);
        exclamationMark.SetActive(false);
        exclamationMark.transform.DOKill();
        exclamationMark.transform.localScale = _exclamationBaseScale;
        exclamationMark.transform.position = bedPosition + exclamationOffset;
        SpriteRenderer exRenderer = exclamationMark.GetComponent<SpriteRenderer>();
        if (exRenderer != null)
        {
            exRenderer.DOKill();
            exRenderer.color = Color.white;
        }

        // --- Walk Indicator escondido ---
        walkIndicator.transform.DOKill();
        walkIndicator.transform.localScale = Vector3.one;
        walkIndicator.SetActive(false);
        if (walkIndicatorGroup != null)
        {
            walkIndicatorGroup.DOKill();
            walkIndicatorGroup.alpha = 0f;
        }

        // --- Fade de abertura comeca preto ---
        NeutralizeDOTweenAnimations(fadeImage.gameObject);
        fadeImage.DOKill();
        fadeImage.raycastTarget = false;
        fadeImage.color = new Color(0f, 0f, 0f, 1f);
        fadeImage.gameObject.SetActive(true);

        return true;
    }

    private IEnumerator RunCutscene()
    {
        // 1) Fade de abertura: preto -> quarto (Elara dormindo)
        Tween fadeTween = fadeImage.DOFade(0f, fadeInDuration).SetEase(Ease.InOutQuad);
        yield return fadeTween.WaitForCompletion();
        fadeImage.gameObject.SetActive(false);

        // Respiracao enquanto dorme
        elara.DOMoveY(bedPosition.y + 0.008f, 1.1f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);

        yield return new WaitForSeconds(sleepBeat);

        // 2) Acordando: olhos meio abertos -> abertos -> cabeca levanta um pouco
        elara.DOKill();
        elara.position = bedPosition;
        elaraRenderer.sprite = halfAwakeHead;
        yield return new WaitForSeconds(halfAwakeDuration);

        elaraRenderer.sprite = awakeHead;
        elara.DOMoveY(bedPosition.y + 0.012f, 0.25f).SetEase(Ease.OutQuad);
        yield return new WaitForSeconds(wakeBeat);

        // 3) Sobressalto na cama + exclamacao (!)
        elara.DOKill();
        Vector3 exPos = new Vector3(bedPosition.x, bedPosition.y + 0.012f, exclamationMark.transform.position.z) + exclamationOffset;
        exclamationMark.transform.DOKill();
        exclamationMark.transform.position = exPos;
        exclamationMark.transform.localScale = Vector3.zero;
        exclamationMark.SetActive(true);
        exclamationMark.transform.DOScale(_exclamationBaseScale * 1.25f, exclamationPopDuration).SetEase(Ease.OutBack)
            .OnComplete(() =>
            {
                if (exclamationMark != null)
                {
                    exclamationMark.transform.DOScale(_exclamationBaseScale, 0.22f).SetEase(Ease.OutQuad);
                }
            });

        // Sobressalto sutil: pulinho curto (quase um sob pulo) + leve esticada + tremor ao pousar
        Vector3 startleTarget = new Vector3(bedPosition.x, bedPosition.y + 0.012f, elara.position.z);
        elara.DOJump(startleTarget, startleHopPower, 1, startleHopDuration).SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                if (elara == null) return;
                elara.DOShakePosition(startleShiverDuration, startleShiverStrength, 10, 70f, false, true).SetEase(Ease.OutQuad);
            });
        DG.Tweening.Sequence stretch = DOTween.Sequence();
        stretch.Append(elara.DOScale(new Vector3(_elaraBaseScale.x * 0.95f, _elaraBaseScale.y * 1.06f, _elaraBaseScale.z), 0.07f).SetEase(Ease.OutQuad));
        stretch.Append(elara.DOScale(_elaraBaseScale, 0.15f).SetEase(Ease.OutQuad));
        yield return new WaitForSeconds(startleHopDuration + exclamationHold);

        // 4) Pulo para fora da cama (corpo inteiro)
        exclamationMark.transform.DOKill();
        SpriteRenderer exSr = exclamationMark.GetComponent<SpriteRenderer>();
        if (exSr != null)
        {
            exSr.DOKill();
            exSr.DOFade(0f, exclamationFadeDuration).SetEase(Ease.InQuad);
        }
        exclamationMark.transform.DOMoveY(exclamationMark.transform.position.y + 0.05f, exclamationFadeDuration).SetEase(Ease.OutQuad);

        elara.DOKill();
        elara.localScale = _elaraBaseScale;
        elara.position = new Vector3(bedPosition.x, bedPosition.y + bedHeadToBodyOffset, elara.position.z);
        elaraRenderer.sprite = fullBodySprite;
        elaraRenderer.sortingOrder = jumpSortingOrder; // na frente da cama durante o pulo

        elara.DOJump(landPosition, jumpPower, 1, jumpDuration).SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                if (elara == null) return;
                elaraRenderer.sortingOrder = _elaraBaseOrder;
                elara.DOPunchScale(new Vector3(0.16f, -0.2f, 0f), 0.3f, 8, 0.7f);
            });

        yield return new WaitForSeconds(jumpDuration);

        if (exclamationMark != null) exclamationMark.SetActive(false);
        yield return new WaitForSeconds(landBeat);

        // 5) Botoes de movimento (a camera permanece no Quarto)
        walkIndicator.transform.DOKill();
        if (walkIndicatorGroup != null)
        {
            walkIndicatorGroup.DOKill();
            walkIndicatorGroup.alpha = 0f;
        }
        walkIndicator.transform.localScale = Vector3.one * 0.95f;
        walkIndicator.SetActive(true);
        walkIndicator.transform.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack);
        if (walkIndicatorGroup != null)
        {
            walkIndicatorGroup.DOFade(1f, controlsFadeDuration).SetEase(Ease.OutQuad);
        }

        yield return new WaitForSeconds(controlsDelay);

        // 6) Libera o controle da Elara
        EnableControl();
        _finished = true;
    }

    private void EnableControl()
    {
        elara.DOKill();
        elaraRenderer.DOKill();
        elara.localScale = _elaraBaseScale;
        elara.position = landPosition;
        elaraRenderer.sortingOrder = _elaraBaseOrder;
        elaraRenderer.color = Color.white;
        elaraRenderer.flipX = false;

        if (elaraRigidbody != null)
        {
            elaraRigidbody.position = landPosition;
            elaraRigidbody.linearVelocity = Vector2.zero;
            elaraRigidbody.angularVelocity = 0f;
            elaraRigidbody.simulated = true;
        }
        Physics2D.SyncTransforms();

        elaraAnimator.enabled = true;
        elaraScript.enabled = true;
        if (elaraInput != null) elaraInput.enabled = true;
    }

    private static void NeutralizeDOTweenAnimations(GameObject go)
    {
        if (go == null) return;
        DOTweenAnimation[] animations = go.GetComponents<DOTweenAnimation>();
        for (int i = 0; i < animations.Length; i++)
        {
            DOTweenAnimation anim = animations[i];
            if (anim == null) continue;
            anim.isActive = false;
            anim.DOKill();
        }
    }

    private void OnDestroy()
    {
        if (_routine != null) StopCoroutine(_routine);
        if (elara != null) elara.DOKill();
        if (elaraRenderer != null) elaraRenderer.DOKill();
        if (exclamationMark != null)
        {
            exclamationMark.transform.DOKill();
            SpriteRenderer sr = exclamationMark.GetComponent<SpriteRenderer>();
            if (sr != null) sr.DOKill();
        }
        if (fadeImage != null) fadeImage.DOKill();
        if (walkIndicator != null) walkIndicator.transform.DOKill();
        if (walkIndicatorGroup != null) walkIndicatorGroup.DOKill();
    }
}
