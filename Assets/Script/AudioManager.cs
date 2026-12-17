using UnityEngine;

/// <summary>
/// Memutar efek suara (SFX) memakai satu AudioSource + PlayOneShot:
/// flap/terbang, dapat poin, dan menabrak.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Clips")]
    public AudioClip wingClip;
    public AudioClip pointClip;
    public AudioClip hitClip;

    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    private AudioSource source;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.volume = 1f; // volume per-efek diatur lewat parameter PlayOneShot
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void PlayWing() => Play(wingClip);

    public void PlayPoint() => Play(pointClip);

    public void PlayHit() => Play(hitClip);

    private void Play(AudioClip clip)
    {
        if (source == null || clip == null)
            return;

        source.PlayOneShot(clip, sfxVolume);
    }
}
