using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Menampilkan logo developer + logo game saat scene splash dibuka,
/// lalu berpindah otomatis ke scene "play" setelah ±3 detik.
/// </summary>
public class SplashManager : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Lama logo terlihat penuh. Total durasi ≈ fade in + ini + fade out.")]
    public float displayDuration = 2.2f;
    public float fadeDuration = 0.4f;

    [Header("Referensi")]
    public CanvasGroup canvasGroup;
    public string targetScene = "play";

    private void Start()
    {
        StartCoroutine(SplashSequence());
    }

    // Urutan: fade in -> tunggu -> fade out -> ganti scene.
    private IEnumerator SplashSequence()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        yield return Fade(0f, 1f, fadeDuration);
        yield return new WaitForSeconds(displayDuration);
        yield return Fade(1f, 0f, fadeDuration);

        SceneManager.LoadScene(targetScene);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (canvasGroup == null || duration <= 0f)
            yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }
}
