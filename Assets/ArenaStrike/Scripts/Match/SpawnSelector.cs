using System.Collections.Generic;
using UnityEngine;

namespace ArenaStrike.Match
{
    public static class SpawnSelector
    {
        /// <summary>Index of the spawn point whose closest threat is farthest away.</summary>
        public static int Farthest(IReadOnlyList<Vector3> spawns, IReadOnlyList<Vector3> threats)
        {
            int best = 0;
            float bestDistance = -1f;
            for (int i = 0; i < spawns.Count; i++)
            {
                float closest = float.MaxValue;
                for (int j = 0; j < threats.Count; j++)
                    closest = Mathf.Min(closest, (spawns[i] - threats[j]).sqrMagnitude);

                if (closest <= bestDistance) continue;
                bestDistance = closest;
                best = i;
            }

            return best;
        }
    }
}
