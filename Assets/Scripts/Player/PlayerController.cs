using System.Collections;
using UnityEngine;

/// <summary>
/// Controle do personagem: andar, correr, pular, escalar, levar dano e renascer.
///
/// Controles (Input Manager padrão):
///   A/D ou setas  -> andar
///   Shift         -> correr
///   Espaço        -> pular (segurar = pulo mais alto)
///   W/S ou setas  -> subir/descer escadas
///
/// Parâmetros esperados no Animator:
///   Speed (float), VerticalSpeed (float), IsGrounded (bool),
///   IsClimbing (bool), ClimbSpeed (float), Hurt (trigger)
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 8.5f;
    [SerializeField] private float acceleration = 60f;
    [SerializeField] private float deceleration = 70f;

    [Header("Pulo")]
    [SerializeField] private float jumpForce = 13f;
    [Tooltip("Tempo em que ainda dá para pular depois de sair da beirada.")]
    [SerializeField] private float coyoteTime = 0.1f;
    [Tooltip("Tempo em que o botão de pulo fica 'guardado' antes de tocar o chão.")]
    [SerializeField] private float jumpBufferTime = 0.12f;
    [Tooltip("Quanto da velocidade sobra ao soltar o botão no meio do pulo.")]
    [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
    [SerializeField] private float fallGravityMultiplier = 1.8f;
    [SerializeField] private float maxFallSpeed = 18f;

    [Header("Escalada")]
    [SerializeField] private float climbSpeed = 4f;
    [SerializeField] private float climbHorizontalSpeed = 2.5f;

    [Header("Detecção de chão")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Comemoração (fim do jogo)")]
    [SerializeField] private float celebrateJumpForce = 9f;

    [Header("Queda")]
    [Tooltip("Abaixo desta altura conta como queda, mesmo se a zona de queda falhar.")]
    [SerializeField] private float fallLimitY = -8f;

    [Header("Dano")]
    [SerializeField] private float invincibilityTime = 1.5f;
    [SerializeField] private Vector2 knockbackForce = new Vector2(6f, 8f);
    [SerializeField] private float knockbackControlLockTime = 0.25f;

    [Header("Sons")]
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip fallSound;

    [Header("Efeitos (opcional)")]
    [SerializeField] private ParticleSystem jumpDust;
    [SerializeField] private ParticleSystem landDust;

    // Componentes
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;

    // Entrada
    private float inputX;
    private float inputY;
    private bool runHeld;

    // Estado
    private bool isGrounded;
    private bool wasGrounded;
    private float coyoteCounter;
    private float jumpBufferCounter;
    private int ladderContacts;
    private bool isClimbing;
    private bool isInvincible;
    private float controlLockTimer;
    private bool controlsDisabled;
    private float defaultGravity;
    private Vector3 levelStartPosition;
    private bool celebrating;
    private MovingPlatform currentPlatform;
    private Coroutine invincibilityCoroutine;

    public bool IsInvincible => isInvincible;
    public float VerticalVelocity => rb.GetVelocity().y;

    // Hashes dos parâmetros do Animator (mais rápido que usar strings)
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    private static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int ClimbingHash = Animator.StringToHash("IsClimbing");
    private static readonly int ClimbSpeedHash = Animator.StringToHash("ClimbSpeed");
    private static readonly int HurtHash = Animator.StringToHash("Hurt");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        defaultGravity = rb.gravityScale;
        rb.freezeRotation = true;
    }

    private void Start()
    {
        // Guarda o início da fase: é para lá que volta se cair antes de pegar um checkpoint
        levelStartPosition = transform.position;

        // Se houver checkpoint salvo nesta fase, começa nele.
        if (GameManager.Instance != null)
            transform.position = GameManager.Instance.GetRespawnPoint(levelStartPosition);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return; // jogo pausado: ignora os comandos

        // Segurança: caiu muito fundo, conta como queda
        if (transform.position.y < fallLimitY)
            FallDeath();

        ReadInput();
        CheckGround();
        HandleTimers();
        HandleClimbState();
        HandleJump();
        HandleCelebration();
        HandleFacing();
        UpdateAnimator();
    }

    // ---------------------------------------------------------------- Comemoração

    /// <summary>Fim do jogo: trava os comandos e a Lumi fica pulando de alegria olhando para o alvo.</summary>
    public void Celebrate(Transform lookAt)
    {
        celebrating = true;
        controlsDisabled = true;
        StopClimbing();
        if (sr != null && lookAt != null) sr.flipX = lookAt.position.x < transform.position.x;
    }

    private void HandleCelebration()
    {
        // Pula de novo assim que toca o chão
        if (celebrating && isGrounded && rb.GetVelocity().y <= 0.1f)
            Jump(celebrateJumpForce);
    }

    private void FixedUpdate()
    {
        if (controlsDisabled)
        {
            rb.SetVelocity(new Vector2(0f, rb.GetVelocity().y));
            return;
        }

        if (controlLockTimer > 0f) return; // durante o empurrão do dano, a física manda

        Vector2 velocity = rb.GetVelocity();

        if (isClimbing)
        {
            rb.gravityScale = 0f;
            velocity.x = inputX * climbHorizontalSpeed;
            velocity.y = inputY * climbSpeed;
        }
        else
        {
            // Em plataforma móvel, o movimento do jogador é relativo à plataforma
            Vector2 platformVel = currentPlatform != null ? currentPlatform.Velocity : Vector2.zero;

            // Aceleração suave em vez de mudar a velocidade de uma vez
            float targetSpeed = inputX * (runHeld ? runSpeed : walkSpeed);
            float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
            velocity.x = Mathf.MoveTowards(velocity.x - platformVel.x, targetSpeed, rate * Time.fixedDeltaTime) + platformVel.x;

            // Acompanha a plataforma descendo, em vez de ficar "flutuando" atrás dela
            if (currentPlatform != null && isGrounded && velocity.y <= platformVel.y + 0.01f)
                velocity.y = platformVel.y;

            // Cai mais rápido do que sobe: o pulo fica mais "firme"
            rb.gravityScale = velocity.y < 0f ? defaultGravity * fallGravityMultiplier : defaultGravity;
            velocity.y = Mathf.Max(velocity.y, -maxFallSpeed);
        }

        rb.SetVelocity(velocity);
    }

    // ---------------------------------------------------------------- Entrada

    private void ReadInput()
    {
        if (controlsDisabled)
        {
            inputX = inputY = 0f;
            runHeld = false;
            return;
        }

        inputX = Input.GetAxisRaw("Horizontal");
        inputY = Input.GetAxisRaw("Vertical");
        runHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (Input.GetButtonDown("Jump"))
            jumpBufferCounter = jumpBufferTime;

        // Pulo variável: soltar o botão corta a subida
        if (Input.GetButtonUp("Jump") && rb.GetVelocity().y > 0f && !isClimbing)
        {
            Vector2 v = rb.GetVelocity();
            rb.SetVelocity(new Vector2(v.x, v.y * jumpCutMultiplier));
        }
    }

    // ---------------------------------------------------------------- Chão

    private void CheckGround()
    {
        wasGrounded = isGrounded;
        Vector2 checkPos = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position;
        isGrounded = Physics2D.OverlapCircle(checkPos, groundCheckRadius, groundLayer);

        if (isGrounded && !wasGrounded && landDust != null)
            landDust.Play();
    }

    private void HandleTimers()
    {
        coyoteCounter = isGrounded ? coyoteTime : coyoteCounter - Time.deltaTime;
        jumpBufferCounter -= Time.deltaTime;
        if (controlLockTimer > 0f) controlLockTimer -= Time.deltaTime;
    }

    // ---------------------------------------------------------------- Escalada

    private void HandleClimbState()
    {
        bool onLadder = ladderContacts > 0;

        if (onLadder && Mathf.Abs(inputY) > 0.1f && controlLockTimer <= 0f)
            isClimbing = true;

        // Chegou no chão segurando para baixo: solta da escada
        if (isClimbing && isGrounded && inputY < -0.1f)
            StopClimbing();

        if (!onLadder && isClimbing)
            StopClimbing();
    }

    private void StopClimbing()
    {
        isClimbing = false;
        rb.gravityScale = defaultGravity;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Ladder>() != null) ladderContacts++;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<Ladder>() != null) ladderContacts = Mathf.Max(0, ladderContacts - 1);
    }

    // ---------------------------------------------------------------- Pulo

    private void HandleJump()
    {
        if (jumpBufferCounter > 0f && (coyoteCounter > 0f || isClimbing) && !controlsDisabled)
            Jump(jumpForce);
    }

    private void Jump(float force)
    {
        if (isClimbing) StopClimbing();

        Vector2 v = rb.GetVelocity();
        rb.SetVelocity(new Vector2(v.x, force));

        jumpBufferCounter = 0f;
        coyoteCounter = 0f;

        AudioManager.Instance?.PlaySFX(jumpSound);
        if (jumpDust != null) jumpDust.Play();
    }

    /// <summary>Quique ao pisar em um inimigo.</summary>
    public void Bounce(float force = 10f)
    {
        Vector2 v = rb.GetVelocity();
        rb.SetVelocity(new Vector2(v.x, force));
    }

    // ---------------------------------------------------------------- Visual

    private void HandleFacing()
    {
        if (sr == null || Mathf.Abs(inputX) < 0.01f || controlLockTimer > 0f) return;
        sr.flipX = inputX < 0f;
    }

    private void UpdateAnimator()
    {
        if (anim == null) return;

        Vector2 v = rb.GetVelocity();
        anim.SetFloat(SpeedHash, Mathf.Abs(v.x));
        anim.SetFloat(VerticalSpeedHash, v.y);
        anim.SetBool(GroundedHash, isGrounded);
        anim.SetBool(ClimbingHash, isClimbing);
        // Para a animação de escalar "congelar" quando o jogador está parado na escada
        anim.SetFloat(ClimbSpeedHash, isClimbing ? Mathf.Abs(inputY) + Mathf.Abs(inputX) : 1f);
    }

    // ---------------------------------------------------------------- Dano e morte

    /// <summary>Chamado por inimigos e espinhos.</summary>
    public void TakeDamage(Vector2 sourcePosition)
    {
        if (isInvincible || controlsDisabled) return;

        AudioManager.Instance?.PlaySFX(hurtSound);
        if (anim != null) anim.SetTrigger(HurtHash);
        CameraShake.Instance?.Shake(0.15f, 0.2f);

        // Empurra o jogador para longe da origem do dano
        StopClimbing();
        float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
        rb.SetVelocity(new Vector2(knockbackForce.x * dir, knockbackForce.y));
        controlLockTimer = knockbackControlLockTime;

        StartInvincibility();
        GameManager.Instance?.LoseLife();
    }

    /// <summary>Chamado ao cair num buraco: perde uma vida e volta ao checkpoint.</summary>
    public void FallDeath()
    {
        if (controlsDisabled) return;

        AudioManager.Instance?.PlaySFX(fallSound);
        GameManager.Instance?.LoseLife();

        // Se ainda tem vidas, renasce. Se não, o GameManager troca de cena.
        if (GameManager.Instance == null || GameManager.Instance.Lives > 0)
            Respawn();
    }

    private void Respawn()
    {
        Vector3 point = GameManager.Instance != null
            ? GameManager.Instance.GetRespawnPoint(levelStartPosition)
            : levelStartPosition;

        transform.position = point;
        rb.SetVelocity(Vector2.zero);
        StopClimbing();
        StartInvincibility();
    }

    private void StartInvincibility()
    {
        // Reinicia a contagem se já estava invencível (ex.: levou dano e logo caiu no buraco)
        if (invincibilityCoroutine != null) StopCoroutine(invincibilityCoroutine);
        invincibilityCoroutine = StartCoroutine(InvincibilityRoutine());
    }

    // ---------------------------------------------------------------- Plataformas móveis

    public void SetPlatform(MovingPlatform platform) => currentPlatform = platform;

    public void ClearPlatform(MovingPlatform platform)
    {
        if (currentPlatform == platform) currentPlatform = null;
    }

    private IEnumerator InvincibilityRoutine()
    {
        isInvincible = true;
        float elapsed = 0f;

        // Pisca o sprite enquanto está invencível
        while (elapsed < invincibilityTime)
        {
            if (sr != null) sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }

        if (sr != null) sr.enabled = true;
        isInvincible = false;
    }

    /// <summary>Trava o jogador (fim de fase, game over, cutscene).</summary>
    public void SetControlsEnabled(bool enabled)
    {
        controlsDisabled = !enabled;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
