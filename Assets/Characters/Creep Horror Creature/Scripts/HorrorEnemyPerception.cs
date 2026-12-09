using UnityEngine;

// Shared detection for the existing enemy animator states.
// Uses only existing scene objects: no prefab or scene edits required.
public static class HorrorEnemyPerception
{
    private const float FieldOfView = 130f;
    private const float HearingRange = 7f;

    public static bool CanSee(Transform enemy, Transform player, float maxDistance)
    {
        if (enemy == null || player == null) return false;

        Vector3 origin = enemy.position + Vector3.up * 1.5f;
        Vector3 destination = player.position + Vector3.up * 1.1f;
        Vector3 difference = destination - origin;
        float distance = difference.magnitude;
        if (distance > maxDistance || distance < 0.01f) return false;

        // Nearby footsteps can be heard regardless of the facing direction.
        if (distance <= HearingRange) return true;

        bool flashlightOn = false;
        FlashlightAdvanced flashlight = player.GetComponentInChildren<FlashlightAdvanced>();
        if (flashlight != null) flashlightOn = flashlight.IsEmittingLight;
        float fieldOfView = flashlightOn ? 180f : FieldOfView;
        if (Vector3.Angle(enemy.forward, difference) > fieldOfView * 0.5f) return false;

        RaycastHit hit;
        if (Physics.Raycast(origin, difference / distance, out hit, distance,
            ~0, QueryTriggerInteraction.Ignore))
        {
            // Walls and other solid geometry block the line of sight.
            return hit.transform == player || hit.transform.IsChildOf(player);
        }
        // Some player controllers have no raycastable collider at eye height.
        return true;
    }
}
