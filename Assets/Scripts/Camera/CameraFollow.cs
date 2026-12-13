using UnityEngine;

/// <summary>
/// Câmera que segue o jogador com suavidade, olha um pouco à frente na direção do movimento
/// e não sai dos limites da fase.
///
/// Coloque na Main Camera. (Alternativa: o pacote Cinemachine faz isso sem código.)
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1f);
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Olhar à frente")]
    [SerializeField] private float lookAheadDistance = 1.5f;
    [SerializeField] private float lookAheadSpeed = 3f;

    [Header("Limites da fase (opcional)")]
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minBounds = new Vector2(-10f, -5f);
    [SerializeField] private Vector2 maxBounds = new Vector2(100f, 20f);

    private Vector3 velocity;
    private float currentLookAhead;
    private Vector3 lastTargetPos;
    private CameraShake shake;
    private Camera cam;

    private void Start()
    {
        cam = GetComponent<Camera>();
        shake = GetComponent<CameraShake>();

        if (target == null)
        {
            PlayerController player = FindPlayer();
            if (player != null) target = player.transform;
        }

        if (target != null)
        {
            lastTargetPos = target.position;
            Vector3 start = target.position + (Vector3)offset;
            transform.position = new Vector3(start.x, start.y, transform.position.z);
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // Direção em que o alvo está andando
        float deltaX = target.position.x - lastTargetPos.x;
        lastTargetPos = target.position;
        if (Mathf.Abs(deltaX) > 0.001f)
        {
            float wanted = Mathf.Sign(deltaX) * lookAheadDistance;
            currentLookAhead = Mathf.Lerp(currentLookAhead, wanted, lookAheadSpeed * Time.deltaTime);
        }

        Vector3 desired = target.position + (Vector3)offset + Vector3.right * currentLookAhead;
        desired.z = transform.position.z;

        Vector3 pos = Vector3.SmoothDamp(transform.position - ShakeOffset(), desired, ref velocity, smoothTime);

        if (useBounds && cam != null && cam.orthographic)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            pos.x = Mathf.Clamp(pos.x, minBounds.x + halfW, Mathf.Max(minBounds.x + halfW, maxBounds.x - halfW));
            pos.y = Mathf.Clamp(pos.y, minBounds.y + halfH, Mathf.Max(minBounds.y + halfH, maxBounds.y - halfH));
        }

        transform.position = pos + ShakeOffset();
    }

    private Vector3 ShakeOffset() => shake != null ? shake.CurrentOffset : Vector3.zero;

    private static PlayerController FindPlayer()
    {
#if UNITY_2022_2_OR_NEWER
        return FindAnyObjectByType<PlayerController>();
#else
        return FindObjectOfType<PlayerController>();
#endif
    }

    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.green;
        Vector3 center = (minBounds + maxBounds) / 2f;
        Vector3 size = maxBounds - minBounds;
        Gizmos.DrawWireCube(center, size);
    }
}
