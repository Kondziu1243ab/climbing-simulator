using ClimbingSim.Game;
using UnityEditor;
using UnityEngine;

/// <summary>Cleans up after a test in Play Mode.</summary>
public static class AfterPlay
{
    /// <summary>Still in Play Mode: a virtual player must not leave its time as the best one.</summary>
    public static string DeleteRecord()
    {
        var run = Object.FindAnyObjectByType<SpeedRun>();
        if (run == null) return "brak biegu w scenie";
        PlayerPrefs.DeleteKey(run.BestKey);
        PlayerPrefs.Save();
        return "rekord testowy usunięty";
    }

    /// <summary>After Play Mode: scripts switch this on, so that the game runs in an editor without focus.</summary>
    public static string RestoreSettings()
    {
        if (EditorApplication.isPlaying) return "STOP: najpierw wyjdź z Play Mode";
        PlayerSettings.runInBackground = false;
        AssetDatabase.SaveAssets();
        return "ustawienia przywrócone";
    }
}
