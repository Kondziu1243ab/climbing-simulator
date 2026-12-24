using ClimbingSim.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>Builds the scenes from code. Without a change in the layouts git must stay clean.</summary>
public static class Scenes
{
    public static string Rebuild()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) return "STOP: Play Mode albo niezapisana scena";
        TestBoardsBuilder.BuildLab();
        TestBoardsBuilder.Build();
        WallBuilder.Build();
        return $"przebudowane, otwarta {SceneManager.GetActiveScene().path}";
    }

    public static string OpenLab() => Open("HoldLab");

    public static string OpenTrial() => Open("TrialWall");

    public static string OpenWall() => Open("SpeedWall");

    static string Open(string name)
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) return "STOP: Play Mode albo niezapisana scena";
        return "otwarta " + EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity").path;
    }
}
