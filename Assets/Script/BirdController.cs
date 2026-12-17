using UnityEngine;

/// <summary>
/// Mengontrol burung: flap saat tap/klik, rotasi mengikuti kecepatan vertikal,
/// memicu animasi + suara, serta mendeteksi tabrakan dan zona skor.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class BirdController : MonoBehaviour
{
    [Header("Fisika Terbang")]
    public float flapForce = 5.5f;
    public float gravityScale = 2f;
    public float maxFallSpeed = -9f;

    [Header("Rotasi")]
    public float tiltUpAngle = 25f;
    public float tiltDownAngle = -75f;
    public float tiltSmooth = 8f;

    [Header("Input")]
    [Tooltip("Jeda minimal antar-flap agar satu tap tidak dihitung dua kali (touch + mouse).")]
    public float tapCooldown = 0.08f;

    [Header("Animasi")]
    public Animator birdAnimator;

    private Rigidbody2D rb;
    private bool physicsActive;
    private float lastTapTime = -10f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    // Subscribe di Start (bukan OnEnable) karena semua Awake sudah selesai sebelum Start,
    // sehingga GameManager.Instance pasti sudah tersedia.
    private void Start()
    {
        SetPhysicsActive(false);
        transform.rotation = Quaternion.identity;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged += OnStateChanged;
            OnStateChanged(GameManager.Instance.State);
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnStateChanged;
    }

    private void Update()
    {
        if (!IsTapPressed())
            return;

        if (Time.time - lastTapTime < tapCooldown)
            return;

        if (GameManager.Instance == null)
            return;

        // Tap pertama (Ready) sekaligus memulai permainan.
        if (GameManager.Instance.HandlePlayerTap())
            Flap();
    }

    private void FixedUpdate()
    {
        if (!physicsActive)
            return;

        Vector2 velocity = GetVelocity();

        // Batasi kecepatan jatuh supaya tidak terlalu cepat menembus pipa.
        if (velocity.y < maxFallSpeed)
        {
            velocity.y = maxFallSpeed;
            SetVelocity(velocity);
        }

        // Sudut mengikuti kecepatan vertikal: naik -> mendongak, jatuh -> menukik.
        float normalized = Mathf.InverseLerp(maxFallSpeed, flapForce, velocity.y);
        float targetAngle = Mathf.Lerp(tiltDownAngle, tiltUpAngle, normalized);
        float angle = Mathf.LerpAngle(rb.rotation, targetAngle, tiltSmooth * Time.fixedDeltaTime);
        rb.MoveRotation(angle);
    }

    // Cek input layar sentuh Android sekaligus mouse/spasi untuk testing di Editor.
    private bool IsTapPressed()
    {
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            return true;

        if (Input.GetMouseButtonDown(0))
            return true;

        if (Input.GetKeyDown(KeyCode.Space))
            return true;

        return false;
    }

    private void Flap()
    {
        lastTapTime = Time.time;

        if (!physicsActive)
            SetPhysicsActive(true);

        Vector2 velocity = GetVelocity();
        velocity.y = flapForce;
        SetVelocity(velocity);

        if (birdAnimator != null)
            birdAnimator.SetTrigger("Flap");

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWing();
    }

    private void SetPhysicsActive(bool active)
    {
        physicsActive = active;
        rb.simulated = active;

        if (!active)
            SetVelocity(Vector2.zero);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!physicsActive)
            return;

        // Tabrak pipa atau tanah -> Game Over.
        if (collision.gameObject.CompareTag("Pipe") || collision.gameObject.CompareTag("Ground"))
        {
            if (GameManager.Instance != null)
                GameManager.Instance.GameOver();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!physicsActive)
            return;

        // Lewat celah pipa -> tambah skor. Nonaktifkan trigger agar tidak dihitung dua kali.
        if (other.CompareTag("ScoreZone"))
        {
            other.enabled = false;

            if (GameManager.Instance != null)
                GameManager.Instance.AddScore();
        }
    }

    private void OnStateChanged(GameManager.GameState newState)
    {
        switch (newState)
        {
            case GameManager.GameState.Playing:
                if (!physicsActive)
                    SetPhysicsActive(true);
                break;

            case GameManager.GameState.GameOver:
                SetVelocity(Vector2.zero);
                rb.simulated = false;
                physicsActive = false;
                break;

            default:
                SetPhysicsActive(false);
                transform.rotation = Quaternion.identity;
                break;
        }
    }

    // Helper agar kompatibel dengan Unity versi lama (velocity) dan Unity 6+ (linearVelocity).
    private Vector2 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    private void SetVelocity(Vector2 value)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = value;
#else
        rb.velocity = value;
#endif
    }
}
