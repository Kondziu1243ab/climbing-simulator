using System.Collections.Generic;
using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ClimbingSim.Editor.SceneKit;

namespace ClimbingSim.Editor
{
    /// <summary>Builds the scenes with many boards from BoardLayouts and HoldLab, so the scenes and the tests share one source.</summary>
    public static class TestBoardsBuilder
    {
        const float GapBetweenBoards = 3.6f;

        [MenuItem("Climbing/Rebuild Test Boards")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        [MenuItem("Climbing/Rebuild Hold Lab")]
        static void BuildLabFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildLab();
        }

        public static void Build() => Build(ClimbingScene.TestBoardsPath, BoardLayouts.All);

        public static void BuildLab() => Build(ClimbingScene.HoldLabPath, HoldLab.Boards);

        static void Build(string path, IReadOnlyList<BoardLayout> layouts)
        {
            var scene = new ClimbingScene(path);
            int count = layouts.Count;
            var boards = new Object[count];
            float edge = 0f;
            for (int i = 0; i < count; i++)
            {
                BoardLayout layout = layouts[i];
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
