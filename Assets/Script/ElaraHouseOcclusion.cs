using UnityEngine;

/// <summary>
/// Efeito tipo "arvores" para a Casa da Silvia: quando a Elara passa por tras
/// de um movel alto (sprite desenhado na frente dela), o movel sobe para a
/// frente da personagem e a silhueta translucida dela aparece por cima, como
/// um raio-X. Diferente do ElaraOcclusion do mapa aberto (que ordena a Elara
/// por Y), aqui a ordem dela e fixa (3) e so os occluders sobem (2 -> 4),
/// pois paredes (1) e objetos baixos (2) nao podem cobrir a Elara.
/// </summary>
public class ElaraHouseOcclusion : MonoBehaviour
{
    [System.Serializable]
    public class Occluder
    {
        public SpriteRenderer renderer;
        [Tooltip("Margem transparente do sprite: x = lateral (cada lado), y = inferior")]
        public Vector2 inset;
    }

    [Header("Referencias")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("Moveis/objetos altos que podem esconder a personagem")]
    [SerializeField] private Occluder[] occluders = new Occluder[0];
    [Tooltip("Enquanto a cutscene inicial nao termina, a silhueta fica escondida")]
    [SerializeField] private CutsceneDespertar cutscene;

    [Header("Ordem de desenho")]
    [Tooltip("Diferenca de ordem acima da Elara quando o objeto esta na frente dela")]
    [SerializeField] private int aheadOffset = 1;

    [Header("Silhueta (raio-X atras de moveis)")]
    [SerializeField] private bool showSilhouette = true;
    [SerializeField] private Color silhouetteColor = new Color(0.62f, 0.88f, 1f, 0.62f);
    [SerializeField] private int silhouetteSortingOrder = 5000;
    [SerializeField] private float fadeSpeed = 10f;
    [Tooltip("Fracao da area central da Elara usada para detectar sobreposicao")]
    [SerializeField] private float overlapScale = 0.5f;

    private SpriteRenderer _silhouette;
    private float _silhouetteAlpha;
    private Material _silhouetteMaterial;
    private int[] _baseOrders;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        CacheBaseOrders();
    }

    private void OnEnable()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (_baseOrders == null) CacheBaseOrders();
    }

    private void Start()
    {
        if (!showSilhouette || spriteRenderer == null) return;
        CreateSilhouette();
    }

    private void OnDisable()
    {
        RestoreOccluderOrders();
        if (_silhouette != null) _silhouette.enabled = false;
        _silhouetteAlpha = 0f;
    }

    private void OnDestroy()
    {
        if (_silhouette != null) Destroy(_silhouette.gameObject);
        if (_silhouetteMaterial != null) Destroy(_silhouetteMaterial);
    }

    private void CacheBaseOrders()
    {
        if (occluders == null) return;
        if (_baseOrders == null || _baseOrders.Length != occluders.Length)
            _baseOrders = new int[occluders.Length];

        for (int i = 0; i < occluders.Length; i++)
        {
            SpriteRenderer r = occluders[i] != null ? occluders[i].renderer : null;
            _baseOrders[i] = r != null ? r.sortingOrder : 0;
        }
    }

    private int BaseOrder(int index)
    {
        if (_baseOrders == null || index < 0 || index >= _baseOrders.Length) return 2;
        return _baseOrders[index];
    }

    private void RestoreOccluderOrders()
    {
        if (occluders == null) return;
        for (int i = 0; i < occluders.Length; i++)
        {
            if (occluders[i] == null) continue;
            SpriteRenderer o = occluders[i].renderer;
            if (o == null) continue;
            int baseOrder = BaseOrder(i);
            if (o.sortingOrder != baseOrder) o.sortingOrder = baseOrder;
        }
    }

    private void CreateSilhouette()
    {
        if (_silhouette != null) return;

        GameObject go = new GameObject("Elara_Silhueta_Casa");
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

        // Durante a cutscene inicial (deitada/pulando da cama) nao mostra silhueta
        // e mantem os moveis na ordem normal.
        if (cutscene != null && !cutscene.Finished)
        {
            RestoreOccluderOrders();
            HideSilhouette();
            return;
        }

        UpdateOccluders();
        UpdateSilhouette();
    }

    private Bounds GetOccluderBounds(int index)
    {
        Bounds b = occluders[index].renderer.bounds;
        Vector2 inset = occluders[index].inset;
        Vector3 min = b.min;
        Vector3 max = b.max;
        min.x += inset.x;
        max.x -= inset.x;
        min.y += inset.y;
        b.SetMinMax(min, max);
        return b;
    }

    private void UpdateOccluders()
    {
        if (occluders == null || occluders.Length == 0) return;

        bool visible = spriteRenderer.enabled && gameObject.activeInHierarchy;
        Bounds mine = spriteRenderer.bounds;
        float footY = mine.min.y;
        int aheadOrder = spriteRenderer.sortingOrder + aheadOffset;

        for (int i = 0; i < occluders.Length; i++)
        {
            if (occluders[i] == null) continue;
            SpriteRenderer o = occluders[i].renderer;
            if (o == null) continue;

            bool inFront = false;
            if (visible && o.enabled && o.gameObject.activeInHierarchy)
            {
                Bounds b = GetOccluderBounds(i);
                // A Elara esta "atras" quando os pes dela estao acima da base do
                // objeto e os dois sprites se sobrepoem.
                inFront = footY > b.min.y + 0.001f && OverlapsXY(b, mine);
            }

            int target = inFront ? aheadOrder : BaseOrder(i);
            if (o.sortingOrder != target) o.sortingOrder = target;
        }
    }

    private bool IsOccluded()
    {
        if (occluders == null || occluders.Length == 0) return false;

        Bounds full = spriteRenderer.bounds;
        float footY = full.min.y;
        // usa uma area central menor para nao acionar por encostos minimos
        Bounds mine = full;
        mine.size = new Vector3(mine.size.x * overlapScale, mine.size.y * overlapScale, mine.size.z);

        for (int i = 0; i < occluders.Length; i++)
        {
            if (occluders[i] == null) continue;
            SpriteRenderer o = occluders[i].renderer;
            if (o == null || !o.enabled || !o.gameObject.activeInHierarchy) continue;

            Bounds b = GetOccluderBounds(i);
            if (footY > b.min.y + 0.001f && OverlapsXY(b, mine)) return true;
        }
        return false;
    }

    // Os sprites da casa ficam em Z diferentes (-2 no chao, 0 na Elara), entao
    // Bounds.Intersects (3D) nunca daria true; a sobreposicao e so em X/Y.
    private static bool OverlapsXY(Bounds a, Bounds b)
    {
        return a.min.x < b.max.x && a.max.x > b.min.x &&
               a.min.y < b.max.y && a.max.y > b.min.y;
    }

    private void HideSilhouette()
    {
        _silhouetteAlpha = 0f;
        if (_silhouette != null && _silhouette.enabled) _silhouette.enabled = false;
    }

    private void UpdateSilhouette()
    {
        if (!showSilhouette || _silhouette == null) return;

        bool occluded = spriteRenderer.enabled && gameObject.activeInHierarchy && IsOccluded();
        float target = occluded ? 1f : 0f;
        if (Application.isPlaying)
            _silhouetteAlpha = Mathf.MoveTowards(_silhouetteAlpha, target, fadeSpeed * Time.deltaTime);
        else
            _silhouetteAlpha = target;

        if (_silhouetteAlpha <= 0.001f)
        {
            HideSilhouette();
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
