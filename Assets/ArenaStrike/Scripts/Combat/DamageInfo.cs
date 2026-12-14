using UnityEngine;

namespace ArenaStrike.Combat
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly GameObject Source;
        public readonly int SourceTeam;

        public DamageInfo(float amount, GameObject source, int sourceTeam)
        {
            Amount = amount;
            Source = source;
            SourceTeam = sourceTeam;
        }
    }
}
