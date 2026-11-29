using UnityEngine;
using UnityEngine.SceneManagement;

public class VictoryManager : MonoBehaviour
{
    public static VictoryManager Instance;

    [Header("UI")]
    public GameObject victoryPanel;

    [Header("Próxima cena")]
    public string nextSceneName;
    public string nextSceneName2;
    public string menu;
    public string Recomeca;

    private void Awake()
    {
        Instance = this;
        if (victoryPanel != null) victoryPanel.SetActive(false);
    }

    public void ShowVictory()
    {
        if (victoryPanel != null) victoryPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void GoToNextLevel()
    {
        // Se estiver na cena "2", vai pra nextSceneName2; senão, vai pra nextSceneName
        string target = SceneManager.GetActiveScene().name == "2" ? nextSceneName2 : nextSceneName;
        SceneTransition.Go(target, false);
    }

    public void Menuzin()
    {
        if (GameData.Instance != null)
        {
            GameData.Instance.ResetGame();
        }

        SceneTransition.Go(menu, false);
    }

    public void Restart()
    {
        if (GameData.Instance != null)
        {
            GameData.Instance.ResetGame();
        }

        SceneTransition.Go(Recomeca, false);
    }
}