using UnityEngine;
using UnityEngine.SceneManagement;

public class NextScene : MonoBehaviour
{
    private Camera playerCamera;
    public float interactionDistance = 3f;
    public GameObject pickUpText;

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void Start()
    {
        playerCamera = Camera.main;
        InteractionHint.Set(this, pickUpText, false);
    }

    private void Update()
    {
        bool lookingAtExit = IsLookingAtExit();
        InteractionHint.Set(this, pickUpText, lookingAtExit);
        if (lookingAtExit && (Input.GetKeyDown(KeyCode.E) || Input.GetButtonDown("Interact")))
            LoadScene("Level2");
    }

    private bool IsLookingAtExit()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return false;
        RaycastHit hit;
        if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
            out hit, interactionDistance, ~0, QueryTriggerInteraction.Ignore)) return false;
        return hit.transform == transform || hit.transform.IsChildOf(transform);
    }

    private void OnDisable()
    {
        InteractionHint.Set(this, pickUpText, false);
    }
}
