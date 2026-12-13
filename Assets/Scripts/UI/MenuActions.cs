using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Funções para os botões dos menus (Menu Principal, Game Over, Vitória).
/// No botão: On Click () -> arraste o objeto com este script -> escolha a função.
/// </summary>
public class MenuActions : MonoBehaviour
{
    [Tooltip("Usado só se não existir GameManager (ex.: abrindo o jogo pelo menu).")]
    [SerializeField] private string firstLevelScene = "Level1";
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Texto de pontuação final (opcional, para Game Over / Vitória)")]
    [SerializeField] private TMPro.TMP_Text finalScoreText;

    [SerializeField] private AudioClip clickSound;

    [Tooltip("Botão Sair: escondido na versão de navegador, onde não dá para fechar o jogo.")]
    [SerializeField] private GameObject quitButton;

    private void Start()
    {
        Time.timeScale = 1f;
#if UNITY_WEBGL
        if (quitButton != null) quitButton.SetActive(false);
#endif
        if (finalScoreText != null && GameManager.Instance != null)
            finalScoreText.text = $"Pontuação: {GameManager.Instance.Score}\nMoedas: {GameManager.Instance.Coins}";
    }

    public void StartGame()
    {
        Click();
        if (GameManager.Instance != null)
            GameManager.Instance.StartNewGame();
        else
            SceneManager.LoadScene(firstLevelScene); // o GameManager da fase será criado lá
    }

    public void BackToMenu()
    {
        Click();
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
        Click();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Click()
    {
        AudioManager.Instance?.PlaySFX(clickSound);
    }
}
