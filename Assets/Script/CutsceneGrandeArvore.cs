using UnityEngine;
using UnityEngine.Playables;
using TMPro;

// Controla a cutscene "Cutscene Teste AI":
// Elara e Silvia caminham juntas até a Grande Árvore, param,
// e a Silvia explica a árvore através da Timeline + DialogueSystem.
public class CutsceneGrandeArvore : MonoBehaviour
{
    [Header("Atores")]
    public Transform elara;
    public Transform silvia;
    public Animator elaraAnimator;
    public Animator silviaAnimator;

    [Header("Câmera e Timeline")]
    public Transform cameraTransform;
    public PlayableDirector director;
    public TextMeshProUGUI hintText;
    public GameObject endBanner;
    public CanvasGroup dialogueGroup;

    [Header("Trajeto (posições no mundo)")]
    public Vector2 elaraStart = new Vector2(-4.55f, -0.10f);
    public Vector2 silviaStart = new Vector2(-3.82f, -0.27f);
    public float elaraStopX = 1.40f;
    public float silviaStopX = 2.08f;
    public float walkSpeed = 1.0f;
    public float startDelay = 1.0f;
    public float dialogueDelay = 0.5f;

    [Header("Câmera")]
    public float cameraStartX = -3.3f;
    public float cameraEndX = 2.15f;
    public float cameraY = 0.75f;
    public float cameraZ = -10f;

    [Header("Reinício")]
    public bool allowRestart = true;
    public KeyCode restartKey = KeyCode.R;

    [Header("Música")]
    public AudioSource musicSource;
    public AudioClip musicClip;
    [Range(0f, 1f)] public float musicVolume = 0.24f;
    [Range(0f, 1f)] public float musicDialogueMultiplier = 0.55f;
    [Range(0f, 1f)] public float musicEndMultiplier = 0.32f;
    public float musicFadeIn = 1.5f;

    [Header("Passos")]
    public AudioSource footstepSource;
    public AudioClip[] footstepElaraClips;
    public AudioClip[] footstepSilviaClips;
    [Range(0f, 1f)] public float footstepVolume = 0.5f;
    public float footstepInterval = 0.21f;
    public float footstepPitchVariance = 0.06f;
    public float footstepElaraPitch = 0.94f;
    public float footstepSilviaPitch = 1.08f;
    public float footstepPan = 0.16f;

    private const string HintPlaying = "ESPAÇO: avançar diálogo   ·   R: reiniciar cutscene";
    private const string HintEnded = "Fim da cutscene   ·   R: reiniciar";

    private enum Stage { Intro, Walking, Arrived, Dialogue, Ended }
    private Stage _stage = Stage.Intro;
    private float _timer;
    private float _dialogueAlphaTarget;
    private bool _hooked;
    private float _stepTimer;
    private bool _stepOnElara = true;
    private int _lastElaraStep = -1;
    private int _lastSilviaStep = -1;

    private void Awake()
    {
        if (director != null)
        {
            director.playOnAwake = false;
            director.stopped += HandleDirectorStopped;
            _hooked = true;
        }
        if (musicSource != null)
        {
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            if (musicClip == null)
            {
                musicClip = musicSource.clip;
            }
            else if (musicSource.clip == null)
            {
                musicSource.clip = musicClip;
            }
        }
        if (footstepSource != null)
        {
            footstepSource.playOnAwake = false;
            footstepSource.loop = false;
            footstepSource.spatialBlend = 0f;
        }
    }

    private void OnDestroy()
    {
        if (_hooked && director != null)
        {
            director.stopped -= HandleDirectorStopped;
        }
    }

    private void Start()
    {
        Begin();
    }

    // Coloca a cutscene no estado inicial (também usado pelo reinício).
    public void Begin()
    {
        _stage = Stage.Intro;
        _timer = 0f;

        if (director != null)
        {
            director.Stop();
            director.time = 0.0;
        }

        PlaceActor(elara, elaraStart);
        PlaceActor(silvia, silviaStart);
        SetElaraIdle();
        SetSilviaIdle();

        if (cameraTransform != null)
        {
            cameraTransform.position = new Vector3(cameraStartX, cameraY, cameraZ);
        }
        if (endBanner != null)
        {
            endBanner.SetActive(false);
        }
        if (hintText != null)
        {
            hintText.text = HintPlaying;
        }
        _dialogueAlphaTarget = 0f;
        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = 0f;
        }

        // Áudio: reinicia a música com fade-in e zera os passos.
        if (musicSource != null && musicClip != null)
        {
            musicSource.Stop();
            musicSource.clip = musicClip;
            musicSource.loop = true;
            musicSource.volume = 0f;
            musicSource.Play();
        }
        if (footstepSource != null)
        {
            footstepSource.Stop();
        }
        _stepTimer = 0f;
        _stepOnElara = true;
        _lastElaraStep = -1;
        _lastSilviaStep = -1;
    }

    private void Update()
    {
        if (allowRestart && Input.GetKeyDown(restartKey))
        {
            Begin();
            return;
        }

        float dt = Time.deltaTime;
        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = Mathf.MoveTowards(dialogueGroup.alpha, _dialogueAlphaTarget, dt * 8f);
        }
        UpdateMusicVolume(dt);
        switch (_stage)
        {
            case Stage.Intro:
                _timer += dt;
                if (_timer >= startDelay)
                {
                    StartWalking();
                }
                break;

            case Stage.Walking:
                UpdateWalking(dt);
                break;

            case Stage.Arrived:
                _timer += dt;
                if (_timer >= dialogueDelay)
                {
                    StartDialogue();
                }
                break;
        }
    }

    private void StartWalking()
    {
        _stage = Stage.Walking;
        _timer = 0f;

        if (elaraAnimator != null)
        {
            elaraAnimator.SetBool("Running", false);
            elaraAnimator.SetBool("Dashing", false);
            elaraAnimator.SetFloat("Horizontal", 1f);
            elaraAnimator.SetFloat("Vertical", 0f);
            elaraAnimator.SetFloat("Speed", 1f);
            elaraAnimator.SetFloat("LastHorizontal", 1f);
            elaraAnimator.SetFloat("LastVertical", 0f);
        }
        if (silviaAnimator != null)
        {
            silviaAnimator.Play("Side Walking", 0, 0f);
        }

        _stepOnElara = true;
        _stepTimer = 0.12f;
    }

    private void UpdateWalking(float dt)
    {
        float step = walkSpeed * dt;

        Vector3 ep = elara.position;
        ep.x = Mathf.MoveTowards(ep.x, elaraStopX, step);
        elara.position = ep;

        Vector3 sp = silvia.position;
        sp.x = Mathf.MoveTowards(sp.x, silviaStopX, step);
        silvia.position = sp;

        float total = Mathf.Abs(silviaStopX - silviaStart.x);
        float progress = total > 0.0001f ? Mathf.Clamp01((silvia.position.x - silviaStart.x) / total) : 1f;
        float eased = progress * progress * (3f - 2f * progress);

        if (cameraTransform != null)
        {
            Vector3 cp = cameraTransform.position;
            cp.x = Mathf.Lerp(cameraStartX, cameraEndX, eased);
            cp.y = cameraY;
            cp.z = cameraZ;
            cameraTransform.position = cp;
        }

        // Passos: alterna Elara e Silvia no ritmo da caminhada.
        _stepTimer -= dt;
        if (_stepTimer <= 0f)
        {
            PlayFootstep();
            _stepTimer = Mathf.Max(0.06f, footstepInterval);
        }

        if (elara.position.x >= elaraStopX - 0.0001f && silvia.position.x >= silviaStopX - 0.0001f)
        {
            StopWalking();
        }
    }

    private void StopWalking()
    {
        _stage = Stage.Arrived;
        _timer = 0f;

        Vector3 ep = elara.position;
        ep.x = elaraStopX;
        elara.position = ep;

        Vector3 sp = silvia.position;
        sp.x = silviaStopX;
        silvia.position = sp;

        SetElaraIdle();
        SetSilviaIdle();

        if (cameraTransform != null)
        {
            cameraTransform.position = new Vector3(cameraEndX, cameraY, cameraZ);
        }
    }

    private void StartDialogue()
    {
        _stage = Stage.Dialogue;
        _dialogueAlphaTarget = 1f;
        if (director != null)
        {
            director.time = 0.0;
            director.Play();
        }
        else
        {
            HandleDirectorStopped(null);
        }
    }

    private void HandleDirectorStopped(PlayableDirector pd)
    {
        if (_stage != Stage.Dialogue)
        {
            return;
        }
        _stage = Stage.Ended;
        _dialogueAlphaTarget = 0f;
        if (endBanner != null)
        {
            endBanner.SetActive(true);
        }
        if (hintText != null)
        {
            hintText.text = HintEnded;
        }
    }

    private void PlaceActor(Transform actor, Vector2 position)
    {
        if (actor == null)
        {
            return;
        }
        actor.position = new Vector3(position.x, position.y, actor.position.z);
    }

    private void SetElaraIdle()
    {
        if (elaraAnimator == null)
        {
            return;
        }
        elaraAnimator.SetBool("Running", false);
        elaraAnimator.SetBool("Dashing", false);
        elaraAnimator.SetFloat("Horizontal", 0f);
        elaraAnimator.SetFloat("Vertical", 0f);
        elaraAnimator.SetFloat("Speed", 0f);
        elaraAnimator.SetFloat("LastHorizontal", 1f);
        elaraAnimator.SetFloat("LastVertical", 0f);
    }

    private void SetSilviaIdle()
    {
        if (silviaAnimator != null)
        {
            silviaAnimator.Play("Side Idle", 0, 0f);
        }
    }

    // Ajusta o volume da música conforme a etapa (fade-in, ducking no diálogo, volume baixo no fim).
    private void UpdateMusicVolume(float dt)
    {
        if (musicSource == null || musicClip == null)
        {
            return;
        }
        float target = musicVolume;
        if (_stage == Stage.Dialogue)
        {
            target = musicVolume * musicDialogueMultiplier;
        }
        else if (_stage == Stage.Ended)
        {
            target = musicVolume * musicEndMultiplier;
        }
        float rate = musicVolume / Mathf.Max(0.05f, musicFadeIn);
        musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, rate * dt);
    }

    private void PlayFootstep()
    {
        bool elaraStep = _stepOnElara;
        _stepOnElara = !_stepOnElara;

        if (footstepSource == null)
        {
            return;
        }

        AudioClip[] clips = elaraStep ? footstepElaraClips : footstepSilviaClips;
        if (clips == null || clips.Length == 0)
        {
            return;
        }

        int last = elaraStep ? _lastElaraStep : _lastSilviaStep;
        int index = clips.Length == 1 ? 0 : Random.Range(0, clips.Length);
        if (clips.Length > 1 && index == last)
        {
            index = (index + 1) % clips.Length;
        }
        if (elaraStep)
        {
            _lastElaraStep = index;
        }
        else
        {
            _lastSilviaStep = index;
        }

        AudioClip clip = clips[index];
        if (clip == null)
        {
            return;
        }

        float basePitch = elaraStep ? footstepElaraPitch : footstepSilviaPitch;
        float pitch = basePitch + Random.Range(-footstepPitchVariance, footstepPitchVariance);
        footstepSource.volume = footstepVolume;
        footstepSource.panStereo = Mathf.Clamp(elaraStep ? -footstepPan : footstepPan, -1f, 1f);
        footstepSource.pitch = Mathf.Clamp(pitch, 0.5f, 1.5f);
        footstepSource.PlayOneShot(clip, Random.Range(0.82f, 1f));
    }
}
