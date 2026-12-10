using UnityEngine;

public class Thresholds : MonoBehaviour
{
    // unlocks
    // 0: player beats tutorial
    // 1: player beats ode to joy
    // 2: player beats ode to joy with 10 combo
    // 3: player beats tetris
    // 4: player beats tetris with at least 5 perfect hits
    // 5: player beats jingle bells
    // 6: player beats jingle bells without falling below 3 health
    // 7: player beats littleroot
    // 8: player beats littleroot with B rank or better  

    public static bool IsVisible(Menu.MenuEntry e)
    {
        if (e.index == 1) return Game.Instance.ss.IsUnlocked(0);
        if (e.index == 2) return Game.Instance.ss.IsUnlocked(1);
        if (e.index == 3) return Game.Instance.ss.IsUnlocked(3);
        if (e.index == 4) return Game.Instance.ss.IsUnlocked(5);
        if (e.index == 5) return Game.Instance.ss.IsUnlocked(7);
        if (e.index == 6) return Game.Instance.ss.IsUnlocked(3);
        return true;
    }

    public static bool Unlocked(Menu.MenuEntry e)
    {
        if (e.index == 2) return Game.Instance.ss.IsUnlocked(2);
        if (e.index == 3) return Game.Instance.ss.IsUnlocked(4);
        if (e.index == 4) return Game.Instance.ss.IsUnlocked(6);
        if (e.index == 5) return Game.Instance.ss.IsUnlocked(8);
        return true;
    }

    public static string ThresholdLure(Menu.MenuEntry e)
    {
        if (e.index == 0 && !Game.Instance.ss.IsUnlocked(0)) return "Complete the tutorial to unlock the next level.";
        if (e.index == 1 && !Game.Instance.ss.IsUnlocked(1)) return $"Complete Ode to Joy to see the next level.";
        if (e.index == 2 && !Game.Instance.ss.IsUnlocked(2)) return $"Complete Ode to Joy with a max combo of at least 20 to unlock this level.";
        if (e.index == 2 && !Game.Instance.ss.IsUnlocked(3)) return $"Complete Tetris to see the next level.";
        if (e.index == 3 && !Game.Instance.ss.IsUnlocked(4)) return $"Complete Tetris with at least 80 perfect hits to unlock this level";
        if (e.index == 3 && !Game.Instance.ss.IsUnlocked(5)) return $"Complete Jingle Bells to see the next level.";
        if (e.index == 4 && !Game.Instance.ss.IsUnlocked(6)) return $"Complete Jingle Bells without falling below 3 health to unlock this level.";
        if (e.index == 4 && !Game.Instance.ss.IsUnlocked(7)) return $"Complete Littleroot to see the next level.";
        if (e.index == 5 && !Game.Instance.ss.IsUnlocked(8)) return $"Complete Littleroot with B rank or better to unlock this level.";
        return $"";
    }

    public static void UnlockThreshold(int index)
    {
        Game.Instance.ss.SetUnlocked(index);
    }
}
