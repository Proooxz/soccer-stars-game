namespace SoccerStars.Core
{
    public enum TeamSide
    {
        Left = 0,
        Right = 1
    }

    public static class TeamSideExtensions
    {
        public static TeamSide Opponent(this TeamSide side) => side == TeamSide.Left ? TeamSide.Right : TeamSide.Left;
    }
}
