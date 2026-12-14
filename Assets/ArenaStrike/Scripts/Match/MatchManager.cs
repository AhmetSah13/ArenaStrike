using System;
using System.Collections;
using System.Collections.Generic;
using ArenaStrike.Combat;
using UnityEngine;

namespace ArenaStrike.Match
{
    /// <summary>Owns match rules: scoring and respawning.</summary>
    public class MatchManager : MonoBehaviour
    {
        [SerializeField] private Combatant[] combatants = Array.Empty<Combatant>();
        [SerializeField] private Transform[] spawnPoints = Array.Empty<Transform>();
        [SerializeField, Min(0f)] private float respawnSeconds = 3f;

        private readonly List<Action> unsubscribers = new();

        public float RespawnSeconds => respawnSeconds;

        private void OnEnable()
        {
            foreach (Combatant combatant in combatants)
            {
                Combatant victim = combatant;
                Action<DamageInfo> onDied = info => OnDied(victim, info);
                // Cached: on scene unload the combatant may be destroyed before this manager is disabled.
                Health health = victim.Health;
                health.Died += onDied;
                unsubscribers.Add(() => health.Died -= onDied);
            }
        }

        private void OnDisable()
        {
            foreach (Action unsubscribe in unsubscribers) unsubscribe();
            unsubscribers.Clear();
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

            Transform spawn = PickSpawn(victim);
            victim.Health.Revive();
            if (victim.TryGetComponent(out IRespawnable respawnable))
                respawnable.Respawn(spawn.position, spawn.rotation);
        }

        private Transform PickSpawn(Combatant victim)
        {
            var positions = new List<Vector3>();
            foreach (Transform spawn in spawnPoints) positions.Add(spawn.position);

            var threats = new List<Vector3>();
            foreach (Combatant other in combatants)
                if (other.Health.Team != victim.Health.Team && other.Health.IsAlive)
                    threats.Add(other.transform.position);

            return spawnPoints[SpawnSelector.Farthest(positions, threats)];
        }
    }
}
