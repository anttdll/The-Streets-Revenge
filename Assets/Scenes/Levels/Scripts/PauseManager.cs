using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance;
    public static bool IsPaused { get; private set; }

    [Header("UI")]
    public GameObject pausePanel;

    [Header("Opções")]
    public GameObject optionsPanel;   // arraste aqui o painel que tem os sliders

    [Header("Teclas")]
    public KeyCode pauseKey = KeyCode.Escape;
    public KeyCode altPauseKey = KeyCode.P;

    [Header("Cenas")]
    public string menuScene = "Menu";
    public string restartScene = "1";

    [Header("Opções")]
    public bool pauseAudio = false;   // deixe DESMARCADO, senão a música congela
    public SettingsMenu settings;

    private void Awake()
    {
        Instance = this;
        IsPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(pauseKey) && !Input.GetKeyDown(altPauseKey)) return;

        // painel de opções aberto: Esc/P não fazem nada, o pause continua na tela
        if (optionsPanel != null && optionsPanel.activeInHierarchy) return;

        if (IsPaused) Resume();
        else if (CanPause()) Pause();
    }

    private bool CanPause()
    {
        if (SceneTransition.IsRunning) return false;

        if (VictoryManager.Instance != null &&
            VictoryManager.Instance.victoryPanel != null &&
            VictoryManager.Instance.victoryPanel.activeSelf) return false;

        if (GameOverManager.Instance != null &&
            GameOverManager.Instance.gameOverPanel != null &&
            GameOverManager.Instance.gameOverPanel.activeSelf) return false;

        return true;
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        if (pauseAudio) AudioListener.pause = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        if (settings != null) settings.Close();
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (settings != null) settings.Close();
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void Restart()
    {
        if (GameData.Instance != null) GameData.Instance.ResetGame();

        IsPaused = false;
        AudioListener.pause = false;
        SceneTransition.Go(restartScene, false);
    }

    public void GoToMenu()
    {
        if (GameData.Instance != null) GameData.Instance.ResetGame();

        IsPaused = false;
        AudioListener.pause = false;
        SceneTransition.Go(menuScene, false);
    }

    public void Quit()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        IsPaused = false;
        AudioListener.pause = false;
    }
}