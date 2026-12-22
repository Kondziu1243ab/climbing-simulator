using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ClimbingSim.Editor.SceneKit;

namespace ClimbingSim.Editor
{
    /// <summary>Builds the test scene from BoardLayouts, so the scene and the tests share one source.</summary>
    public static class TestBoardsBuilder
    {
        const float GapBetweenBoards = 3.6f;

        [MenuItem("Climbing/Rebuild Test Boards")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            var scene = new ClimbingScene(ClimbingScene.TestBoardsPath);
            int count = BoardLayouts.All.Count;
            var boards = new Object[count];
            float edge = 0f;
            for (int i = 0; i < count; i++)
            {
                BoardLayout layout = BoardLayouts.All[i];
                boards[i] = BoardBuilder.Build(layout, edge + layout.Width / 2f, scene);
                edge += layout.Width + GapBetweenBoards;
            }
            Box("Ground", null, new Vector3(edge / 2f, -0.05f, 0f), new Vector3(edge + 14f, 0.1f, 14f), scene.Ground).isStatic = true;

            Climber climber = scene.AddClimber(boards);
            scene.AddCamera(climber);
            var overlay = GetOrAdd<TuningOverlay>(Node("TuningOverlay", null));
            Set(overlay, "climber", climber);
            Set(overlay, "lineMaterial", scene.Line);
            Set(overlay, "pointMaterial", scene.Point);
            scene.Save();
        }
    }
}
