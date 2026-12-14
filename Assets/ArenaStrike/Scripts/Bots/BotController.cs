using System;
using ArenaStrike.Combat;
using ArenaStrike.Match;
using ArenaStrike.Weapons;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;

namespace ArenaStrike.Bots
{
    /// <summary>
    /// Patrols, chases and shoots the closest visible player using the NavMesh. Runs on the server;
    /// clients only see the replicated transform and life state.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(WeaponHolder), typeof(Health))]
    public class BotController : NetworkBehaviour, IRespawnable
    {
        private const float ArrivalTolerance = 0.6f;

        [SerializeField] private Transform eyes;
        [SerializeField] private Transform[] patrolPoints = Array.Empty<Transform>();
        [SerializeField, Tooltip("Height above the target's pivot that is looked at and aimed for.")]
        private float targetHeight = 1.1f;
        [SerializeField] private float sightRange = 30f;
        [SerializeField] private float attackRange = 18f;
        [SerializeField] private float turnDegreesPerSecond = 360f;
        [SerializeField, Tooltip("Delay between spotting the target and the first shot.")]
        private float reactionSeconds = 0.5f;
        [SerializeField, Tooltip("Extra aim error on top of the weapon's spread.")]
        private float aimErrorDegrees = 3f;

        private NavMeshAgent agent;
        private WeaponHolder weapons;
        private Health health;
        private Collider[] colliders;
        private Renderer[] renderers;
        private Health target;
        private Vector3 lastKnownPosition;
        private float attackStartedAt;

        public BotState State { get; private set; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            weapons = GetComponent<WeaponHolder>();
            health = GetComponent<Health>();
            colliders = GetComponentsInChildren<Collider>();
            renderers = Array.FindAll(GetComponentsInChildren<Renderer>(), r => r is MeshRenderer);
        }

        public override void OnNetworkSpawn()
        {
            health.LifeChanged += SetPresent;
            if (IsServer) health.Damaged += OnDamaged;
            else agent.enabled = false;
            if (!health.IsAlive) SetPresent(false);
        }

        public override void OnNetworkDespawn()
        {
            health.LifeChanged -= SetPresent;
            health.Damaged -= OnDamaged;
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !health.IsAlive || !agent.isOnNavMesh) return;

            if (!MatchManager.AcceptsFire)
            {
                agent.ResetPath();
                return;
            }

            BotPerception perception = Perceive();
            BotState next = BotBrain.Next(State, perception, sightRange, attackRange);
            if (next != State) Enter(next);

            switch (State)
            {
                case BotState.Patrol: Patrol(); break;
                case BotState.Chase: agent.SetDestination(lastKnownPosition); break;
                case BotState.Attack: Attack(); break;
            }
        }

        public void Respawn(Vector3 position, Quaternion rotation)
        {
            SetPresent(true);
            agent.Warp(position);
            GetComponent<NetworkTransform>().Teleport(position, rotation, transform.localScale);
            weapons.RefillAll();
            target = null;
            Enter(BotState.Patrol);
        }

        private BotPerception Perceive()
        {
            Health visible = NearestVisiblePlayer(out float distance);
            if (visible != null) target = visible;

            var perception = new BotPerception
            {
                TargetAlive = target != null && target.IsAlive,
                CanSeeTarget = visible != null,
                Distance = distance,
                ReachedLastKnownPosition = HasArrived()
            };

            if (visible != null) lastKnownPosition = visible.transform.position;
            return perception;
        }

        private Health NearestVisiblePlayer(out float nearest)
        {
            Health best = null;
            nearest = float.MaxValue;
            foreach (Combatant combatant in Combatant.All)
            {
                if (!combatant.IsPlayer || !combatant.Health.IsAlive) continue;

                Vector3 toPlayer = DirectionTo(combatant.Health);
                float distance = toPlayer.magnitude;
                if (distance > sightRange || distance >= nearest) continue;
                if (!Hitscan.TryGetHit(new Ray(eyes.position, toPlayer), sightRange, transform, out RaycastHit hit)
                    || !hit.transform.IsChildOf(combatant.transform)) continue;

                best = combatant.Health;
                nearest = distance;
            }

            return best;
        }

        private void Enter(BotState state)
        {
            State = state;
            agent.ResetPath();
            if (state == BotState.Attack) attackStartedAt = Time.time;
            if (state == BotState.Chase) agent.SetDestination(lastKnownPosition);
        }

        private void Patrol()
        {
            if (patrolPoints.Length == 0 || agent.pathPending || !HasArrived()) return;

            Transform point = patrolPoints[UnityEngine.Random.Range(0, patrolPoints.Length)];
            agent.SetDestination(point.position);
        }

        private void Attack()
        {
            Vector3 toTarget = DirectionTo(target);
            Vector3 flat = Vector3.ProjectOnPlane(toTarget, Vector3.up);
            if (flat.sqrMagnitude > 0f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(flat), turnDegreesPerSecond * Time.deltaTime);

            if (Time.time - attackStartedAt < reactionSeconds) return;
            weapons.TryFire(eyes.position, Hitscan.ApplySpread(toTarget, aimErrorDegrees));
        }

        private Vector3 DirectionTo(Health other) =>
            other.transform.position + Vector3.up * targetHeight - eyes.position;

        private bool HasArrived() =>
            !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= ArrivalTolerance);

        private void OnDamaged(DamageInfo info)
        {
            // Being shot reveals the attacker even outside the line of sight.
            if (State != BotState.Patrol || info.Source == null || !agent.isOnNavMesh) return;
            if (!info.Source.TryGetComponent(out Health attacker)) return;
            target = attacker;
            lastKnownPosition = info.Source.transform.position;
            Enter(BotState.Chase);
        }

        private void SetPresent(bool present)
        {
            if (IsServer)
            {
                if (!present && agent.isOnNavMesh) agent.ResetPath();
                agent.enabled = present;
            }

            foreach (Collider part in colliders) part.enabled = present;
            foreach (Renderer part in renderers) part.enabled = present;
        }
    }
}
