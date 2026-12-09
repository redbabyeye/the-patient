using UnityEngine;

public class KeysPickUp : MonoBehaviour
{
    private bool inReach;
    private bool collected;
    public GameObject pickUpText;
    public AudioSource pickUpSound;

    private void Start()
    {
        InteractionHint.Set(this, pickUpText, false);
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
        if (collected || !inReach || !Input.GetButtonDown("Interact") || PlayerInventory.Instance == null)
            return;

        collected = true;
        inReach = false;
        PlayerInventory.Instance.AddKey();
        InteractionHint.Set(this, pickUpText, false);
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
