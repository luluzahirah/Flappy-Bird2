using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// State utama permainan. Dipakai bersama oleh semua script melalui GameManager.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Ready, Playing, GameOver }

    public static GameManager Instance { get; private set; }

    [Header("UI HUD")]
    public Text scoreText;
    public GameObject readyPanel;

    [Header("UI Game Over")]
    public GameObject gameOverPanel;
    public Text finalScoreText;
    public Text bestScoreText;

    [Header("Pengaturan")]
    public string playSceneName = "play";
    public string highScoreKey = "FlappyBird.HighScore";

    public GameState State { get; private set; } = GameState.Ready;
    public int Score { get; private set; }
    public int HighScore { get; private set; }

    // Dipanggil setiap kali state berubah supaya burung/pipa/tanah bisa ikut bereaksi.
    public event System.Action<GameState> StateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        HighScore = PlayerPrefs.GetInt(highScoreKey, 0);
    }

    private void Start()
    {
        // Pastikan tampilan awal scene selalu benar meskipun state default = Ready.
        if (readyPanel != null)
            readyPanel.SetActive(true);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        RefreshScoreUI();
        SetState(GameState.Ready);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Dipanggil Burung saat player tap/klik. Mengembalikan true jika tap boleh
    /// menghasilkan flap (Ready berubah jadi Playing, atau memang sedang Playing).
    /// </summary>
    public bool HandlePlayerTap()
    {
        if (State == GameState.Ready)
        {
            SetState(GameState.Playing);
            return true;
        }

        return State == GameState.Playing;
    }

    public void AddScore()
    {
        if (State != GameState.Playing)
            return;

        Score++;
        RefreshScoreUI();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPoint();
    }

    public void GameOver()
    {
        if (State != GameState.Playing)
            return;

        SetState(GameState.GameOver);

        if (Score > HighScore)
        {
            HighScore = Score;
            PlayerPrefs.SetInt(highScoreKey, HighScore);
            PlayerPrefs.Save();
        }

        if (finalScoreText != null)
            finalScoreText.text = Score.ToString();
        if (bestScoreText != null)
            bestScoreText.text = HighScore.ToString();
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayHit();
    }

    /// <summary>Dipasang pada tombol Play Again / Restart di Inspector (Button.onClick).</summary>
    public void RestartGame()
    {
        SceneManager.LoadScene(playSceneName);
    }

    private void SetState(GameState newState)
    {
        if (State == newState)
            return;

        State = newState;

        if (readyPanel != null)
            readyPanel.SetActive(newState == GameState.Ready);
        if (gameOverPanel != null && newState != GameState.GameOver)
            gameOverPanel.SetActive(false);

        if (StateChanged != null)
            StateChanged(newState);
    }

    private void RefreshScoreUI()
    {
        if (scoreText != null)
            scoreText.text = Score.ToString();
    }
}
