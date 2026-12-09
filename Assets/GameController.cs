using UnityEngine;

public class GameController : MonoBehaviour
{
    public GameOverScreen gameOverScreen;
    public SFPSC_FPSCamera camera;
    private bool gameEnded;

    public void GameOver()
    {
        if (gameEnded) return;
        gameEnded = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (camera != null) camera.LockCamera();
        if (gameOverScreen != null) gameOverScreen.Setup();
        else Debug.LogWarning("GameOverScreen is not assigned.");
    }
}
