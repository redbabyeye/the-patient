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

    private void Awake()
    {
        if (isActiveAndEnabled) DoorPhysics.Prepare(transform);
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
        return DoorPhysics.IsAimedAt(transform, playerCamera, interactionDistance);
    }

    private void OnDisable()
    {
        InteractionHint.Set(this, pickUpText, false);
    }
}
