using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private Animator animator;
    private bool starting;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (PlayerInventory.Instance != null) PlayerInventory.Instance.ResetInventory();
    }

    public void StartFirstLevel()
    {
        if (starting) return;
        starting = true;
        LevelBriefing.ShowBeforeStart(() =>
        {
            if (this != null && isActiveAndEnabled)
                StartCoroutine(LoadFirstLevel());
        });
    }

    private IEnumerator LoadFirstLevel()
    {
        if (animator != null)
        {
            animator.SetTrigger("End");
            yield return new WaitForSecondsRealtime(1f);
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }
}
