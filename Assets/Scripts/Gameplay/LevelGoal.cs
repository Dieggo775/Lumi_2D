using UnityEngine;

/// <summary>
/// Final da fase (porta, bandeira, portal). Ao tocar, o jogador para e a próxima fase carrega.
/// No último farol (com "Finale" preenchido), a Lumi comemora pulando e o céu amanhece antes da vitória.
/// Collider2D marcado como "Is Trigger".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelGoal : MonoBehaviour
{
    [Tooltip("Partículas de comemoração (opcional).")]
    [SerializeField] private ParticleSystem celebrationEffect;
    [SerializeField] private int completionBonus = 1000;

    [Tooltip("Só no último farol: o efeito de luz e amanhecer do fim do jogo.")]
    [SerializeField] private BeaconFinale finale;
    [Tooltip("Tempo extra admirando o céu claro antes da tela de vitória.")]
    [SerializeField] private float finaleExtraTime = 1.5f;

    private bool reached;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (reached || player == null) return;
        reached = true;

        if (celebrationEffect != null) celebrationEffect.Play();

        if (finale != null)
        {
            player.Celebrate(transform);
            finale.Play();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(completionBonus);
            // toca o som, trava o jogador e carrega a próxima fase (ou a vitória)
            if (finale != null)
                GameManager.Instance.CompleteLevel(finale.Duration + finaleExtraTime);
            else
                GameManager.Instance.CompleteLevel();
        }
    }
}
