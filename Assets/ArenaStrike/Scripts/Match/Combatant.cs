using System;
using System.Collections.Generic;
using ArenaStrike.Combat;
using Unity.Netcode;
using UnityEngine;

namespace ArenaStrike.Match
{
    /// <summary>A participant of the match and its replicated score.</summary>
    [RequireComponent(typeof(Health))]
    public class Combatant : NetworkBehaviour
    {
        private static readonly List<Combatant> Spawned = new();

        [SerializeField] private bool isPlayer;

        private readonly NetworkVariable<int> netKills = new();
        private readonly NetworkVariable<int> netDeaths = new();
        private Health health;
        private int kills;
        private int deaths;

        public static event Action<Combatant> Added;
        public static event Action<Combatant> Removed;

        /// <summary>Every combatant currently spawned on this peer.</summary>
        public static IReadOnlyList<Combatant> All => Spawned;

        public bool IsPlayer => isPlayer;
        public Health Health => health != null ? health : health = GetComponent<Health>();
        public int Kills => IsSpawned && !IsServer ? netKills.Value : kills;
        public int Deaths => IsSpawned && !IsServer ? netDeaths.Value : deaths;

        public override void OnNetworkSpawn()
        {
            Spawned.Add(this);
            Added?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            Spawned.Remove(this);
            Removed?.Invoke(this);
        }

        public void AddKill() => SetScore(kills + 1, deaths);
        public void AddDeath() => SetScore(kills, deaths + 1);
        public void ResetScore() => SetScore(0, 0);

        private void SetScore(int newKills, int newDeaths)
        {
            kills = newKills;
            deaths = newDeaths;
            if (!IsSpawned || !IsServer) return;
            netKills.Value = kills;
            netDeaths.Value = deaths;
        }
    }
}
