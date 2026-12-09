using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverScreen : MonoBehaviour
{
    public void Setup()
    {
        gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        if (PlayerInventory.Instance != null) PlayerInventory.Instance.ResetInventory();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
