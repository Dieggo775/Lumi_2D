using System.Collections;
using UnityEngine;

/// <summary>
/// Inimigo que anda de um lado para o outro e vira ao encontrar parede ou beirada.
/// Se o jogador pular em cima, o inimigo morre e o jogador quica.
/// Se encostar de lado, o jogador leva dano.
///
/// Configuração: Rigidbody2D (Dynamic, Freeze Rotation Z), Collider2D (não trigger),
/// Animator opcional com o trigger "Die".
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyPatrol : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private float speed = 2f;
    [SerializeField] private bool startMovingRight = false;

    [Header("Detecção")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float wallCheckDistance = 0.1f;
    [SerializeField] private float edgeCheckDistance = 0.5f;
    [Tooltip("Desligue para inimigos que devem cair das plataformas.")]
    [SerializeField] private bool turnAtEdges = true;

    [Header("Combate")]
    [SerializeField] private int scoreOnDefeat = 100;
    [SerializeField] private float stompBounceForce = 10f;
    [Tooltip("Inimigos com espinhos nas costas não podem ser pisados.")]
    [SerializeField] private bool canBeStomped = true;

    [Header("Sons e efeitos")]
    [SerializeField] private AudioClip defeatSound;
    [SerializeField] private GameObject defeatEffect;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Animator anim;
    private int direction;
    private bool isDead;

    private static readonly int DieHash = Animator.StringToHash("Die");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        rb.freezeRotation = true;
        direction = startMovingRight ? 1 : -1;
    }

    private void FixedUpdate()
    {
        if (isDead) return;

        if (ShouldTurn())
            direction *= -1;

        rb.SetVelocity(new Vector2(direction * speed, rb.GetVelocity().y));
        if (sr != null) sr.flipX = direction > 0; // ajuste se o seu sprite olha para a direita
    }

    private bool ShouldTurn()
    {
        Bounds b = col.bounds;
        Vector2 dir = new Vector2(direction, 0f);

        // Parede logo à frente
        Vector2 wallOrigin = new Vector2(direction > 0 ? b.max.x : b.min.x, b.center.y);
        if (Physics2D.Raycast(wallOrigin, dir, wallCheckDistance, groundLayer))
            return true;

        // Buraco logo à frente
        if (turnAtEdges)
        {
            Vector2 edgeOrigin = new Vector2(direction > 0 ? b.max.x + 0.05f : b.min.x - 0.05f, b.min.y + 0.05f);
            if (!Physics2D.Raycast(edgeOrigin, Vector2.down, edgeCheckDistance, groundLayer))
                return true;
        }

        return false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandlePlayerContact(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        // Se o jogador ficar encostado depois que a invencibilidade acabar, leva dano de novo
        HandlePlayerContact(collision);
    }

    private void HandlePlayerContact(Collision2D collision)
    {
        if (isDead) return;

        PlayerController player = collision.collider.GetComponent<PlayerController>();
        if (player == null) return;

        // Pisão: o jogador está caindo e o contato veio de cima
        bool fromAbove = false;
        foreach (ContactPoint2D contact in collision.contacts)
        {
            // normal aponta do jogador para o inimigo; se aponta para baixo, o jogador está em cima
            if (contact.normal.y < -0.5f) { fromAbove = true; break; }
        }
        // Reforço: os pés do jogador estão acima do meio do inimigo
        if (!fromAbove && collision.collider.bounds.min.y > col.bounds.center.y)
            fromAbove = true;

        if (canBeStomped && fromAbove && player.VerticalVelocity <= 0.1f)
        {
            player.Bounce(stompBounceForce);
            Defeat();
        }
        else
        {
            player.TakeDamage(transform.position);
        }
    }

    public void Defeat()
    {
        if (isDead) return;
        isDead = true;

        GameManager.Instance?.AddScore(scoreOnDefeat);
        AudioManager.Instance?.PlaySFX(defeatSound);
        if (defeatEffect != null)
            Instantiate(defeatEffect, transform.position, Quaternion.identity);

        col.enabled = false;
        rb.SetVelocity(Vector2.zero);
        rb.gravityScale = 0f;

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        if (anim != null)
        {
            anim.SetTrigger(DieHash);
            yield return new WaitForSeconds(0.5f);
        }
        else
        {
            // Sem animação: achata o sprite como feedback visual
            Vector3 s = transform.localScale;
            transform.localScale = new Vector3(s.x * 1.2f, s.y * 0.4f, s.z);
            yield return new WaitForSeconds(0.3f);
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;
        Bounds b = c.bounds;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(b.max.x, b.center.y), new Vector3(b.max.x + wallCheckDistance, b.center.y));
        Gizmos.DrawLine(new Vector3(b.min.x, b.center.y), new Vector3(b.min.x - wallCheckDistance, b.center.y));
        Gizmos.DrawLine(new Vector3(b.max.x + 0.05f, b.min.y), new Vector3(b.max.x + 0.05f, b.min.y - edgeCheckDistance));
        Gizmos.DrawLine(new Vector3(b.min.x - 0.05f, b.min.y), new Vector3(b.min.x - 0.05f, b.min.y - edgeCheckDistance));
    }
}
