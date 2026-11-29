using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameFlow
{
    public static string MainMenuScene = "MainMenu";
    public static string GameScene = "Game";

    public static void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuScene);
    }

    public static void StartGame(bool continueSave)
    {
        Time.timeScale = 1f;
        if (continueSave) SaveManager.RequestLoad();
        else SaveManager.DeleteSave();
        SceneManager.LoadScene(GameScene);
    }
}
