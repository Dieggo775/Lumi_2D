using UnityEngine;

/// <summary>
/// Item coletável: moeda, gema (vale mais pontos) ou coração (vida extra).
/// Flutua para cima e para baixo, toca um som e solta um efeito ao ser pego.
///
/// Precisa de um Collider2D marcado como "Is Trigger".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    public enum CollectibleType { Coin, Gem, Heart }

    [SerializeField] private CollectibleType type = CollectibleType.Coin;
    [Tooltip("Moedas: quantas moedas vale. Gema: quantos pontos vale.")]
    [SerializeField] private int value = 1;

    [Header("Feedback")]
    [SerializeField] private AudioClip pickupSound;
    [Tooltip("Prefab de partículas criado no lugar do item ao coletar.")]
    [SerializeField] private GameObject pickupEffect;

    [Header("Flutuação")]
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2.5f;

    private Vector3 startPos;
    private bool collected;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        startPos = transform.position;
        // Fase aleatória para os itens não flutuarem todos sincronizados
        bobSpeed *= Random.Range(0.9f, 1.1f);
    }

    private void Update()
    {
        float offset = Mathf.Sin((Time.time + startPos.x) * bobSpeed) * bobHeight;
        transform.position = startPos + Vector3.up * offset;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.GetComponent<PlayerController>() == null) return;
        collected = true;

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            switch (type)
            {
                case CollectibleType.Coin: gm.AddCoins(value); break;
                case CollectibleType.Gem: gm.AddScore(value); break;
                case CollectibleType.Heart: gm.AddLife(); break;
            }
        }

        AudioManager.Instance?.PlaySFX(pickupSound);
        if (pickupEffect != null)
            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
