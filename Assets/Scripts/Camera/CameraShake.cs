using UnityEngine;

/// <summary>
/// Tremida de câmera para dar impacto ao dano e explosões.
/// Coloque na Main Camera junto com o CameraFollow, que aplica o deslocamento.
///
/// Uso:  CameraShake.Instance?.Shake(0.2f, 0.15f);
/// </summary>
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    public Vector3 CurrentOffset { get; private set; }

    private float timeLeft;
    private float duration;
    private float magnitude;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Shake(float shakeMagnitude, float shakeDuration)
    {
        // Se já está tremendo, mantém a tremida mais forte
        magnitude = timeLeft > 0f ? Mathf.Max(magnitude, shakeMagnitude) : shakeMagnitude;
        duration = shakeDuration;
        timeLeft = shakeDuration;
    }

    private void Update()
    {
        if (timeLeft <= 0f)
        {
            CurrentOffset = Vector3.zero;
            return;
        }

        timeLeft -= Time.deltaTime;
        float strength = magnitude * Mathf.Clamp01(timeLeft / duration); // diminui com o tempo
        Vector2 random = Random.insideUnitCircle * strength;
        CurrentOffset = new Vector3(random.x, random.y, 0f);
    }
}
