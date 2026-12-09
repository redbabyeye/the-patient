using UnityEngine;

public class OpenWinScreen : MonoBehaviour
{
    private Camera playerCamera;
    private bool completed;
    public float interactionDistance = 3f;
    public GameObject pickUpText;
    public GameObject winMenu;
    public SFPSC_FPSCamera camera;

    private void Start()
    {
        playerCamera = Camera.main;
        if (pickUpText != null) pickUpText.SetActive(false);
    }

    private void Update()
    {
        bool lookingAtExit = !completed && IsLookingAtExit();
        if (pickUpText != null) pickUpText.SetActive(lookingAtExit);
        if (!lookingAtExit || !(Input.GetKeyDown(KeyCode.E) || Input.GetButtonDown("Interact"))) return;
        if (winMenu == null) return;

        completed = true;
        if (pickUpText != null) pickUpText.SetActive(false);
        winMenu.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (camera != null) camera.LockCamera();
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
        if (pickUpText != null) pickUpText.SetActive(false);
    }
}
