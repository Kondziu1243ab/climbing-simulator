using System.Collections.Generic;
using System.Linq;

namespace ClimbingSim.Core
{
    /// <summary>
    /// Walls of the main mode, climbed against the clock. A new wall is one file with its layout and an entry here.
    /// Its scene (Climbing > Rebuild Walls), its best time, the tests and the tools follow from this list.
    /// </summary>
    public static class Walls
    {
        /// <summary>The game starts on the first one.</summary>
        public static readonly IReadOnlyList<BoardLayout> All = new[] { SpeedWall.Layout, SprintWall.Layout, TrialWall.Layout };

        public static BoardLayout Get(string name) => All.First(wall => wall.Name == name);
    }
}
