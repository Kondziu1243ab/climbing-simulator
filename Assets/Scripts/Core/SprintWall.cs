using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// The first of the two test walls (plan 4.7): fast climbing on good holds only, 25 m along a line that swings like the one of a real speed wall.
    /// Low down one gap that everybody has to jump, while still rested. Higher up a fork: a long bend on good holds, or two jumps in a row straight up.
    /// </summary>
    public static class SprintWall
    {
        const float Height = 25f;

        public static readonly BoardLayout Layout = Build();

        static BoardLayout Build()
        {
            var route = new Route();
            // Start: almost straight, to find the rhythm.
            Line(route, 0.36f, 0.05f, 0.05f, 0.05f, 0f, 0f, -0.05f, -0.1f, -0.15f, -0.2f, -0.25f, -0.2f, -0.15f, -0.1f, 0f);
            // The gap. Both hands and both feet get ready for it on a row of jugs.
            route.Row(HoldKind.Jug, 0.4f);
            route.Gap(HoldKind.Jug, 0.9f);
            // Swing: the whole body goes to the right and to the left.
            Line(route, 0.375f, 0.05f, 0.1f, 0.2f, 0.25f, 0.3f, 0.35f, 0.3f, 0.25f, 0.2f, 0.1f, 0f, -0.1f, -0.15f, -0.2f, -0.15f, -0.05f);
            route.Row(HoldKind.Jug, 0.4f, 0.05f);
            // The bend costs time, the jumps cost strength and end in a fall when something goes wrong.
            route.Fork(
                () =>
                {
                    // Steps to the left, then back along a line.
                    for (int i = 0; i < 5; i++) route.Row(HoldKind.Jug, 0.42f, -0.16f);
                    Line(route, 0.35f, -0.8f, -0.7f, -0.6f, -0.5f, -0.35f, -0.2f);
                },
                () =>
                {
                    route.Gap(HoldKind.Jug, 0.9f, 0.35f);
                    route.Gap(HoldKind.Jug, 0.9f);
                    Line(route, 0.4f, 0.3f, 0.3f, 0.25f, 0.2f, 0.2f, 0.15f);
                });
            route.Row(HoldKind.Jug, 0.4f);
            // Finish: a gentle line to the row under the button.
            Line(route, 0.375f, 0.05f, 0.1f, 0.15f, 0.2f, 0.2f, 0.2f, 0.15f, 0.1f, 0.05f, 0f, 0f, -0.05f, -0.05f, 0f);
            route.Row(HoldKind.Jug, 0.4f);
            return route.Finish("Sprint", "Sprint", new Vector2(0f, Height));
        }

        /// <summary>Single holds along a line: two jugs, two mini jugs.</summary>
        static void Line(Route route, float rise, params float[] middles)
        {
            for (int i = 0; i < middles.Length; i++) route.One(i % 4 > 1 ? HoldKind.MiniJug : HoldKind.Jug, middles[i], rise);
        }
    }
}
