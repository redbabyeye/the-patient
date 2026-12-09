using UnityEngine;

public class BatteryPickUp : MonoBehaviour
{
    private bool inReach;
    private bool collected;
    public GameObject pickUpText;
    private FlashlightAdvanced flashlight;
    public AudioSource pickUpSound;

    private void Start()
    {
        InteractionHint.Set(this, pickUpText, false);
        var flashlightObject = GameObject.Find("flashlight");
        if (flashlightObject != null) flashlight = flashlightObject.GetComponent<FlashlightAdvanced>();
        if (flashlight == null) flashlight = FindObjectOfType<FlashlightAdvanced>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!collected && other.CompareTag("Reach"))
        {
            inReach = true;
            InteractionHint.Set(this, pickUpText, true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Reach"))
        {
            inReach = false;
            InteractionHint.Set(this, pickUpText, false);
        }
    }

    private void Update()
    {
        if (collected || !inReach || !Input.GetButtonDown("Interact")) return;
        if (flashlight == null) flashlight = FindObjectOfType<FlashlightAdvanced>();
        if (flashlight == null) return;

        collected = true;
        inReach = false;
        flashlight.AddBattery();
        InteractionHint.Set(this, pickUpText, false);

        // A 2D clip played by a separate source survives destruction of this pickup.
        if (pickUpSound != null && pickUpSound.clip != null)
            AudioSource.PlayClipAtPoint(pickUpSound.clip, transform.position, pickUpSound.volume);
        Destroy(gameObject);
    }
    private void OnDisable()
    {
        inReach = false;
        InteractionHint.Set(this, pickUpText, false);
    }
}
