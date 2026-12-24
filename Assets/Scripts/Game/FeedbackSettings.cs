namespace ClimbingSim.Game
{
    /// <summary>Signals for the player, each with its own switch, to compare the game with and without it.</summary>
    public sealed class FeedbackSettings
    {
        public bool Tremble = true, Slip = true, Sway = true, Tired = true, Losing = true, Flash = true, Outline = true;
    }
}
