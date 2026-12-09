using UnityEngine;

public class KeysPickUp : MonoBehaviour
{
    private bool inReach;
    private bool collected;
    public GameObject pickUpText;
    public AudioSource pickUpSound;

    private void Start()
    {
        if (pickUpText != null) pickUpText.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!collected && other.CompareTag("Reach"))
        {
            inReach = true;
            if (pickUpText != null) pickUpText.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Reach"))
        {
            inReach = false;
            if (pickUpText != null) pickUpText.SetActive(false);
        }
    }

    private void Update()
    {
        if (collected || !inReach || !Input.GetButtonDown("Interact") || PlayerInventory.Instance == null)
            return;

        collected = true;
        inReach = false;
        PlayerInventory.Instance.AddKey();
        if (pickUpText != null) pickUpText.SetActive(false);
        if (pickUpSound != null && pickUpSound.clip != null)
            AudioSource.PlayClipAtPoint(pickUpSound.clip, transform.position, pickUpSound.volume);
        Destroy(gameObject);
    }
}
