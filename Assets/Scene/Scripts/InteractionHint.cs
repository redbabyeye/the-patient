using System.Collections.Generic;
using UnityEngine;

// Preserve original shared-hint ownership for gameplay. The new HUD reads the
// active claims instead of drawing the old Canvas text.
public static class InteractionHint
{
    private static readonly Dictionary<GameObject, HashSet<MonoBehaviour>> Claims =
        new Dictionary<GameObject, HashSet<MonoBehaviour>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { Claims.Clear(); }

    public static void Set(MonoBehaviour owner, GameObject hint, bool visible)
    {
        if (hint == null) return;
        HashSet<MonoBehaviour> owners;
        if (!Claims.TryGetValue(hint, out owners))
        {
            if (!visible)
            {
                if (hint.activeSelf) hint.SetActive(false);
                return;
            }
            owners = new HashSet<MonoBehaviour>();
            Claims.Add(hint, owners);
        }
        owners.RemoveWhere(item => item == null || !item.isActiveAndEnabled);
        if (visible && owner != null && owner.isActiveAndEnabled) owners.Add(owner);
        else owners.Remove(owner);
        bool show = owners.Count > 0;
        if (hint.activeSelf != show) hint.SetActive(show);
        if (!show) Claims.Remove(hint);
    }

    // Return a single contextual prompt, even when several objects share text.
    public static bool TryGetPrompt(Vector3 position, out string action, out bool locked)
    {
        action = null;
        locked = false;
        float closest = float.PositiveInfinity;
        foreach (var claim in Claims)
        {
            if (claim.Key == null || !claim.Key.activeInHierarchy) continue;
            foreach (MonoBehaviour owner in claim.Value)
            {
                if (owner == null || !owner.isActiveAndEnabled) continue;
                string candidate;
                bool needsKey = false;
                if (owner is Test door)
                {
                    if (door.IsOpen) continue;
                    needsKey = PlayerInventory.Instance == null || PlayerInventory.Instance.keys <= 0;
                    candidate = needsKey ? "Дверь заперта · нужен ключ" : "Открыть дверь";
                }
                else if (owner is KeysPickUp) candidate = "Взять ключ";
                else if (owner is BatteryPickUp) candidate = "Взять батарейку";
                else if (owner is NextScene) candidate = "Спуститься в подвал";
                else if (owner is OpenWinScreen) candidate = "Покинуть здание";
                else continue;
                float distance = (owner.transform.position - position).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                action = candidate;
                locked = needsKey;
            }
        }
        return action != null;
    }
}
