using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD da fase: vidas, pontos, moedas e número da fase.
/// O valor que mudou dá um "pulinho" de escala para chamar a atenção (feedback visual).
///
/// Vidas podem ser mostradas como texto, como ícones de coração, ou os dois.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Textos (TextMeshPro)")]
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text levelText;

    [Header("Corações (opcional)")]
    [Tooltip("Arraste as imagens de coração em ordem. Os que passarem das vidas atuais ficam apagados.")]
    [SerializeField] private Image[] heartIcons;
    [SerializeField] private Color heartOn = Color.white;
    [SerializeField] private Color heartOff = new Color(1f, 1f, 1f, 0.2f);

    [Header("Animação")]
    [SerializeField] private float popScale = 1.3f;
    [SerializeField] private float popDuration = 0.15f;

    private int lastLives = -1;
    private int lastScore = -1;
    private int lastCoins = -1;

    private void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("HUD: nenhum GameManager na cena.");
            return;
        }

        GameManager.Instance.OnStatsChanged += Refresh;

        if (levelText != null)
            levelText.text = $"Fase {GameManager.Instance.CurrentLevelNumber}/{GameManager.Instance.TotalLevels}";

        Refresh();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStatsChanged -= Refresh;
    }

    private void Refresh()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.Lives != lastLives)
        {
            if (livesText != null)
            {
                livesText.text = $"x {gm.Lives}";
                if (lastLives >= 0) Pop(livesText.transform);
            }
            UpdateHearts(gm.Lives);
            lastLives = gm.Lives;
        }

        if (gm.Score != lastScore)
        {
            if (scoreText != null)
            {
                scoreText.text = gm.Score.ToString("D6");
                if (lastScore >= 0) Pop(scoreText.transform);
            }
            lastScore = gm.Score;
        }

        if (gm.Coins != lastCoins)
        {
            if (coinsText != null)
            {
                coinsText.text = $"x {gm.Coins}";
                if (lastCoins >= 0) Pop(coinsText.transform);
            }
            lastCoins = gm.Coins;
        }
    }

    private void UpdateHearts(int lives)
    {
        if (heartIcons == null) return;
        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (heartIcons[i] != null)
                heartIcons[i].color = i < lives ? heartOn : heartOff;
        }
    }

    private void Pop(Transform target)
    {
        if (!isActiveAndEnabled) return;
        StartCoroutine(PopRoutine(target));
    }

    private IEnumerator PopRoutine(Transform target)
    {
        float t = 0f;
        while (t < popDuration)
        {
            t += Time.unscaledDeltaTime;
            // sobe e desce numa curva suave
            float k = Mathf.Sin(t / popDuration * Mathf.PI);
            target.localScale = Vector3.one * Mathf.Lerp(1f, popScale, k);
            yield return null;
        }
        target.localScale = Vector3.one;
    }
}
