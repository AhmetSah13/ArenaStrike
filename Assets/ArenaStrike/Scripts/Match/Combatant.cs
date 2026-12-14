using ArenaStrike.Combat;
using UnityEngine;

namespace ArenaStrike.Match
{
    /// <summary>A participant of the match and its score.</summary>
    [RequireComponent(typeof(Health))]
    public class Combatant : MonoBehaviour
    {
        private Health health;

        public Health Health => health != null ? health : health = GetComponent<Health>();
        public int Kills { get; private set; }
        public int Deaths { get; private set; }

        public void AddKill() => Kills++;
        public void AddDeath() => Deaths++;
    }
}
