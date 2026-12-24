using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// A short wall for trying fatigue, stumbles, falls and the rope. Not a wall for playing: it goes away with stage 3.
    /// Whoever rests on the jugs in the middle gets through the smooth part above them. Whoever does not is too tired for it.
    /// </summary>
    public static class TrialWall
    {
        public static readonly BoardLayout Layout = Build();

        static BoardLayout Build()
        {
            var route = new Route();
            // Easy start: nothing here tires.
            for (int i = 0; i < 2; i++) route.Row(HoldKind.Jug, 0.4f);
            // Tiring: a hand alone on a steep sloper is close to its limit.
            for (int i = 0; i < 3; i++) route.Row(HoldKind.Sloper, 0.35f, foot: HoldKind.SmallFoothold);
            // On jugs above good footholds every limb rests.
            route.Row(HoldKind.Jug, 0.4f);
            route.Rest(15f);
            // Smooth: a rested hand alone on a jug holds for about five seconds, a tired one lets go sooner.
            for (int i = 0; i < 2; i++) route.Row(HoldKind.Jug, 0.35f, foot: HoldKind.Smear);
            // Easy end.
            for (int i = 0; i < 2; i++) route.Row(HoldKind.Jug, 0.4f);
            return route.Finish("TrialWall", "Ściana prób", new Vector2(0f, route.Hands + 0.5f));
        }
    }
}
