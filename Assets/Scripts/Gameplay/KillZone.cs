using UnityEngine;

/// <summary>
/// Faixa invisível embaixo da fase. Quem cair nela perde uma vida e volta ao último checkpoint.
/// Inimigos que caírem aqui são destruídos.
/// Use um BoxCollider2D largo, marcado como "Is Trigger".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            player.FallDeath();
            return;
        }

        if (other.GetComponent<EnemyPatrol>() != null)
            Destroy(other.gameObject);
    }
}
