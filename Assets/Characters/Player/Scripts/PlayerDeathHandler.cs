using UnityEngine;

public class PlayerDeathHandler : MonoBehaviour
{
    private bool isDead;
    public GameController gameController;
    public SFPSC_PlayerMovement playerMovement;

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        if (playerMovement != null) playerMovement.DisableMovement();
        if (gameController != null) gameController.GameOver();
        else Debug.LogWarning("GameController is not assigned.");
        Debug.Log("Player died");
    }
}
