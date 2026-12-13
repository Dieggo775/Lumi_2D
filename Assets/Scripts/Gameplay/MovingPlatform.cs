using System.Collections;
using UnityEngine;

/// <summary>
/// Plataforma que vai e volta entre dois pontos. O jogador é carregado junto quando está em cima:
/// a plataforma informa a própria velocidade ao PlayerController, que soma ao movimento dele.
///
/// Configuração: Rigidbody2D (o script deixa Kinematic) + Collider2D (não trigger), layer "Ground".
/// Crie dois objetos vazios FORA da plataforma (PointA e PointB) para marcar o trajeto.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private float speed = 2f;
    [Tooltip("Pausa em cada ponta.")]
    [SerializeField] private float waitTime = 0.5f;

    /// <summary>Velocidade atual da plataforma (usada pelo jogador).</summary>
    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private Vector2 a, b, target;
    private bool waiting;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Start()
    {
        a = pointA != null ? (Vector2)pointA.position : rb.position;
        b = pointB != null ? (Vector2)pointB.position : rb.position;
        rb.position = a;
        target = b;
    }

    private void FixedUpdate()
    {
        if (waiting || a == b)
        {
            Velocity = Vector2.zero;
            return;
        }

        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
        Velocity = (next - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(next);

        if (Vector2.Distance(next, target) < 0.01f)
            StartCoroutine(SwitchTarget());
    }

    private IEnumerator SwitchTarget()
    {
        waiting = true;
        Velocity = Vector2.zero;
        yield return new WaitForSeconds(waitTime);
        target = target == a ? b : a;
        waiting = false;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        PlayerController player = collision.collider.GetComponent<PlayerController>();
        if (player == null) return;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            // A normal aponta do jogador para a plataforma; para baixo = jogador está em cima
            if (contact.normal.y < -0.5f)
            {
                player.SetPlatform(this);
                return;
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        PlayerController player = collision.collider.GetComponent<PlayerController>();
        if (player != null) player.ClearPlatform(this);
    }

    private void OnDrawGizmos()
    {
        if (pointA == null || pointB == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(pointA.position, pointB.position);
    }
}
