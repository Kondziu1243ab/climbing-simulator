using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// The wall of the main mode: vertical, straight up, 25 m to a button. Eight parts, each with its own kind of move,
    /// so that the ascent is not one move repeated 200 times. No randomness: everybody climbs the same wall.
    /// </summary>
    public static class SpeedWall
    {
        public const float Height = 25f;
        const float ButtonAboveHands = 0.5f;

        public static readonly BoardLayout Layout = Build();

        static BoardLayout Build()
        {
            var route = new Route();
            // Warm-up on jugs.
            for (int i = 0; i < 5; i++) route.Row(HoldKind.Jug, 0.45f);
            // Zigzag: the whole body travels 40 cm to the right, to the left and back to the middle.
            for (int i = 0; i < 8; i++) route.Row(i % 3 == 2 ? HoldKind.Jug : HoldKind.Edge, 0.4f, (i + 2) / 4 % 2 == 0 ? 0.2f : -0.2f);
            // Side pulls: arms wide, the holds pull inwards.
            for (int i = 0; i < 6; i++)
                if (i % 2 == 0) route.Row(HoldKind.Side, 0.4f, halfWidth: 0.5f, turn: 180f);
                else route.Row(HoldKind.Jug, 0.4f);
            // Smooth wall: nothing for the feet but friction.
            for (int i = 0; i < 8; i++) route.Row(HoldKind.Jug, 0.35f, foot: HoldKind.Smear);
            // Far reaches: first both feet, then a long pull.
            for (int i = 0; i < 5; i++) route.FarRow(HoldKind.Jug, 0.6f);
            // Small edges, with a jug to breathe on.
            for (int i = 0; i < 9; i++) route.Row(i % 3 == 2 ? HoldKind.Jug : HoldKind.SmallEdge, 0.4f, halfWidth: 0.2f);
            // Slanted edges, wide and narrow in turns.
            for (int i = 0; i < 8; i++) route.Row(HoldKind.Edge, 0.45f, halfWidth: i % 2 == 0 ? 0.4f : 0.2f, turn: 35f);
            // Sprint on jugs to the button.
            float left = Height - ButtonAboveHands - route.Hands;
            int rows = Mathf.CeilToInt(left / 0.5f);
            for (int i = 0; i < rows; i++) route.Row(HoldKind.Jug, left / rows);
            return route.Finish("SpeedWall", "Ściana na czas", new Vector2(0f, Height));
        }
    }
}
