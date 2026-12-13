using UnityEngine;

/// <summary>
/// Final da fase (porta, bandeira, portal). Ao tocar, o jogador para e a próxima fase carrega.
/// Collider2D marcado como "Is Trigger".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelGoal : MonoBehaviour
{
    [Tooltip("Partículas de comemoração (opcional).")]
    [SerializeField] private ParticleSystem celebrationEffect;
    [SerializeField] private int completionBonus = 1000;

    private bool reached;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (reached || other.GetComponent<PlayerController>() == null) return;
        reached = true;

        if (celebrationEffect != null) celebrationEffect.Play();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(completionBonus);
            GameManager.Instance.CompleteLevel(); // toca o som, trava o jogador e carrega a próxima fase
        }
    }
}
