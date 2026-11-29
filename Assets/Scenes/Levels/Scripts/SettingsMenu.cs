using UnityEngine;

public class SettingsMenu : MonoBehaviour
{
    public GameObject settingsPanel;
    public bool IsOpen => settingsPanel != null && settingsPanel.activeSelf;

    [Header("Esconder enquanto as opções estão abertas")]
    public GameObject[] hideWhenOpen;

    public void Open()
    {
        foreach (GameObject go in hideWhenOpen)
            if (go != null) go.SetActive(false);

        settingsPanel.SetActive(true);

    }

    public void Close()
    {

        settingsPanel.SetActive(false);


        foreach (GameObject go in hideWhenOpen)
            if (go != null) go.SetActive(true);

        PlayerPrefs.Save();
    }
}