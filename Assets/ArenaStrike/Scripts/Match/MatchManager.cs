using System;
using System.Collections;
using System.Collections.Generic;
using ArenaStrike.Combat;
using Unity.Netcode;
using UnityEngine;

namespace ArenaStrike.Match
{
    /// <summary>Server-side match rules: teams, scoring, respawning and the match clock.</summary>
    public class MatchManager : NetworkBehaviour
    {
        private const int FirstPlayerTeam = 10; // Every player is its own team: deathmatch.

        [SerializeField] private Transform[] spawnPoints = Array.Empty<Transform>();
        [SerializeField, Min(0f)] private float respawnSeconds = 3f;
        [SerializeField, Min(1f)] private float matchSeconds = 180f;

        private readonly NetworkVariable<bool> finished = new();
        private readonly NetworkVariable<double> endTime = new();
        private readonly Dictionary<Combatant, Action<DamageInfo>> deathHandlers = new();

        public static MatchManager Instance { get; private set; }

        /// <summary>False once the clock has run out, until the next match starts.</summary>
        public static bool AcceptsFire => Instance == null || !Instance.IsFinished;

        public bool IsFinished => IsSpawned && finished.Value;
        public float SecondsLeft => !IsSpawned || IsFinished
            ? 0f
            : Mathf.Max(0f, (float)(endTime.Value - NetworkManager.ServerTime.Time));

        private void Awake() => Instance = this;

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unsubscribe();
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;

            Combatant.Added += Register;
            Combatant.Removed += Unregister;
            foreach (Combatant combatant in Combatant.All) Register(combatant);
            StartMatch();
        }

        public override void OnNetworkDespawn() => Unsubscribe();

        private void Update()
        {
            if (IsSpawned && IsServer && !finished.Value && NetworkManager.ServerTime.Time >= endTime.Value)
                finished.Value = true;
        }

        /// <summary>Server only: clears the score and puts everyone back on a spawn point.</summary>
        public void StartMatch(float? durationSeconds = null)
        {
            if (!IsServer) return;

            StopAllCoroutines();
            finished.Value = false;
            endTime.Value = NetworkManager.ServerTime.Time + (durationSeconds ?? matchSeconds);

            foreach (Combatant combatant in Combatant.All) combatant.ResetScore();
            foreach (Combatant combatant in Combatant.All) Respawn(combatant);
        }

        /// <summary>Server only: the spawn point farthest from every other living combatant.</summary>
        public Transform PickSpawn(Combatant ignore = null)
        {
            var positions = new List<Vector3>();
            foreach (Transform spawn in spawnPoints) positions.Add(spawn.position);

            var threats = new List<Vector3>();
            foreach (Combatant other in Combatant.All)
                if (other != ignore && other.Health.IsAlive)
                    threats.Add(other.transform.position);

            return spawnPoints[SpawnSelector.Farthest(positions, threats)];
        }

        private void Register(Combatant combatant)
        {
            if (deathHandlers.ContainsKey(combatant)) return;

            if (combatant.IsPlayer)
                combatant.Health.SetTeam(FirstPlayerTeam + (int)combatant.OwnerClientId);

            Action<DamageInfo> handler = info => OnDied(combatant, info);
            combatant.Health.Died += handler;
            deathHandlers.Add(combatant, handler);

            // A second player turns the warm-up against bots into a fresh duel.
            if (combatant.IsPlayer && PlayerCount() == 2)
                StartCoroutine(StartMatchNextFrame());
        }

        private IEnumerator StartMatchNextFrame()
        {
            yield return null;
            StartMatch();
        }

        private void Unregister(Combatant combatant)
        {
            if (!deathHandlers.TryGetValue(combatant, out Action<DamageInfo> handler)) return;
            combatant.Health.Died -= handler;
            deathHandlers.Remove(combatant);
        }

        private void Unsubscribe()
        {
            Combatant.Added -= Register;
            Combatant.Removed -= Unregister;
            deathHandlers.Clear();
        }

        private static int PlayerCount()
        {
            int count = 0;
            foreach (Combatant combatant in Combatant.All)
                if (combatant.IsPlayer) count++;
            return count;
        }

        private void OnDied(Combatant victim, DamageInfo info)
        {
            victim.AddDeath();
            if (info.Source != null && info.Source.TryGetComponent(out Combatant killer) && killer != victim)
                killer.AddKill();

            StartCoroutine(RespawnAfterDelay(victim));
        }

        private IEnumerator RespawnAfterDelay(Combatant victim)
        {
            yield return new WaitForSeconds(respawnSeconds);
            if (victim != null && victim.IsSpawned) Respawn(victim);
        }

        private void Respawn(Combatant combatant)
        {
            Transform spawn = PickSpawn(combatant);
            combatant.Health.Revive();
            if (combatant.TryGetComponent(out IRespawnable respawnable))
                respawnable.Respawn(spawn.position, spawn.rotation);
        }
    }
}
