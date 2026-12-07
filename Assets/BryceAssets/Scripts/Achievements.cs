public enum Achievement
{
    Minimalist,        // Clear all levels
    Delightful,        // Clear all levels with D rank or better
    Creative,          // Clear all levels with C rank or better
    Beautiful,         // Clear all levels with B rank or better
    Amazing,           // Clear all levels with A rank or better
    Spectacular,       // Clear all levels with S rank or better
    SuperblySpectacular, // Clear all levels with SS rank 
    Virtuoso,          // Clear all levels with V rank
    ComboBeginner,     // Get a 10 combo
    ComboIntermediate, // Get a 20 combo
    ComboMaster,       // Get a 30 combo
    TutorialMaster,    // Complete tutorial with no mistakes
    AreYouEvenTrying,  // Fail a level without hitting a single note
    RecoveryExpert,    // Pass a level after coming within one note of dying
    FullCombo,         // Finish a song without a miss
    AllPerfect,        // Finish a song with every note Perfect
    ClearOnHard,       // Finish a song on the Hard judge
    ClearOnExpert,     // Finish a song on the Expert judge
    ClearOnFullRandom, // Finish a song with Full Random
    ClearWithHidden,   // Finish a song with Hidden
    ClearWithSudden,   // Finish a song with Sudden
    OnTheBeat,         // Finish a song with a mean offset within 40 ms
}

public static class AchievementInfo
{
    public static readonly string[] Titles =
    {
        "Minimalist", "Delightful", "Creative", "Beautiful", "Amazing", "Spectacular", "Superbly Spectacular", "Virtuoso",
        "Combo Beginner", "Combo Intermediate", "Combo Master", "Tutorial Master", "Are You Even Trying?", "Recovery Expert",
        "Full Combo", "All Perfect", "Clear on Hard", "Clear on Expert", "Clear on Full Random", "Clear with Hidden", "Clear with Sudden", "On the Beat",
    };

    public static readonly string[] Descriptions =
    {
        "Clear all levels",
        "Clear all levels with D rank or better",
        "Clear all levels with C rank or better",
        "Clear all levels with B rank or better",
        "Clear all levels with A rank or better",
        "Clear all levels with S rank or better",
        "Clear all levels with SS rank or better",
        "Clear all levels with V rank",
        "Get a 10 combo",
        "Get a 20 combo",
        "Get a 30 combo",
        "Complete the tutorial with no mistakes",
        "Fail a level without hitting a single note",
        "Pass a level after coming within one note of dying",
        "Finish a song without a miss",
        "Finish a song with every note Perfect",
        "Finish a song on the Hard judge",
        "Finish a song on the Expert judge",
        "Finish a song with Full Random",
        "Finish a song with Hidden",
        "Finish a song with Sudden",
        "Finish a song with a mean offset within 40 ms",
    };
}