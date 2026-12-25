using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEngine;
using static ClimbingSim.Editor.SceneKit;

namespace ClimbingSim.Editor
{
    /// <summary>One wall with holds in the active scene, built from a BoardLayout.</summary>
    static class BoardBuilder
    {
        public const string FinishName = "Finish";
        const float ButtonThickness = 0.05f;

        public static Board Build(BoardLayout layout, float x, ClimbingScene scene)
        {
            var board = GetOrAdd<Board>(Node(layout.Name, null));
            // Overhangs start higher, so the climber hangs above the ground and the camera fits below.
            float height = 1.5f * Mathf.Sin(layout.Overhang * Mathf.Deg2Rad);
            board.transform.SetPositionAndRotation(new Vector3(x, height, 2f), Quaternion.Euler(-layout.Overhang, 0f, 0f));

            float top = 0f;
            foreach (HoldPlacement hold in layout.Holds) top = Mathf.Max(top, hold.Position.y);
            if (layout.Finish.HasValue) top = Mathf.Max(top, layout.Finish.Value.Position.y);
            float wallHeight = Mathf.Max(4.4f, top + 0.8f);
            SolidBox("Wall", board.transform, new Vector3(0f, wallHeight / 2f, 0.1f), new Vector3(layout.Width, wallHeight, 0.2f), scene.Wall);
            for (int i = 1; i < wallHeight; i++)    // height marks every metre
                Box(i + " m", board.transform, new Vector3(0f, i, 0f), new Vector3(layout.Width, 0.01f, 0.004f), scene.Ground);

            var start = new Object[4];
            for (int i = 0; i < layout.Holds.Count; i++)
            {
                HoldPlacement placement = layout.Holds[i];
                GameObject prefab = scene.Holds[placement.Kind];
                GameObject hold = Node($"{placement.Kind} {i}", board.transform, () => (GameObject)PrefabUtility.InstantiatePrefab(prefab));
                hold.transform.localPosition = placement.Position;
                hold.transform.localRotation = Quaternion.Euler(0f, 0f, placement.Rotation);
                hold.transform.SetAsLastSibling();  // Board reads the holds in this order
                int slot = System.Array.IndexOf(layout.Start, i);
                if (slot >= 0) start[slot] = hold.GetComponent<Hold>();
            }
            SetArray(board, "start", start);
            SetValue(board, "title", property => property.stringValue = layout.Title);
            if (layout.Finish.HasValue) AddFinish(board, layout.Finish.Value, scene.Finish);
            return board;
        }

        static void AddFinish(Board board, FinishButton finish, Material material)
        {
            // A cylinder is two units high and stands upright.
            GameObject button = Primitive(FinishName, board.transform, PrimitiveType.Cylinder,
                new Vector3(finish.Position.x, finish.Position.y, -ButtonThickness / 2f),
                new Vector3(2f * finish.Radius, ButtonThickness / 2f, 2f * finish.Radius), material);
            button.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            SetValue(board, "finishPosition", property => property.vector2Value = finish.Position);
            SetValue(board, "finishRadius", property => property.floatValue = finish.Radius);
        }
    }
}
