using ClimbingSim.Core;
using ClimbingSim.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static ClimbingSim.Editor.SceneKit;

namespace ClimbingSim.Editor
{
    /// <summary>Builds a scene for every wall of the main mode: one wall, one climber, the clock.</summary>
    public static class WallBuilder
    {
        static readonly Vector2 BottomLeft = Vector2.zero, BottomRight = Vector2.right, Left = new Vector2(0f, 0.5f), TopLeft = Vector2.up;
        static readonly Color White = new Color(0.96f, 0.96f, 0.93f), Accent = new Color(0.98f, 0.80f, 0.25f);

        [MenuItem("Climbing/Rebuild Walls")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>All walls. The first one stays open, because the game starts with it.</summary>
        public static void Build()
        {
            for (int i = Walls.All.Count - 1; i >= 0; i--) Build(Walls.All[i]);
        }

        static void Build(BoardLayout wall)
        {
            var scene = new ClimbingScene(ClimbingScene.PathOf(wall.Name));
            Board board = BoardBuilder.Build(wall, 0f, scene);
            SolidBox("Ground", null, new Vector3(0f, -0.05f, 0f), new Vector3(24f, 0.1f, 14f), scene.Ground).isStatic = true;

            Climber climber = scene.AddClimber(new Object[] { board });
            ClimberCamera camera = scene.AddCamera(climber);
            // Farther and aimed higher than on the test boards: the next rows matter more than the body.
            SetValue(camera, "offset", property => property.vector3Value = new Vector3(0.9f, 0.5f, 4.6f));
            SetValue(camera, "lookHeight", property => property.floatValue = 0.85f);

            var game = GetOrAdd<SpeedRun>(Node("SpeedRun", null));
            Set(game, "climber", climber);
            Set(game, "button", board.transform.Find(BoardBuilder.FinishName).GetComponent<Renderer>());
            BuildHud(game);
            scene.AddOverlay(climber);
            scene.Save();
        }

        static void BuildHud(SpeedRun game)
        {
            GameObject root = Node("Hud", null, () => new GameObject("Hud", typeof(Canvas)));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = GetOrAdd<CanvasScaler>(root);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            Transform canvas = root.transform;

            var hud = GetOrAdd<RunHud>(root);
            Set(hud, "game", game);
            // Everything stays beside the wall, because the player has to see the next holds.
            Set(hud, "clock", Text("Clock", canvas, TopLeft, new Vector2(60f, -40f), new Vector2(480f, 100f), 92f, White));
            Set(hud, "best", Text("Best", canvas, TopLeft, new Vector2(60f, -145f), new Vector2(480f, 44f), 34f, Accent));
            Set(hud, "title", Text("Title", canvas, Left, new Vector2(60f, 130f), new Vector2(480f, 240f), 112f, White, TextAlignmentOptions.BottomLeft));
            Set(hud, "detail", Text("Detail", canvas, Left, new Vector2(60f, -80f), new Vector2(480f, 150f), 38f, Accent));
            Set(hud, "hint", Text("Hint", canvas, BottomLeft, new Vector2(60f, 50f), new Vector2(480f, 220f), 30f, White, TextAlignmentOptions.BottomLeft));

            // The way to the button: a bar that fills from the bottom.
            Image bar = Panel("Way", canvas, new Color(0f, 0f, 0f, 0.45f));
            Place(bar.rectTransform, BottomRight, new Vector2(-90f, 220f), new Vector2(20f, 640f));
            Image fill = Panel("Fill", bar.transform, Accent);
            fill.rectTransform.anchorMin = BottomLeft;
            fill.rectTransform.anchorMax = BottomRight;     // the HUD moves the top
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            Set(hud, "progress", fill.rectTransform);
            Set(hud, "distance", Text("Distance", canvas, BottomRight, new Vector2(-20f, 110f), new Vector2(160f, 90f), 34f, White, TextAlignmentOptions.Center));
        }

        static TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
        {
            var text = GetOrAdd<TextMeshProUGUI>(Node(name, parent, () => new GameObject(name, typeof(RectTransform))));
            Place(text.rectTransform, anchor, position, size);
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.text = "";
            return text;
        }

        static Image Panel(string name, Transform parent, Color color)
        {
            var image = GetOrAdd<Image>(Node(name, parent, () => new GameObject(name, typeof(RectTransform))));
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
