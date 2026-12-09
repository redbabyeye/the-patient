using System.Collections.Generic;
using UnityEngine;

// A scene may reuse the same hint GameObject for many interactable objects.
// Keep it visible until every object that requests it has released its claim.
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
}
