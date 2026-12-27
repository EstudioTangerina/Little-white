using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DG.Tweening;

// Transicao pela escada: quando a Elara entra na area da escada do andar
// atual, a tela escurece, ela reaparece na escada do outro andar e a camera
// passa a seguir no novo andar.
public class StairTransition : MonoBehaviour
{
    [Header("Elara")]
    public Transform elara;
    public Rigidbody2D elaraRigidbody;
    public ElaraScript elaraScript;
    public PlayerInput elaraInput;

    [Header("Cutscene e camera")]
    public CutsceneDespertar cutscene;
    public CameraFollowElara cameraFollow;

    [Header("Fade (Panel)")]
    public Image fadeImage;
    public float fadeOutDuration = 0.18f;
    public float fadeInDuration = 0.26f;

    [Header("Zonas das escadas (mundo)")]
    // x, y, largura, altura. Y inclui a entrada logo acima do primeiro degrau.
    public Rect upperStairZone = new Rect(0.64f, 4.64f, 0.64f, 0.66f);
    public Rect lowerStairZone = new Rect(0.64f, 2.24f, 0.64f, 0.88f);

    [Header("Destinos")]
    public Vector2 upperArrival = new Vector2(0.96f, 5.38f);
    public Vector2 lowerArrival = new Vector2(1.20f, 3.46f);

    private bool _onUpperFloor = true;
    private bool _transitioning;
    private bool _armed;

    public bool OnUpperFloor { get { return _onUpperFloor; } }
    public bool IsTransitioning { get { return _transitioning; } }

    private void Update()
    {
        if (elara == null) return;

        if (cutscene != null && !cutscene.Finished)
        {
            _armed = false;
            return;
        }
        if (_transitioning) return;

        Vector2 p = elara.position;
        bool inZone = _onUpperFloor ? upperStairZone.Contains(p) : lowerStairZone.Contains(p);

        // Depois de uma transicao (ou no inicio) so rearma quando a Elara esta
        // fora da escada e sem direcional pressionado, evitando ping-pong.
        if (!_armed)
        {
            bool neutralInput = elaraScript == null || elaraScript.MoveInput == Vector2.zero;
            if (!inZone && neutralInput) _armed = true;
            return;
        }

        if (inZone)
        {
            StartCoroutine(TransitionRoutine());
        }
    }

    private IEnumerator TransitionRoutine()
    {
        _transitioning = true;
        _armed = false;
        bool goingDown = _onUpperFloor;

        if (elaraRigidbody != null)
        {
            elaraRigidbody.linearVelocity = Vector2.zero;
            elaraRigidbody.angularVelocity = 0f;
        }
        if (elaraScript != null)
        {
            elaraScript.ResetMoveInput();
            elaraScript.enabled = false;
        }
        if (elaraInput != null) elaraInput.enabled = false;

        // 1) Fade para preto
        if (fadeImage != null)
        {
            fadeImage.DOKill();
            fadeImage.transform.SetAsLastSibling();
            fadeImage.raycastTarget = false;
            Color c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
            fadeImage.gameObject.SetActive(true);
            yield return fadeImage.DOFade(1f, fadeOutDuration).SetEase(Ease.InOutQuad).WaitForCompletion();
        }

        // 2) Troca de andar (Elara + camera)
        _onUpperFloor = !goingDown;
        Vector2 destination = _onUpperFloor ? upperArrival : lowerArrival;
        Vector3 worldDest = new Vector3(destination.x, destination.y, elara.position.z);
        if (elaraRigidbody != null) elaraRigidbody.position = destination;
        elara.position = worldDest;
        Physics2D.SyncTransforms();

        if (cameraFollow != null) cameraFollow.SetFloor(_onUpperFloor, true);
        yield return null;

        // 3) Fade de volta
        if (fadeImage != null)
        {
            yield return fadeImage.DOFade(0f, fadeInDuration).SetEase(Ease.InOutQuad).WaitForCompletion();
            fadeImage.gameObject.SetActive(false);
        }

        // 4) Devolve o controle
        if (elaraScript != null)
        {
            elaraScript.ResetMoveInput();
            elaraScript.enabled = true;
        }
        if (elaraInput != null) elaraInput.enabled = true;

        _transitioning = false;
    }
}
