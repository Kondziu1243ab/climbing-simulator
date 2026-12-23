using ClimbingSim.Editor;
using UnityEditor;
using UnityEngine.SceneManagement;

/// <summary>Builds the scenes from code. Without a change in the layouts git must stay clean.</summary>
public static class Scenes
{
    public static string Rebuild()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) return "STOP: Play Mode albo niezapisana scena";
        TestBoardsBuilder.BuildLab();
        TestBoardsBuilder.Build();
        SpeedWallBuilder.Build();
        return $"przebudowane, otwarta {SceneManager.GetActiveScene().path}";
    }
}
