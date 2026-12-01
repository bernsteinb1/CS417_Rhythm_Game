using UnityEngine;

public class Thresholds : MonoBehaviour
{
    public static bool Unlocked(Menu.MenuEntry e)
    {
        if (e.index > 0) return false;
        return true;
    }

    public static string ThresholdLure(Menu.MenuEntry e)
    {
        return $"Complete level {e.index - 1} to see how to unlock this level!";
    }
}
