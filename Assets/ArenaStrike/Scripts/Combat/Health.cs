using System;
using UnityEngine;

namespace ArenaStrike.Combat
{
    /// <summary>Hit points and team membership of anything that can be damaged.</summary>
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private int team;

        private float current;
        private bool initialized;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;

        public float Max => maxHealth;
        public int Team => team;
        public float Current { get { EnsureInitialized(); return current; } }
        public bool IsAlive => Current > 0f;

        public void Configure(float max, int teamId)
        {
            maxHealth = max;
            team = teamId;
            current = max;
            initialized = true;
        }

        /// <returns>True if the damage was applied (target alive and on another team).</returns>
        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive || info.Amount <= 0f || info.SourceTeam == team) return false;

            current = Mathf.Max(0f, current - info.Amount);
            Damaged?.Invoke(info);
            if (current <= 0f) Died?.Invoke(info);
            return true;
        }

        public void Revive()
        {
            current = maxHealth;
            initialized = true;
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            current = maxHealth;
            initialized = true;
        }
    }
}
