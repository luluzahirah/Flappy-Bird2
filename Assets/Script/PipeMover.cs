using UnityEngine;

/// <summary>
/// Menempel pada root prefab pipa (PipePair). Mengatur posisi pipa atas/bawah
/// sesuai celah, menggerakkan pipa ke kiri, dan menghancurkannya setelah keluar layar.
/// </summary>
public class PipeMover : MonoBehaviour
{
    [Header("Referensi Anak Prefab")]
    public Transform topPipe;
    public Transform bottomPipe;
    public Collider2D scoreZone;

    [Header("Pengaturan Gerak")]
    public float moveSpeed = 2.5f;
    public float destroyX = -4f;

    [Header("Celah Pipa")]
    public float gapSize = 2.2f;
    [Tooltip("Dipakai hanya jika tinggi SpriteRenderer pipa tidak bisa dibaca.")]
    public float fallbackPipeLength = 4.8f;

    private bool canMove;

    private void Start()
    {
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

    /// <summary>
    /// Dipanggil PipeSpawner sesaat setelah prefab di-instantiate.
    /// centerY = titik tengah celah pada sumbu Y.
    /// </summary>
    public void Configure(float centerY)
    {
        float length = GetPipeLength();
        float halfGap = gapSize * 0.5f;
        float x = transform.position.x;
        float z = transform.position.z;

        if (topPipe != null)
            topPipe.position = new Vector3(x, centerY + halfGap + length * 0.5f, z);

        if (bottomPipe != null)
            bottomPipe.position = new Vector3(x, centerY - halfGap - length * 0.5f, z);

        if (scoreZone != null)
        {
            // Sesuaikan ukuran trigger skor dengan tinggi celah.
            BoxCollider2D box = scoreZone as BoxCollider2D;
            if (box != null)
            {
                box.offset = Vector2.zero;
                box.size = new Vector2(Mathf.Max(0.6f, box.size.x), gapSize * 0.8f);
            }

            scoreZone.transform.position = new Vector3(x, centerY, z);
        }
    }

    private void Update()
    {
        if (!canMove)
            return;

        transform.position += Vector3.left * (moveSpeed * Time.deltaTime);

        // Hancurkan pipa setelah melewati batas kiri layar.
        if (transform.position.x < destroyX)
            Destroy(gameObject);
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        // Pipa berhenti bergerak saat Game Over / Ready.
        canMove = state == GameManager.GameState.Playing;
    }

    // Ambil tinggi sprite pipa (dalam world unit); jika gagal pakai nilai fallback.
    private float GetPipeLength()
    {
        if (topPipe != null)
        {
            SpriteRenderer sr = topPipe.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
                return sr.bounds.size.y;
        }

        return fallbackPipeLength;
    }
}
