using UnityEngine;

public class CloudMoviment : MonoBehaviour
{
    [Header("Configuração de Sprites")]
    [SerializeField]
    private Sprite[] spritesDeNuvem; // Arraste seus 3 sprites aqui

    [Header("Configuração de Movimento")]
    [SerializeField]
    private float velocidadeMin = 0.5f;
    [SerializeField]
    private float velocidadeMax = 2.0f;

    [Header("Limites da Tela (Mundo)")]
    [SerializeField]
    private float limiteEsquerdo = -20f; // Posição X onde a nuvem reinicia
    [SerializeField]
    private float limiteDireito = 20f;   // Posição X onde a nuvem é "destruída"

    [Header("Limites de Posição Y (Mundo)")]
    [SerializeField]
    private float limiteY_Inferior = -10f;
    [SerializeField]
    private float limiteY_Superior = 10f;

    // Variáveis privadas
    private float velocidadeAtual;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        // Pega o componente SpriteRenderer
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Inicia a nuvem com valores aleatórios
        RandomizarNuvem();
        
        // Define uma posição X inicial aleatória para não começarem todas juntas
        float startX = Random.Range(limiteEsquerdo, limiteDireito);
        transform.position = new Vector3(startX, transform.position.y, transform.position.z);
    }

    void Update()
    {
        // Move a nuvem para a direita (ou esquerda, se a velocidade for negativa)
        transform.Translate(Vector3.right * velocidadeAtual * Time.deltaTime);

        // Verifica se a nuvem passou do limite direito
        if (transform.position.x > limiteDireito)
        {
            // Se passou, "teleporta" ela de volta para o limite esquerdo
            // e randomiza suas propriedades
            ReposicionarNuvem();
        }
    }

    // Função para randomizar a nuvem (usada no início)
    void RandomizarNuvem()
    {
        // Sorteia uma nova velocidade
        velocidadeAtual = Random.Range(velocidadeMin, velocidadeMax);

        // Sorteia um novo sprite da sua lista
        int spriteIndex = Random.Range(0, spritesDeNuvem.Length);
        spriteRenderer.sprite = spritesDeNuvem[spriteIndex];
    }

    // Função para reposicionar a nuvem quando ela sai da tela
    void ReposicionarNuvem()
    {
        // Sorteia uma nova posição Y
        float novoY = Random.Range(limiteY_Inferior, limiteY_Superior);
        
        // Define a nova posição (no limite esquerdo, com o novo Y)
        transform.position = new Vector3(limiteEsquerdo, novoY, transform.position.z);

        // Randomiza a velocidade e o sprite novamente
        RandomizarNuvem();
    }
}
