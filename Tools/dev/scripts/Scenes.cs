using ClimbingSim.Core;
using ClimbingSim.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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

    public static string OpenSprint() => Open("Sprint");

    public static string OpenWall() => Open("SpeedWall");

    /// <summary>The whole wall of the open scene from the front, to see its layout at once.</summary>
    public static string Picture()
    {
        if (EditorApplication.isPlaying) return "STOP: Play Mode";
        const int height = 2400;
        string name = SceneManager.GetActiveScene().name;
        BoardLayout wall = Walls.Get(name);
        float tall = wall.Finish.Value.Position.y + 0.6f, wide = wall.Width + 0.4f;
        var picture = new RenderTexture(Mathf.RoundToInt(height * wide / tall), height, 24) { antiAliasing = 8 };
        var camera = new GameObject("Picture") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
        camera.CopyFrom(Camera.main);
        camera.orthographic = true;
        camera.orthographicSize = tall / 2f;
        camera.transform.SetPositionAndRotation(new Vector3(0f, tall / 2f, -8f), Quaternion.identity);
        camera.targetTexture = picture;
        camera.Render();
        RenderTexture.active = picture;
        var pixels = new Texture2D(picture.width, height, TextureFormat.RGB24, false);
        pixels.ReadPixels(new Rect(0, 0, picture.width, height), 0, 0);
        RenderTexture.active = null;
        System.IO.Directory.CreateDirectory("Recordings");
        System.IO.File.WriteAllBytes($"Recordings/{name}.jpg", pixels.EncodeToJPG(90));
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(pixels);
        picture.Release();
        Object.DestroyImmediate(picture);
        return $"Recordings/{name}.jpg";
    }

    static string Open(string name)
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) return "STOP: Play Mode albo niezapisana scena";
        return "otwarta " + EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity").path;
    }
}
