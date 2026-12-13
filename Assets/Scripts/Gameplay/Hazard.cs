using UnityEngine;

/// <summary>
/// Causa dano ao encostar: espinhos, lava, serras etc.
/// Funciona com Collider2D normal ou trigger.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Hazard : MonoBehaviour
{
    private void OnTriggerStay2D(Collider2D other) => TryDamage(other);
    private void OnCollisionStay2D(Collision2D collision) => TryDamage(collision.collider);

    private void TryDamage(Collider2D other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null) player.TakeDamage(transform.position);
    }
}
