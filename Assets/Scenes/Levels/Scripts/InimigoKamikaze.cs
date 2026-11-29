using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Rigidbody2D))]
public class InimigoKamikaze : MonoBehaviour
{
    private enum State { Idle, WindUp, Charging }

    [Header("Vida")]
    public float maxHealth = 3f;
    private float currentHealth;

    [Header("Detecção")]
    public Transform player;
    public float detectionRange = 8f;       // 0 = sem limite de distância (só linha de visão)
    public LayerMask obstacleLayer;

    [Header("Alerta (antes de correr)")]
    public float windUpTime = 0.5f;

    [Header("Corrida")]
    public float moveSpeed = 3f;
    public float chargeSpeed = 7f;
    public float accelerationTime = 0.8f;
    public float maxChargeTime = 4f;

    [Header("Explosão")]
    public float explodeDistance = 0.9f;
    public float explosionRadius = 2f;
    public int explosionDamage = 2;
    public GameObject explosionEffectPrefab;
    public AudioClip explosionSound;
    public bool explodeWhenKilled = false;

    [Header("Pré-explosão (se preparando)")]
    public Sprite[] preExplosionFrames;        // sprites dele se preparando pra explodir
    public float preExplosionFrameTime = 0.1f; // tempo de cada frame
    public float preExplosionHoldTime = 0.1f;  // tempo extra no último frame antes de detonar
    public Color preExplosionColor = Color.white;
    public AudioClip preExplosionSound;        // opcional (ex: chiado de pavio)

    [Header("Feedback visual")]
    public Color warningColor = Color.red;
    public Color hitFlashColor = Color.white;
    public float hitFlashDuration = 0.1f;

    [Header("Áudio")]
    public AudioClip alertSound;
    public AudioClip deathSound;

    [Header("Animação")]
    public Sprite[] walkFrames;
    public float animationSpeed = 0.15f;
    public float chargeAnimationSpeed = 0.07f;
    private int currentFrame;
    private float animTimer;

    [HideInInspector] public Room parentRoom;

    private SpriteRenderer sr;
    private Rigidbody2D rb;
    private State state = State.Idle;
    private bool isDead;
    private bool exploding;                    // true durante a pré-explosão
    private float spawnDamageCooldown = 1.5f;
    private float stateTimer;
    private float hitFlashTimer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth;

        if (parentRoom == null)
            parentRoom = GetComponentInParent<Room>();
    }

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
    }

    void Update()
    {
        if (isDead || exploding) return;   // durante a pré-explosão, só a rotina mexe no sprite

        if (spawnDamageCooldown > 0f)
            spawnDamageCooldown -= Time.deltaTime;

        if (state == State.WindUp)
        {
            stateTimer += Time.deltaTime;
            if (stateTimer >= windUpTime)
            {
                state = State.Charging;
                stateTimer = 0f;
            }
        }

        UpdateColor();
        AnimateWalk();
    }

    void FixedUpdate()
    {
        if (isDead) return;

        // Preparando a explosão: fica parado
        if (exploding)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (player == null) return;

        if (spawnDamageCooldown > 0f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (parentRoom != null && CameraController.Instance != null &&
            (CameraController.Instance.CurrentRoom != parentRoom || !parentRoom.IsActive))
        {
            rb.linearVelocity = Vector2.zero;
            state = State.Idle;
            return;
        }

        switch (state)
        {
            case State.Idle:
                rb.linearVelocity = Vector2.zero;
                if (CanSeePlayer()) StartWindUp();
                break;

            case State.WindUp:
                rb.linearVelocity = Vector2.zero;
                FacePlayer();
                break;

            case State.Charging:
                Charge();
                break;
        }
    }

    // ---------------- ESTADOS ----------------
    void StartWindUp()
    {
        state = State.WindUp;
        stateTimer = 0f;

        if (alertSound != null)
            AudioSource.PlayClipAtPoint(alertSound, transform.position);
    }

    void Charge()
    {
        stateTimer += Time.fixedDeltaTime;

        float k = Mathf.Clamp01(stateTimer / accelerationTime);
        float speed = Mathf.Lerp(moveSpeed, chargeSpeed, k);

        Vector2 toPlayer = player.position - transform.position;
        rb.linearVelocity = toPlayer.normalized * speed;

        if (toPlayer.x != 0f) sr.flipX = toPlayer.x < 0f;

        if (toPlayer.magnitude <= explodeDistance || stateTimer >= maxChargeTime)
            Explode();
    }

    void FacePlayer()
    {
        float dx = player.position.x - transform.position.x;
        if (dx != 0f) sr.flipX = dx < 0f;
    }

    bool CanSeePlayer()
    {
        Vector2 origin = transform.position;
        Vector2 target = player.position;

        if (detectionRange > 0f && Vector2.Distance(origin, target) > detectionRange)
            return false;

        return Physics2D.Linecast(origin, target, obstacleLayer).collider == null;
    }

    // ---------------- EXPLOSÃO ----------------

    // Inicia a sequência: pré-explosão -> BOOM
    void Explode()
    {
        if (isDead || exploding) return;

        exploding = true;
        rb.linearVelocity = Vector2.zero;
        StartCoroutine(PreExplosionRoutine());
    }

    IEnumerator PreExplosionRoutine()
    {
        sr.color = preExplosionColor;

        if (preExplosionSound != null)
            AudioSource.PlayClipAtPoint(preExplosionSound, transform.position);

        if (preExplosionFrames != null && preExplosionFrames.Length > 0)
        {
            foreach (Sprite frame in preExplosionFrames)
            {
                sr.sprite = frame;
                yield return new WaitForSeconds(preExplosionFrameTime);
            }
        }

        if (preExplosionHoldTime > 0f)
            yield return new WaitForSeconds(preExplosionHoldTime);

        DoExplosion();
    }

    void DoExplosion()
    {
        isDead = true;

        if (explosionSound != null)
            AudioSource.PlayClipAtPoint(explosionSound, transform.position);

        if (explosionEffectPrefab != null)
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);

        HashSet<PlayerHealth> damaged = new HashSet<PlayerHealth>();
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);

        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;

            PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph != null && damaged.Add(ph))
                ph.TakeDamage(explosionDamage);
        }

        Finish();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead || exploding || spawnDamageCooldown > 0f) return;
        if (state == State.Idle) return;

        if (collision.gameObject.CompareTag("Player"))
            Explode();
    }

    // ---------------- DANO / MORTE ----------------
    public void TakeDamage(float amount)
    {
        if (isDead || exploding) return;   // já está detonando, não dá pra impedir

        currentHealth -= amount;
        hitFlashTimer = hitFlashDuration;

        if (state == State.Idle) StartWindUp();

        if (currentHealth <= 0f)
        {
            if (explodeWhenKilled) Explode();
            else Die();
        }
    }

    void Die()
    {
        isDead = true;
        rb.linearVelocity = Vector2.zero;

        if (deathSound != null)
            AudioSource.PlayClipAtPoint(deathSound, transform.position);

        HpDrop hpDrop = GetComponent<HpDrop>();
        if (hpDrop != null) hpDrop.Dropar();

        Finish();
    }

    void Finish()
    {
        if (parentRoom != null)
            parentRoom.NotifyEnemyDefeated(gameObject);

        Destroy(gameObject);
    }

    // ---------------- VISUAL ----------------
    void UpdateColor()
    {
        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            sr.color = hitFlashColor;
            return;
        }

        if (state == State.Idle)
        {
            sr.color = Color.white;
            return;
        }

        float rate = state == State.WindUp ? 10f : 20f;
        bool on = Mathf.Repeat(Time.time * rate, 1f) < 0.5f;
        sr.color = on ? warningColor : Color.white;
    }

    void AnimateWalk()
    {
        if (walkFrames == null || walkFrames.Length == 0) return;
        if (state != State.Charging) return;

        animTimer += Time.deltaTime;
        if (animTimer >= chargeAnimationSpeed)
        {
            animTimer = 0f;
            currentFrame = (currentFrame + 1) % walkFrames.Length;
            sr.sprite = walkFrames[currentFrame];
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, explodeDistance);
    }
}