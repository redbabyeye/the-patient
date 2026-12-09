using UnityEngine;

// Kept as Test to preserve existing scene script references.
public class Test : MonoBehaviour
{
    private bool isDoorOpen;
    public GameObject pickUpText;
    public GameObject noKeyText;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    public float openAngle = 90f;
    public float openSpeed = 2f;
    public float interactionDistance = 3f;

    private Transform doorPivot;
    private Camera playerCamera;

    private void Awake()
    {
        doorPivot = transform.parent != null ? transform.parent : transform;
        closedRotation = doorPivot.rotation;
        openRotation = Quaternion.Euler(doorPivot.eulerAngles + new Vector3(0f, openAngle, 0f));
    }

    private void Start()
    {
        playerCamera = Camera.main;
        HideHints();
    }

    private bool IsLookingAtDoor()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return false;
        RaycastHit hit;
        if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
            out hit, interactionDistance, ~0, QueryTriggerInteraction.Ignore)) return false;
        return hit.transform == transform || hit.transform.IsChildOf(doorPivot);
    }

    private void Update()
    {
        bool canInteract = !isDoorOpen && IsLookingAtDoor();
        if (pickUpText != null) pickUpText.SetActive(canInteract);
        if (noKeyText != null)
            noKeyText.SetActive(canInteract && (PlayerInventory.Instance == null || PlayerInventory.Instance.keys <= 0));

        if (canInteract && Input.GetButtonDown("Interact")
            && PlayerInventory.Instance != null && PlayerInventory.Instance.UseKey())
        {
            isDoorOpen = true;
            HideHints();
        }

        doorPivot.rotation = Quaternion.Lerp(doorPivot.rotation,
            isDoorOpen ? openRotation : closedRotation, Time.deltaTime * Mathf.Max(0f, openSpeed));
    }

    private void OnDisable() { HideHints(); }

    private void HideHints()
    {
        if (pickUpText != null) pickUpText.SetActive(false);
        if (noKeyText != null) noKeyText.SetActive(false);
    }
}
