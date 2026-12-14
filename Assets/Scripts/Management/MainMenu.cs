using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    private void Awake() => Cinderport.HarborGame.Bootstrap();

    public void PlayGame()
    {
        SceneManager.LoadSceneAsync(Cinderport.HarborPlaces.BuildName(Cinderport.HarborPlaces.LanternWood));
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
