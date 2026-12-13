using UnityEngine;

/// <summary>
/// Bandeira de checkpoint. Ao passar por ela, o jogador renasce aqui em vez do início da fase.
/// Collider2D marcado como "Is Trigger". Animator opcional com o bool "Active".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private AudioClip activateSound;
    [Tooltip("Sprite trocado ao ativar (se não usar Animator).")]
    [SerializeField] private Sprite activeSprite;
    [Tooltip("Ponto exato de renascimento. Se vazio, usa a posição da bandeira.")]
    [SerializeField] private Transform spawnPoint;

    private bool activated;
    private static readonly int ActiveHash = Animator.StringToHash("Active");

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated || other.GetComponent<PlayerController>() == null) return;
        activated = true;

        Vector3 point = spawnPoint != null ? spawnPoint.position : transform.position;
        GameManager.Instance?.SetCheckpoint(point);
        AudioManager.Instance?.PlaySFX(activateSound);

        Animator anim = GetComponent<Animator>();
        if (anim != null) anim.SetBool(ActiveHash, true);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && activeSprite != null) sr.sprite = activeSprite;
    }
}
