using ArenaStrike.Combat;
using UnityEngine;

namespace ArenaStrike.Weapons
{
    public static class Hitscan
    {
        private const int MaxHits = 16;
        private static readonly RaycastHit[] Hits = new RaycastHit[MaxHits];

        /// <summary>Nearest hit along the ray that does not belong to the shooter.</summary>
        public static bool TryGetHit(Ray ray, float range, Transform shooter, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(ray, Hits, range, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            nearest = default;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.distance >= best || hit.transform.IsChildOf(shooter)) continue;
                best = hit.distance;
                nearest = hit;
            }

            return best < float.MaxValue;
        }

        public static Vector3 ApplySpread(Vector3 direction, float degrees)
        {
            if (degrees <= 0f) return direction.normalized;

            Vector2 offset = Random.insideUnitCircle * Mathf.Tan(degrees * Mathf.Deg2Rad);
            Quaternion look = Quaternion.LookRotation(direction);
            return (look * new Vector3(offset.x, offset.y, 1f)).normalized;
        }

        public static bool ApplyHit(in RaycastHit hit, WeaponData data, Vector3 direction, in DamageInfo damage)
        {
            Rigidbody body = hit.rigidbody;
            if (body != null && !body.isKinematic)
                body.AddForceAtPosition(direction * data.impactForce, hit.point, ForceMode.Impulse);

            Health health = hit.collider.GetComponentInParent<Health>();
            return health != null && health.TakeDamage(damage);
        }
    }
}
