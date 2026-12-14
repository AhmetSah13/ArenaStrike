using System;
using ArenaStrike.Combat;
using ArenaStrike.Match;
using ArenaStrike.Weapons;
using UnityEngine;
using UnityEngine.AI;

namespace ArenaStrike.Bots
{
    /// <summary>Patrols, chases and shoots a single target using the NavMesh.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(WeaponHolder), typeof(Health))]
    public class BotController : MonoBehaviour, IRespawnable
    {
        private const float ArrivalTolerance = 0.6f;

        [SerializeField] private Health target;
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
        private Vector3 lastKnownPosition;
        private float attackStartedAt;

        public BotState State { get; private set; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            weapons = GetComponent<WeaponHolder>();
            health = GetComponent<Health>();
            colliders = GetComponentsInChildren<Collider>();
            renderers = GetComponentsInChildren<Renderer>();
        }

        private void OnEnable()
        {
            health.Died += OnDied;
            health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            health.Died -= OnDied;
            health.Damaged -= OnDamaged;
        }

        private void Update()
        {
            if (!health.IsAlive || !agent.isOnNavMesh) return;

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
            transform.rotation = rotation;
            weapons.RefillAll();
            Enter(BotState.Patrol);
        }

        private BotPerception Perceive()
        {
            var perception = new BotPerception { TargetAlive = target != null && target.IsAlive };
            if (!perception.TargetAlive) return perception;

            Vector3 toTarget = DirectionToTarget();
            perception.Distance = toTarget.magnitude;
            perception.CanSeeTarget = perception.Distance <= sightRange
                && Hitscan.TryGetHit(new Ray(eyes.position, toTarget), sightRange, transform, out RaycastHit hit)
                && hit.transform.IsChildOf(target.transform);

            if (perception.CanSeeTarget) lastKnownPosition = target.transform.position;
            perception.ReachedLastKnownPosition = HasArrived();
            return perception;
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
            Vector3 toTarget = DirectionToTarget();
            Vector3 flat = Vector3.ProjectOnPlane(toTarget, Vector3.up);
            if (flat.sqrMagnitude > 0f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(flat), turnDegreesPerSecond * Time.deltaTime);

            if (Time.time - attackStartedAt < reactionSeconds) return;
            weapons.TryFire(eyes.position, Hitscan.ApplySpread(toTarget, aimErrorDegrees));
        }

        private Vector3 DirectionToTarget() =>
            target.transform.position + Vector3.up * targetHeight - eyes.position;

        private bool HasArrived() =>
            !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= ArrivalTolerance);

        private void OnDamaged(DamageInfo info)
        {
            // Being shot reveals the attacker even outside the line of sight.
            if (State != BotState.Patrol || info.Source == null || !agent.isOnNavMesh) return;
            lastKnownPosition = info.Source.transform.position;
            Enter(BotState.Chase);
        }

        private void OnDied(DamageInfo _)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            SetPresent(false);
        }

        private void SetPresent(bool present)
        {
            agent.enabled = present;
            foreach (Collider part in colliders) part.enabled = present;
            foreach (Renderer part in renderers) part.enabled = present;
        }
    }
}
