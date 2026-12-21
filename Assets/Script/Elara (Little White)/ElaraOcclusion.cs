using UnityEngine;

/// <summary>
/// Ordena a Elara pela base do sprite (Y-sorting) e aplica um efeito de
/// "mask interaction" quando ela fica atrás de objetos altos (casas, árvores,
/// poço, carroça...): a personagem continua escondida pelo cenário, mas uma
/// silhueta translúcida dela aparece por cima do obstáculo, como um raio-X.
/// </summary>
public class ElaraOcclusion : MonoBehaviour
{
    [Header("Ordenação por Y")]
    [Tooltip("Ordem de desenho base. ordem = sortingBase - baseY * sortingScale")]
    [SerializeField] private float sortingBase = 200f;
    [SerializeField] private float sortingScale = 100f;

    [Header("Oclusão / Mask Interaction")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("Objetos altos que podem esconder a personagem (casas, árvores, poço, carroça...)")]
    [SerializeField] private SpriteRenderer[] occluders;

    [Header("Silhueta (raio-X atrás de objetos)")]
    [SerializeField] private bool showSilhouette = true;
    [Tooltip("Cor e opacidade da silhueta que aparece na frente do obstáculo")]
    [SerializeField] private Color silhouetteColor = new Color(0.62f, 0.88f, 1f, 0.62f);
    [SerializeField] private int silhouetteSortingOrder = 5000;
    [SerializeField] private float fadeSpeed = 10f;

    private SpriteRenderer _silhouette;
    private float _silhouetteAlpha;
    private Material _silhouetteMaterial;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) return;
        ApplySorting();
    }

    private void Start()
    {
        if (!showSilhouette || spriteRenderer == null) return;
        CreateSilhouette();
    }

    private void OnDisable()
    {
        if (_silhouette != null) _silhouette.enabled = false;
        _silhouetteAlpha = 0f;
    }

    private void OnDestroy()
    {
        if (_silhouette != null) Destroy(_silhouette.gameObject);
        if (_silhouetteMaterial != null) Destroy(_silhouetteMaterial);
    }

    private void CreateSilhouette()
    {
        if (_silhouette != null) return;

        var go = new GameObject("Elara_Silhueta");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        _silhouette = go.AddComponent<SpriteRenderer>();
        _silhouetteMaterial = new Material(Shader.Find("Sprites/Default"));
        _silhouette.sharedMaterial = _silhouetteMaterial;
        _silhouette.color = new Color(silhouetteColor.r, silhouetteColor.g, silhouetteColor.b, 0f);
        _silhouette.sortingOrder = silhouetteSortingOrder;
        _silhouette.enabled = false;
        _silhouetteAlpha = 0f;
    }

    private void LateUpdate()
    {
        if (spriteRenderer == null) return;
        ApplySorting();
        UpdateSilhouette();
    }

    private void ApplySorting()
    {
        if (spriteRenderer == null) return;
        float footY = spriteRenderer.bounds.min.y;
        spriteRenderer.sortingOrder = Mathf.RoundToInt(sortingBase - footY * sortingScale);
    }

    private bool IsOccluded()
    {
        if (occluders == null || occluders.Length == 0) return false;
        Bounds mine = spriteRenderer.bounds;
        // usa uma área central um pouco menor para não acionar por encostos mínimos
        mine.size = new Vector3(mine.size.x * 0.5f, mine.size.y * 0.5f, mine.size.z);
        int myOrder = spriteRenderer.sortingOrder;
        for (int i = 0; i < occluders.Length; i++)
        {
            SpriteRenderer o = occluders[i];
            if (o == null || !o.enabled || !o.gameObject.activeInHierarchy) continue;
            // só considera objetos desenhados na frente da personagem
            if (o.sortingOrder <= myOrder) continue;
            if (o.bounds.Intersects(mine)) return true;
        }
        return false;
    }

    private void UpdateSilhouette()
    {
        if (!showSilhouette || _silhouette == null) return;

        bool occluded = spriteRenderer.enabled && IsOccluded();
        float target = occluded ? 1f : 0f;
        if (Application.isPlaying)
            _silhouetteAlpha = Mathf.MoveTowards(_silhouetteAlpha, target, fadeSpeed * Time.deltaTime);
        else
            _silhouetteAlpha = target;

        if (_silhouetteAlpha <= 0.001f)
        {
            if (_silhouette.enabled) _silhouette.enabled = false;
            return;
        }

        _silhouette.enabled = true;
        _silhouette.sprite = spriteRenderer.sprite;
        _silhouette.flipX = spriteRenderer.flipX;
        _silhouette.flipY = spriteRenderer.flipY;
        _silhouette.drawMode = spriteRenderer.drawMode;
        _silhouette.size = spriteRenderer.size;
        _silhouette.sortingLayerID = spriteRenderer.sortingLayerID;
        _silhouette.sortingOrder = silhouetteSortingOrder;
        _silhouette.color = new Color(silhouetteColor.r, silhouetteColor.g, silhouetteColor.b, silhouetteColor.a * _silhouetteAlpha);
    }
}
