using UnityEngine;

/// <summary>
/// Inimigo voador para as fases mais difíceis: vai e volta entre dois pontos
/// em linha reta (ou em onda). Pode ser pisado, como o EnemyPatrol.
///
/// Configuração: Rigidbody2D Kinematic, Collider2D (não trigger).
/// Crie dois objetos vazios como filhos (PointA e PointB) para marcar o trajeto.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyFlyer : MonoBehaviour
{
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private float speed = 2f;
    [Tooltip("Altura da onda. 0 = linha reta.")]
    [SerializeField] private float waveAmplitude = 0.3f;
    [SerializeField] private float waveFrequency = 3f;

    [Header("Combate")]
    [SerializeField] private int scoreOnDefeat = 150;
    [SerializeField] private float stompBounceForce = 10f;
    [SerializeField] private AudioClip defeatSound;
    [SerializeField] private GameObject defeatEffect;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Vector3 a, b;
    private float progress;
    private int direction = 1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        // Guarda as posições no início, porque os pontos são filhos e se moveriam junto
        a = pointA != null ? pointA.position : transform.position;
        b = pointB != null ? pointB.position : transform.position + Vector3.right * 3f;
    }

    private void FixedUpdate()
    {
        float distance = Vector3.Distance(a, b);
        if (distance < 0.01f) return;

        progress += direction * speed * Time.fixedDeltaTime / distance;
        if (progress >= 1f) { progress = 1f; direction = -1; }
        else if (progress <= 0f) { progress = 0f; direction = 1; }

        Vector3 pos = Vector3.Lerp(a, b, progress);
        pos.y += Mathf.Sin(Time.time * waveFrequency) * waveAmplitude;
        rb.MovePosition(pos);

        if (sr != null) sr.flipX = (b.x - a.x) * direction > 0;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        PlayerController player = collision.collider.GetComponent<PlayerController>();
        if (player == null) return;

        bool fromAbove = collision.transform.position.y > transform.position.y + 0.3f
                         && player.VerticalVelocity <= 0.1f;

        if (fromAbove)
        {
            player.Bounce(stompBounceForce);
            GameManager.Instance?.AddScore(scoreOnDefeat);
            AudioManager.Instance?.PlaySFX(defeatSound);
            if (defeatEffect != null) Instantiate(defeatEffect, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
        else
        {
            player.TakeDamage(transform.position);
        }
    }

    private void OnDrawGizmos()
    {
        if (pointA == null || pointB == null) return;
        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(pointA.position, pointB.position);
    }
}
