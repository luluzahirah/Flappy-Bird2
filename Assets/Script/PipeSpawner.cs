using UnityEngine;
using System.Collections;

/// <summary>
/// Memunculkan prefab pipa secara berkala di sisi kanan layar dengan posisi Y acak
/// selama state Playing. Berhenti total saat Game Over.
/// </summary>
public class PipeSpawner : MonoBehaviour
{
    [Header("Prefab")]
    public GameObject pipePrefab;

    [Header("Posisi & Waktu Spawn")]
    [Tooltip("Posisi X (world) tempat pipa muncul.")]
    public float spawnX = 4f;
    [Tooltip("Jarak waktu antar pipa (detik).")]
    public float spawnInterval = 1.6f;
    [Tooltip("Jeda sebelum pipa pertama muncul setelah game dimulai.")]
    public float firstSpawnDelay = 0.6f;

    [Header("Celah Pipa")]
    public float gapSize = 2.2f;
    [Tooltip("Batas bawah titik tengah celah (Y).")]
    public float minCenterY = -0.8f;
    [Tooltip("Batas atas titik tengah celah (Y).")]
    public float maxCenterY = 2.0f;

    private Coroutine spawnRoutine;

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= OnStateChanged;
        }

        StopSpawnLoop();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged += OnStateChanged;
            OnStateChanged(GameManager.Instance.State);
        }
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Playing)
        {
            if (spawnRoutine == null)
                spawnRoutine = StartCoroutine(SpawnLoop());
        }
        else
        {
            StopSpawnLoop();
        }
    }

    private void StopSpawnLoop()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }

    private IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(firstSpawnDelay);

        while (GameManager.Instance != null &&
               GameManager.Instance.State == GameManager.GameState.Playing)
        {
            SpawnPipe();
            yield return new WaitForSeconds(spawnInterval);
        }

        spawnRoutine = null;
    }

    private void SpawnPipe()
    {
        if (pipePrefab == null)
        {
            Debug.LogWarning("PipeSpawner: field 'pipePrefab' belum diisi di Inspector.");
            return;
        }

        Vector3 spawnPosition = new Vector3(spawnX, 0f, 0f);
        GameObject pipeObject = Instantiate(pipePrefab, spawnPosition, Quaternion.identity);

        PipeMover mover = pipeObject.GetComponent<PipeMover>();
        if (mover != null)
        {
            // Acak posisi celah dalam batas aman (di atas ground dan di bawah layar atas).
            mover.gapSize = gapSize;
            float centerY = Random.Range(minCenterY, maxCenterY);
            mover.Configure(centerY);
        }
    }
}
