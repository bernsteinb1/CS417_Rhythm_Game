using UnityEngine;

public class Thresholds : MonoBehaviour
{
    public static bool[] unlocked = new bool[7];
    public static bool Unlocked(Menu.MenuEntry e)
    {
        // UpdateThresholds();
        // if (e.index == 1) return unlocked[0] && unlocked[1];
        // if (e.index == 2) return unlocked[2] && unlocked[3];
        // if (e.index == 3) return unlocked[4] && unlocked[5] && unlocked[6];
        return true;
    }

    public static string ThresholdLure(Menu.MenuEntry e)
    {
        if (e.index == 1) return $"To unlock this level you must do the following:\nComplete Ode to Joy {(unlocked[1] ? '\u2713' : 'X')}\nGet a combo of 10 {(unlocked[0] ? '\u2713' : 'X')}";
        if (e.index == 2) return $"To unlock this level you must do the following:\nComplete Littleroot Town with a B rank {(unlocked[2] ? '\u2713' : 'X')}\nGet 10 perfect hits {(unlocked[3] ? '\u2713' : 'X')}";
        if (e.index == 3) return $"To unlock this level you must get A on each earlier level\nOde to Joy {(unlocked[4] ? '\u2713' : 'X')}\nLittleroot Town {(unlocked[5] ? '\u2713' : 'X')}\nTetris {(unlocked[6] ? '\u2713' : 'X')}";
        return $"Complete level {e.index - 1} to see how to unlock this level!";
    }

    static void UpdateThresholds()
    {
        if (Game.Instance.GetMaxCombo() > 0) unlocked[0] = true;
        if (Game.Instance.ss.GetScores("Ode to Joy")[0] != 0) unlocked[1] = true;
    }
}
