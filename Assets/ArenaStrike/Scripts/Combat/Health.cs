using System;
using Unity.Netcode;
using UnityEngine;

namespace ArenaStrike.Combat
{
    /// <summary>
    /// Hit points and team membership of anything that can be damaged. The server is the only writer;
    /// clients receive the value through a NetworkVariable.
    /// </summary>
    public class Health : NetworkBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private int team;

        private readonly NetworkVariable<float> replicated = new();
        private float current;
        private bool initialized;
        private bool wasAlive = true;

        /// <summary>Raised on the server only.</summary>
        public event Action<DamageInfo> Damaged;
        /// <summary>Raised on the server only.</summary>
        public event Action<DamageInfo> Died;
        /// <summary>Raised on every peer when the object dies or comes back.</summary>
        public event Action<bool> LifeChanged;

        public float Max => maxHealth;
        public int Team => team;
        public float Current { get { EnsureInitialized(); return current; } }
        public bool IsAlive => Current > 0f;

        private bool IsRemote => IsSpawned && !IsServer;

        public void Configure(float max, int teamId)
        {
            maxHealth = max;
            team = teamId;
            current = max;
            initialized = true;
        }

        public void SetTeam(int teamId) => team = teamId;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                replicated.Value = Current;
                return;
            }

            replicated.OnValueChanged += OnReplicated;
            Apply(replicated.Value);
        }

        public override void OnNetworkDespawn() => replicated.OnValueChanged -= OnReplicated;

        /// <returns>True if the damage was applied (target alive and on another team).</returns>
        public bool TakeDamage(DamageInfo info)
        {
            if (IsRemote || !IsAlive || info.Amount <= 0f || info.SourceTeam == team) return false;

            Publish(Mathf.Max(0f, current - info.Amount));
            Damaged?.Invoke(info);
            if (current <= 0f) Died?.Invoke(info);
            return true;
        }

        public void Revive()
        {
            if (IsRemote) return;
            Publish(maxHealth);
        }

        private void Publish(float value)
        {
            if (IsSpawned) replicated.Value = value;
            Apply(value);
        }

        private void OnReplicated(float previous, float value) => Apply(value);

        private void Apply(float value)
        {
            current = value;
            initialized = true;

            bool alive = value > 0f;
            if (alive == wasAlive) return;
            wasAlive = alive;
            LifeChanged?.Invoke(alive);
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            current = maxHealth;
            initialized = true;
        }
    }
}
