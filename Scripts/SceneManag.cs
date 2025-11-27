using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneManag : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    public void SwitchScene(int NumScene)
    {
        SceneManager.LoadScene(NumScene);
    }
    public void OpenPanel()
    {
        panel.SetActive(true);
    }
    public void ClosePanel()
    {
        panel.SetActive(false);
    }
    public void QuitGame()
    {
        Application.Quit();
    }
}
