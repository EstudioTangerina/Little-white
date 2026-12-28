using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;

// Cutscene da cozinha (Casa da Silvia):
// Silvia fica mexendo entre o fogao e a prateleira a direita do fogao.
// Quando a Elara entra na cozinha, Silvia fala e depois vai ate a Elara.
public class CutsceneCozinha : MonoBehaviour
{
    [System.Serializable]
    public class DialogueLine
    {
        public string speaker = "???";
        [TextArea(2, 4)] public string text;
    }

    [Header("Elara")]
    public Transform elara;
    public SpriteRenderer elaraRenderer;
    public Animator elaraAnimator;
    public Rigidbody2D elaraRigidbody;
    public ElaraScript elaraScript;
    public PlayerInput elaraInput;

    [Header("Silvia")]
    public Transform silvia;
    public SpriteRenderer silviaRenderer;
    public Animator silviaAnimator;

    [Header("Area da cozinha (gatilho)")]
    [Tooltip("A cutscene dispara quando a Elara entra nesta area (X/Y no mundo).")]
    public Vector2 triggerMin = new Vector2(-3.7f, 2.2f);
    public Vector2 triggerMax = new Vector2(-1.1f, 3.9f);

    [Header("Pontos de movimento da Silvia")]
    [Tooltip("Ponto perto do fogao (esquerda).")]
    public Vector3 stovePoint = new Vector3(-2.85f, 3.231f, 0f);
    [Tooltip("Ponto perto da prateleira a direita do fogao.")]
    public Vector3 shelfPoint = new Vector3(-2.05f, 3.231f, 0f);

    [Header("Dialogo")]
    public GameObject dialoguePanel;
    public TMP_Text dialogueNameText;
    public TMP_Text dialogueBodyText;
    public float typeSpeed = 0.03f;
    public DialogueLine[] lines = new DialogueLine[] {
        new DialogueLine { speaker = "???", text = "Ah, você acordou! Estava preocupada. Como está se sentindo?" }
    };

    [Header("Dependencias")]
    [Tooltip("Se existir, a cutscene da cozinha so dispara depois que a cutscene de despertar terminar.")]
    public CutsceneDespertar openingCutscene;

    [Header("Tempos")]
    public float moveSpeed = 0.45f;
    public float pauseAtPoint = 0.8f;
    public float lookPause = 0.35f;
    public float stopDistance = 0.09f;
    public float elaraTagSpeed = 0.6f;

    [Header("Nomes dos estados de animacao")]
    public string sideIdleState = "Side Idle";
    public string sideWalkState = "Side Walking";
    public string frontIdleState = "Front Idle";

    private Coroutine _idleRoutine;
    private bool _triggered;
    private bool _finished;

    public bool Finished { get { return _finished; } }

    private void Start()
    {
        if (silvia == null || silviaAnimator == null || silviaRenderer == null || elara == null)
        {
            enabled = false;
            return;
        }

        if (openingCutscene == null)
            openingCutscene = Object.FindFirstObjectByType<CutsceneDespertar>(FindObjectsInactive.Include);

        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        silvia.position = new Vector3(stovePoint.x, stovePoint.y, silvia.position.z);
        FaceDirection(1);
        PlayState(frontIdleState);
        _idleRoutine = StartCoroutine(IdleLoop());
    }

    private void Update()
    {
        if (_triggered || _finished || elara == null) return;
        if (openingCutscene != null && !openingCutscene.Finished) return;
        if (IsInsideTrigger(elara.position))
        {
            TriggerCutscene();
        }
    }

    private bool IsInsideTrigger(Vector3 pos)
    {
        return pos.x >= triggerMin.x && pos.x <= triggerMax.x &&
               pos.y >= triggerMin.y && pos.y <= triggerMax.y;
    }

    private void TriggerCutscene()
    {
        if (_triggered) return;
        _triggered = true;

        if (_idleRoutine != null)
        {
            StopCoroutine(_idleRoutine);
            _idleRoutine = null;
        }

        StartCoroutine(RunCutscene());
    }

    private IEnumerator IdleLoop()
    {
        // Comeca perto do fogao, olha para a prateleira e alterna entre os dois pontos.
        bool goingToShelf = true;
        while (true)
        {
            Vector3 target = goingToShelf ? shelfPoint : stovePoint;
            yield return MoveSilviaTo(target);

            PlayState(sideIdleState);
            // pequena acao de "mexer": vira para o movel e volta
            FaceToward(target.x > silvia.position.x ? target.x + 0.1f : target.x - 0.1f);
            yield return new WaitForSeconds(pauseAtPoint * 0.5f);
            FaceToward(goingToShelf ? stovePoint.x : shelfPoint.x);
            yield return new WaitForSeconds(pauseAtPoint * 0.5f);

            goingToShelf = !goingToShelf;
        }
    }

    private IEnumerator RunCutscene()
    {
        // Congela a Elara no lugar (sem travar fisica bruscamente).
        FreezeElara(true);

        // Silvia percebe a Elara: para, olha para ela.
        silvia.DOKill();
        FaceToward(elara.position.x);
        PlayState(sideIdleState);
        yield return new WaitForSeconds(lookPause);

        // 1a fala (ainda a distancia)
        yield return ShowDialogueRange(0, 1);

        // Depois da 1a fala, as duas se aproximam uma da outra.
        yield return ApproachEachOther();

        // Vira uma para a outra ao final da aproximacao.
        FaceToward(elara.position.x);
        PlayState(sideIdleState);
        FaceElaraToward(silvia.position.x);
        yield return new WaitForSeconds(0.15f);

        // 2a fala (perto uma da outra)
        if (lines != null && lines.Length > 1)
            yield return ShowDialogueRange(1, 2);

        // Depois da 2a fala, toca a animacao Tag da Elara (uma vez) e volta ao idle.
        yield return PlayElaraTag();

        // Falas seguintes (3a em diante)
        if (lines != null && lines.Length > 2)
            yield return ShowDialogueRange(2, lines.Length);

        FreezeElara(false);
        _finished = true;
    }

    private IEnumerator ShowDialogueRange(int startIndex, int endExclusive)
    {
        if (lines == null || lines.Length == 0) yield break;
        if (dialoguePanel == null || dialogueBodyText == null) yield break;
        if (startIndex < 0) startIndex = 0;
        if (endExclusive > lines.Length) endExclusive = lines.Length;
        if (startIndex >= endExclusive) yield break;

        dialoguePanel.SetActive(true);
        for (int i = startIndex; i < endExclusive; i++)
        {
            DialogueLine line = lines[i];
            if (dialogueNameText != null)
                dialogueNameText.text = line != null ? (line.speaker ?? "") : "";

            string full = line != null ? (line.text ?? "") : "";
            dialogueBodyText.text = "";

            // typewriter (rich text aware: nao revela tags caractere por caractere)
            int visible = 0;
            int total = full.Length;
            while (visible < total)
            {
                if (IsAdvancePressed())
                {
                    dialogueBodyText.text = full;
                    yield return null;
                    break;
                }

                // pula tags ricas <...> inteiras
                if (full[visible] == '<')
                {
                    int close = full.IndexOf('>', visible);
                    if (close >= 0)
                    {
                        visible = close + 1;
                        dialogueBodyText.text = full.Substring(0, visible);
                        continue;
                    }
                }

                visible++;
                dialogueBodyText.text = full.Substring(0, visible);
                yield return new WaitForSeconds(typeSpeed);
            }

            // espera input para avancar
            yield return null;
            while (!IsAdvancePressed()) yield return null;
            yield return null;
        }

        if (dialogueNameText != null) dialogueNameText.text = "";
        dialogueBodyText.text = "";
        dialoguePanel.SetActive(false);
    }

    private bool IsAdvancePressed()
    {
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
            return true;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                return true;
        }
        Mouse m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) return true;
        return false;
    }

    private Vector3 ApproachTarget()
    {
        // Fica lado a lado com a Elara (mesmo Y), parada ao lado dela.
        Vector3 target = elara.position;
        target.z = silvia.position.z;
        target.y = elara.position.y;

        float dir = Mathf.Sign(elara.position.x - silvia.position.x);
        if (dir == 0) dir = 1f;
        // fica do lado de onde veio (oposto ao lado da Elara)
        target.x = elara.position.x - dir * stopDistance;

        // limita ao alcance da cozinha
        float minX = Mathf.Min(stovePoint.x, shelfPoint.x) - 0.4f;
        float maxX = Mathf.Max(stovePoint.x, shelfPoint.x) + 0.4f;
        target.x = Mathf.Clamp(target.x, minX, maxX);
        return target;
    }

    private IEnumerator ApproachEachOther()
    {
        if (elara == null || silvia == null) yield break;

        float elaraX = elara.position.x;
        float silviaX = silvia.position.x;
        float dir = Mathf.Sign(elaraX - silviaX); // Silvia -> Elara
        if (dir == 0f) dir = 1f;

        float meetX = (elaraX + silviaX) * 0.5f;
        float gap = stopDistance;
        float silviaTargetX = meetX - dir * (gap * 0.5f);
        float elaraTargetX = meetX + dir * (gap * 0.5f);

        // limita ao alcance da cozinha
        float minX = Mathf.Min(stovePoint.x, shelfPoint.x) - 0.4f;
        float maxX = Mathf.Max(stovePoint.x, shelfPoint.x) + 0.4f;
        silviaTargetX = Mathf.Clamp(silviaTargetX, minX, maxX);
        elaraTargetX = Mathf.Clamp(elaraTargetX, minX, maxX);

        Vector3 silviaTarget = new Vector3(silviaTargetX, elara.position.y, silvia.position.z);
        Vector3 elaraTarget = new Vector3(elaraTargetX, elara.position.y, elara.position.z);

        float silviaDist = Mathf.Abs(silvia.position.x - silviaTarget.x);
        float elaraDist = Mathf.Abs(elara.position.x - elaraTarget.x);
        float maxDist = Mathf.Max(silviaDist, elaraDist);
        if (maxDist < 0.01f) yield break;

        float duration = maxDist / Mathf.Max(0.01f, moveSpeed);

        // Silvia anda
        FaceToward(silviaTarget.x);
        PlayState(sideWalkState);
        Tween st = silvia.DOMove(silviaTarget, duration).SetEase(Ease.Linear);

        // Elara anda (animacao manual)
        Vector2 elaraDir = (elaraTarget - elara.position);
        if (elaraDir.sqrMagnitude > 0.0001f) elaraDir.Normalize();
        SetElaraWalkAnim(elaraDir.x, elaraDir.y);
        Tween et = elara.DOMove(elaraTarget, duration).SetEase(Ease.Linear);

        yield return st.WaitForCompletion();
        // garante que o da Elara terminou tambem
        if (et != null && et.IsActive() && et.IsPlaying()) yield return et.WaitForCompletion();

        PlayState(sideIdleState);
        SetElaraIdleAnim(dir);
    }

    private IEnumerator MoveSilviaTo(Vector3 target)
    {
        target.z = silvia.position.z;
        float distance = Vector2.Distance(new Vector2(silvia.position.x, silvia.position.y), new Vector2(target.x, target.y));
        if (distance < 0.01f) yield break;

        FaceToward(target.x);
        PlayState(sideWalkState);

        float duration = distance / Mathf.Max(0.01f, moveSpeed);
        Tween t = silvia.DOMove(target, duration).SetEase(Ease.Linear);
        yield return t.WaitForCompletion();

        PlayState(sideIdleState);
    }

    private void FaceToward(float worldX)
    {
        float dir = worldX - silvia.position.x;
        if (Mathf.Abs(dir) < 0.001f) return;
        FaceDirection(dir);
    }

    private void FaceDirection(float dir)
    {
        if (silviaRenderer == null) return;
        if (dir < 0f) silviaRenderer.flipX = true;
        else if (dir > 0f) silviaRenderer.flipX = false;
    }

    private void PlayState(string stateName)
    {
        if (silviaAnimator == null || string.IsNullOrEmpty(stateName)) return;
        silviaAnimator.Play(stateName);
    }

    private void FaceElaraToward(float worldX)
    {
        if (elaraRenderer == null) return;
        float dir = worldX - elara.position.x;
        if (Mathf.Abs(dir) < 0.001f) return;
        if (dir < 0f) elaraRenderer.flipX = true;
        else if (dir > 0f) elaraRenderer.flipX = false;

        if (elaraAnimator != null)
        {
            elaraAnimator.SetFloat("LastHorizontal", dir < 0f ? -1f : 1f);
            elaraAnimator.SetFloat("LastVertical", 0f);
        }
    }

    private void SetElaraWalkAnim(float x, float y)
    {
        if (elaraAnimator == null) return;
        elaraAnimator.SetBool("Running", false);
        elaraAnimator.SetFloat("Speed", 1f);
        elaraAnimator.SetFloat("Horizontal", x);
        elaraAnimator.SetFloat("Vertical", y);
        if (Mathf.Abs(x) > 0.001f || Mathf.Abs(y) > 0.001f)
        {
            elaraAnimator.SetFloat("LastHorizontal", x);
            elaraAnimator.SetFloat("LastVertical", y);
        }
        if (elaraRenderer != null)
        {
            if (x < -0.01f) elaraRenderer.flipX = true;
            else if (x > 0.01f) elaraRenderer.flipX = false;
        }
    }

    private void SetElaraIdleAnim(float faceDir)
    {
        if (elaraAnimator == null) return;
        elaraAnimator.SetBool("Running", false);
        elaraAnimator.SetFloat("Speed", 0f);
        elaraAnimator.SetFloat("Horizontal", 0f);
        elaraAnimator.SetFloat("Vertical", 0f);
        if (Mathf.Abs(faceDir) > 0.001f)
            elaraAnimator.SetFloat("LastHorizontal", faceDir > 0f ? 1f : -1f);
        elaraAnimator.SetFloat("LastVertical", 0f);
    }

    private IEnumerator PlayElaraTag()
    {
        if (elaraAnimator == null) yield break;

        string stateName = "Tag";
        int layer = 0;
        int hash = Animator.StringToHash(stateName);

        if (!elaraAnimator.HasState(layer, hash))
            yield break;

        // garante que toca do inicio e sem ficar preso em loop
        float prevSpeed = elaraAnimator.speed;
        elaraAnimator.speed = Mathf.Max(0.01f, elaraTagSpeed);
        elaraAnimator.Play(hash, layer, 0f);
        elaraAnimator.Update(0f);

        float length = 2.4f;
        RuntimeAnimatorController rac = elaraAnimator.runtimeAnimatorController;
        if (rac != null)
        {
            AnimationClip[] clips = rac.animationClips;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && clips[i].name == "Tag")
                {
                    length = clips[i].length;
                    break;
                }
            }
        }

        yield return new WaitForSeconds(length / Mathf.Max(0.01f, elaraTagSpeed));

        // volta para idle (sem loop)
        if (elaraAnimator != null)
        {
            elaraAnimator.speed = prevSpeed;
            float faceDir = (silvia != null) ? (silvia.position.x - elara.position.x) : 1f;
            elaraAnimator.Play("Idle Direction", 0, 0f);
            SetElaraIdleAnim(faceDir);
        }
    }

    private void FreezeElara(bool freeze)
    {
        if (freeze)
        {
            if (elaraScript != null)
            {
                elaraScript.ResetMoveInput();
                elaraScript.enabled = false;
            }
            if (elaraInput != null) elaraInput.enabled = false;
            if (elaraAnimator != null)
            {
                elaraAnimator.SetFloat("Speed", 0f);
                elaraAnimator.SetFloat("Horizontal", 0f);
                elaraAnimator.SetFloat("Vertical", 0f);
                elaraAnimator.SetBool("Running", false);
            }
            if (elaraRigidbody != null)
            {
                elaraRigidbody.linearVelocity = Vector2.zero;
                elaraRigidbody.angularVelocity = 0f;
                elaraRigidbody.simulated = false;
            }
        }
        else
        {
            if (elaraRigidbody != null)
            {
                elaraRigidbody.linearVelocity = Vector2.zero;
                elaraRigidbody.angularVelocity = 0f;
                elaraRigidbody.simulated = true;
            }
            if (elaraScript != null) elaraScript.enabled = true;
            if (elaraInput != null) elaraInput.enabled = true;
            Physics2D.SyncTransforms();
        }
    }

    private void OnDisable()
    {
        if (silvia != null) silvia.DOKill();
    }

    private void OnDestroy()
    {
        if (_idleRoutine != null) StopCoroutine(_idleRoutine);
        if (silvia != null) silvia.DOKill();
    }
}
