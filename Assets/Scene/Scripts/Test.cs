using UnityEngine;

// Kept as Test to preserve existing scene script references.
public class Test : MonoBehaviour
{
    private bool isDoorOpen;
    public bool IsOpen => isDoorOpen;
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
        if (isActiveAndEnabled) DoorPhysics.Prepare(transform);
    }

    private void Start()
    {
        playerCamera = Camera.main;
        HideHints();
    }

    private bool IsLookingAtDoor()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        return DoorPhysics.IsAimedAt(transform, playerCamera, interactionDistance);
    }

    private void Update()
    {
        bool canInteract = !isDoorOpen && IsLookingAtDoor();
        InteractionHint.Set(this, pickUpText, canInteract);
        InteractionHint.Set(this, noKeyText, canInteract && (PlayerInventory.Instance == null || PlayerInventory.Instance.keys <= 0));

        if (canInteract && Input.GetButtonDown("Interact")
            && PlayerInventory.Instance != null && PlayerInventory.Instance.UseKey())
        {
            isDoorOpen = true;
            HideHints();
        }

        if (isDoorOpen)
        {
            // Complete the swing rather than leaving the door a little ajar forever.
            float speed = Mathf.Max(1f, Mathf.Abs(openAngle) * Mathf.Max(0.1f, openSpeed));
            doorPivot.rotation = Quaternion.RotateTowards(doorPivot.rotation, openRotation, speed * Time.deltaTime);
        }
    }

    private void OnDisable() { HideHints(); }

    private void HideHints()
    {
        InteractionHint.Set(this, pickUpText, false);
        InteractionHint.Set(this, noKeyText, false);
    }
}

 
// The original scenes have separate visible door meshes and invisible cube
// interaction proxies. Some proxies were triggers, which neither block movement
// nor participate in the previous raycast. Keep the existing art and pivots.
public static class DoorPhysics
{
    private const float MinimumThickness = 0.20f;

    public static void Prepare(Transform leaf)
    {
        BoxCollider box = leaf.GetComponent<BoxCollider>();
        if (box == null) box = leaf.gameObject.AddComponent<BoxCollider>();
        box.enabled = true;
        box.isTrigger = false;
        Vector3 size = box.size;
        size.z = Mathf.Max(size.z, MinimumThickness / Mathf.Max(0.001f, Mathf.Abs(leaf.lossyScale.z)));
        box.size = size;

        // The modeled leaf is a sibling of the proxy under the pivot. Restore
        // its renderer if needed, but do not paint an extra cube over valid art.
        Transform pivot = leaf.parent != null ? leaf.parent : leaf;
        bool modelVisible = false;
        foreach (Renderer renderer in pivot.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.transform == leaf || !renderer.gameObject.activeInHierarchy) continue;
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
            renderer.enabled = true;
            modelVisible = true;
        }

        Renderer proxyRenderer = leaf.GetComponent<Renderer>();
        if (proxyRenderer != null) proxyRenderer.enabled = !modelVisible;
        Physics.SyncTransforms();
    }

    public static bool IsAimedAt(Transform leaf, Camera view, float range)
    {
        if (leaf == null || view == null || Time.timeScale <= 0f
            || Cursor.lockState != CursorLockMode.Locked) return false;

        Transform pivot = leaf.parent != null ? leaf.parent : leaf;
        // Layer 2 (Ignore Raycast) contains the original player controller.
        // Ignore trigger volumes and the player's own body, but not solid walls.
        RaycastHit[] hits = Physics.RaycastAll(view.transform.position, view.transform.forward,
            Mathf.Max(0f, range), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        Transform hitTransform = null;
        foreach (RaycastHit hit in hits)
        {
            Transform target = hit.transform;
            if (target == null || target.GetComponentInParent<SFPSC_PlayerMovement>() != null) continue;
            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                hitTransform = target;
            }
        }

        return hitTransform != null && (hitTransform == leaf || hitTransform == pivot
            || hitTransform.IsChildOf(pivot));
    }

    // The basement has one more standalone decorative leaf behind the spawn.
    // It is intentionally not an interactive door; make its visible geometry
    // solid so the player cannot leave the playable area through its mesh.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= FixBasementEntrance;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += FixBasementEntrance;
    }

    private static void FixBasementEntrance(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (scene.name != "Level2") return;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "Door" || (root.transform.position - new Vector3(4.6552f, 0f, 41.79f)).sqrMagnitude > 4f)
                continue;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.gameObject.activeInHierarchy) continue;
                Renderer renderer = filter.GetComponent<Renderer>();
                if (renderer == null) continue;
                renderer.enabled = true;
                BoxCollider collider = filter.GetComponent<BoxCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<BoxCollider>();
                Bounds meshBounds = filter.sharedMesh.bounds;
                collider.center = meshBounds.center;
                Vector3 size = meshBounds.size;
                Vector3 scale = filter.transform.lossyScale;
                size.x = Mathf.Max(size.x, MinimumThickness / Mathf.Max(0.001f, Mathf.Abs(scale.x)));
                size.y = Mathf.Max(size.y, MinimumThickness / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
                size.z = Mathf.Max(size.z, MinimumThickness / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
                collider.size = size;
                collider.isTrigger = false;
                collider.enabled = true;
            }
        }
        Physics.SyncTransforms();
    }
}
