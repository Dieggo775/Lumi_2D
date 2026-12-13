using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Guarda o estado do jogo entre as fases: vidas, pontos, moedas, checkpoint e fase atual.
/// Existe só um (singleton) e ele sobrevive à troca de cenas.
///
/// Coloque o prefab do GameManager em TODAS as fases; as cópias extras se destroem sozinhas.
/// Isso permite dar Play direto em qualquer fase durante os testes.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Regras")]
    [SerializeField] private int startingLives = 3;
    [SerializeField] private int maxLives = 5;
    [Tooltip("A cada X moedas o jogador ganha uma vida extra.")]
    [SerializeField] private int coinsForExtraLife = 50;

    [Header("Cenas (os nomes precisam estar no Build Settings)")]
    [Tooltip("Fases em ordem, da mais fácil para a mais difícil.")]
    [SerializeField] private string[] levelScenes = { "Level1", "Level2", "Level3" };
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private string gameOverScene = "GameOver";
    [SerializeField] private string victoryScene = "Victory";

    [Header("Tempos")]
    [SerializeField] private float gameOverDelay = 1.5f;
    [SerializeField] private float levelCompleteDelay = 1.5f;

    [Header("Sons")]
    [SerializeField] private AudioClip extraLifeSound;
    [SerializeField] private AudioClip gameOverSound;
    [SerializeField] private AudioClip levelCompleteSound;

    public int Lives { get; private set; }
    public int Score { get; private set; }
    public int Coins { get; private set; }
    public int CurrentLevelNumber => Array.IndexOf(levelScenes, SceneManager.GetActiveScene().name) + 1;
    public int TotalLevels => levelScenes.Length;

    /// <summary>Disparado sempre que vidas, pontos ou moedas mudam. O HUD escuta este evento.</summary>
    public event Action OnStatsChanged;

    private Vector3? checkpoint;
    private bool isChangingScene;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        ResetStats();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isChangingScene = false;
        Time.timeScale = 1f;
    }

    // ---------------------------------------------------------------- Status

    public void ResetStats()
    {
        Lives = startingLives;
        Score = 0;
        Coins = 0;
        checkpoint = null;
        OnStatsChanged?.Invoke();
    }

    public void AddScore(int amount)
    {
        Score += amount;
        OnStatsChanged?.Invoke();
    }

    public void AddCoins(int amount)
    {
        int before = Coins / coinsForExtraLife;
        Coins += amount;
        Score += amount * 10;

        if (coinsForExtraLife > 0 && Coins / coinsForExtraLife > before)
            AddLife();

        OnStatsChanged?.Invoke();
    }

    public void AddLife()
    {
        if (Lives >= maxLives) { AddScore(500); return; }
        Lives++;
        AudioManager.Instance?.PlaySFX(extraLifeSound);
        OnStatsChanged?.Invoke();
    }

    public void LoseLife()
    {
        if (isChangingScene) return;

        Lives = Mathf.Max(0, Lives - 1);
        OnStatsChanged?.Invoke();

        if (Lives <= 0)
            StartCoroutine(GameOverRoutine());
    }

    // ---------------------------------------------------------------- Checkpoint

    public void SetCheckpoint(Vector3 position)
    {
        checkpoint = position;
    }

    /// <summary>Retorna o checkpoint salvo ou, se não houver, a posição informada.</summary>
    public Vector3 GetRespawnPoint(Vector3 fallback)
    {
        return checkpoint ?? fallback;
    }

    // ---------------------------------------------------------------- Fluxo de cenas

    public void CompleteLevel() => CompleteLevel(levelCompleteDelay);

    /// <summary>Termina a fase e espera "delay" segundos antes de carregar a próxima.</summary>
    public void CompleteLevel(float delay)
    {
        if (isChangingScene) return;
        StartCoroutine(LevelCompleteRoutine(delay));
    }

    private IEnumerator LevelCompleteRoutine(float delay)
    {
        isChangingScene = true;
        DisablePlayer();
        AudioManager.Instance?.PlaySFX(levelCompleteSound);
        yield return new WaitForSeconds(delay);

        checkpoint = null;
        int nextIndex = CurrentLevelNumber; // CurrentLevelNumber já é índice + 1

        if (nextIndex >= 1 && nextIndex < levelScenes.Length)
            SceneManager.LoadScene(levelScenes[nextIndex]);
        else
            SceneManager.LoadScene(victoryScene);
    }

    private IEnumerator GameOverRoutine()
    {
        isChangingScene = true;
        DisablePlayer();
        AudioManager.Instance?.StopMusic();
        AudioManager.Instance?.PlaySFX(gameOverSound);
        yield return new WaitForSeconds(gameOverDelay);
        SceneManager.LoadScene(gameOverScene);
    }

    public void StartNewGame()
    {
        ResetStats();
        SceneManager.LoadScene(levelScenes[0]);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    private static void DisablePlayer()
    {
#if UNITY_2022_2_OR_NEWER
        PlayerController player = FindAnyObjectByType<PlayerController>();
#else
        PlayerController player = FindObjectOfType<PlayerController>();
#endif
        if (player != null) player.SetControlsEnabled(false);
    }
}
