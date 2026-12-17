using UnityEngine;

/// <summary>
/// Infinite scrolling: menggerakkan dua tile ground (dan opsional dua tile background)
/// ke kiri terus-menerus. Tile yang keluar layar kiri dipindah ke kanan.
/// </summary>
public class GroundLooper : MonoBehaviour
{
    [Header("Ground (dua tile bersebelahan)")]
    public Transform groundA;
    public Transform groundB;
    public float groundSpeed = 2.5f;
    [Tooltip("Lebar satu tile ground dalam world unit (sama dengan lebar sprite setelah diskalakan).")]
    public float groundTileWidth = 6f;

    [Header("Background (opsional)")]
    public Transform backgroundA;
    public Transform backgroundB;
    public float backgroundSpeed = 0.5f;
    [Tooltip("Lebar satu tile background dalam world unit.")]
    public float backgroundTileWidth = 12f;

    private bool canScroll;

    private void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnStateChanged;
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged += OnStateChanged;
            OnStateChanged(GameManager.Instance.State);
        }
    }

    private void Update()
    {
        if (!canScroll)
            return;

        ScrollPair(groundA, groundB, groundSpeed, groundTileWidth);
        ScrollPair(backgroundA, backgroundB, backgroundSpeed, backgroundTileWidth);
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        // Tanah & background bergerak saat Ready (kesan dunia hidup) dan Playing.
        // Berhenti saat Game Over.
        canScroll = state == GameManager.GameState.Ready ||
                    state == GameManager.GameState.Playing;
    }

    private void ScrollPair(Transform a, Transform b, float speed, float tileWidth)
    {
        if (a == null || b == null || tileWidth <= 0f)
            return;

        float distance = speed * Time.deltaTime;
        a.position += Vector3.left * distance;
        b.position += Vector3.left * distance;

        // Jika tile sudah keluar layar kiri, pindahkan ke belakang tile pasangannya.
        if (a.position.x <= -tileWidth)
            a.position += Vector3.right * (tileWidth * 2f);

        if (b.position.x <= -tileWidth)
            b.position += Vector3.right * (tileWidth * 2f);
    }
}
