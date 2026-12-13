using System.Collections;
using UnityEngine;

/// <summary>
/// Final do jogo: quando a Lumi reacende o último farol, uma luz quente sai dele,
/// se espalha pelo céu, as estrelas somem e a noite vira amanhecer.
///
/// Coloque no farol da última fase e ligue no campo "Finale" do LevelGoal.
/// </summary>
public class BeaconFinale : MonoBehaviour
{
    [Tooltip("Sprite de brilho redondo (começa desativado). Ele cresce a partir do farol.")]
    [SerializeField] private SpriteRenderer lightGlow;
    [Tooltip("Objeto que agrupa as estrelas do fundo, para elas sumirem com o dia.")]
    [SerializeField] private Transform starsRoot;

    [Header("Cores")]
    [SerializeField] private Color glowColor = new Color(1f, 0.88f, 0.55f, 0.9f);
    [SerializeField] private Color dawnSky = new Color(0.55f, 0.75f, 0.95f);

    [Header("Tempo e tamanho")]
    [SerializeField] private float duration = 5.5f;
    [SerializeField] private float maxGlowScale = 70f;

    [SerializeField] private AudioClip finaleSound;

    public float Duration => duration;

    public void Play()
    {
        StartCoroutine(FinaleRoutine());
    }

    private IEnumerator FinaleRoutine()
    {
        AudioManager.Instance?.PlaySFX(finaleSound);

        Camera cam = Camera.main;
        Color startSky = cam != null ? cam.backgroundColor : Color.black;

        SpriteRenderer[] stars = starsRoot != null
            ? starsRoot.GetComponentsInChildren<SpriteRenderer>()
            : new SpriteRenderer[0];
        Color[] starColors = new Color[stars.Length];
        for (int i = 0; i < stars.Length; i++) starColors[i] = stars[i].color;

        Vector3 beaconScale = transform.localScale;
        if (lightGlow != null) lightGlow.gameObject.SetActive(true);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);

            // A luz nasce pequena no farol e vai se espalhando cada vez mais rápido pelo céu
            float grow = k * k;
            if (lightGlow != null)
            {
                lightGlow.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, maxGlowScale, grow);
                Color c = glowColor;
                c.a = glowColor.a * Mathf.Lerp(1f, 0.4f, k); // suaviza enquanto o céu clareia
                lightGlow.color = c;
            }

            // O céu começa a clarear logo depois da luz sair do farol
            float sky = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - duration * 0.35f) / (duration * 0.65f)));
            if (cam != null) cam.backgroundColor = Color.Lerp(startSky, dawnSky, sky);

            // As estrelas somem com o dia
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null) continue;
                Color sc = starColors[i];
                sc.a *= 1f - sky;
                stars[i].color = sc;
            }

            // O farol pulsa de energia
            transform.localScale = beaconScale * (1f + 0.12f * Mathf.Sin(t * 12f) * (1f - k));
            yield return null;
        }

        transform.localScale = beaconScale;
    }
}
