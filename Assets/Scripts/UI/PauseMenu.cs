using UnityEngine;

/// <summary>
/// Pausa com Esc (ou P). Mostra/esconde o painel de pausa e congela o tempo do jogo.
/// Coloque no Canvas do HUD e arraste o painel de pausa (começa desativado).
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;

    public bool IsPaused { get; private set; }

    private void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    /// <summary>Botão "Menu" do painel de pausa.</summary>
    public void QuitToMenu()
    {
        Resume();
        if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    private void OnDestroy()
    {
        // Garante que o jogo não fique congelado ao trocar de cena pausado
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
