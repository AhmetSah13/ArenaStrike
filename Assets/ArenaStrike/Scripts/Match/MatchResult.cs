namespace ArenaStrike.Match
{
    public enum MatchOutcome { Victory, Defeat, Draw }

    public static class MatchResult
    {
        /// <summary>More kills wins; with equal kills, fewer deaths wins.</summary>
        public static MatchOutcome For(int kills, int deaths, int otherKills, int otherDeaths)
        {
            int comparison = kills != otherKills ? kills.CompareTo(otherKills) : otherDeaths.CompareTo(deaths);
            return comparison > 0 ? MatchOutcome.Victory
                : comparison < 0 ? MatchOutcome.Defeat
                : MatchOutcome.Draw;
        }
    }
}
