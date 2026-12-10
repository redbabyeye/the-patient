using UnityEngine;

// Compatibility stub: minimap, markers, map hotkey and world-space pickup labels
// have been retired. Keep this class/file so existing .meta GUIDs remain valid.
public sealed class LevelMinimap : MonoBehaviour
{
    public static bool IsExpanded => false;

    private void Awake()
    {
        enabled = false;
    }
}
