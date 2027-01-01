using UnityEngine;

// "Don't Show Again" (Phase 1.5 8.4), saved with PlayerPrefs. Unchecked by default.
public static class TutorialPreferences
{
    public const string DontShowAgainKey = "SRPG.Tutorial.DontShowAgain";

    public static bool DontShowAgain
    {
        get => PlayerPrefs.GetInt(DontShowAgainKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(DontShowAgainKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
