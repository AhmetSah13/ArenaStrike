namespace ArenaStrike.Bots
{
    public enum BotState { Patrol, Chase, Attack }

    public struct BotPerception
    {
        public bool TargetAlive;
        public bool CanSeeTarget;
        public float Distance;
        public bool ReachedLastKnownPosition;
    }

    /// <summary>Transition rules of the bot state machine.</summary>
    public static class BotBrain
    {
        public static BotState Next(BotState current, in BotPerception p, float sightRange, float attackRange)
        {
            if (!p.TargetAlive) return BotState.Patrol;

            if (p.CanSeeTarget && p.Distance <= attackRange) return BotState.Attack;
            if (p.CanSeeTarget && p.Distance <= sightRange) return BotState.Chase;

            // Lost the target: search where it was last seen before giving up.
            if (current != BotState.Patrol && !p.ReachedLastKnownPosition) return BotState.Chase;

            return BotState.Patrol;
        }
    }
}
