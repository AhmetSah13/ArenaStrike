using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace ArenaStrike.Effects
{
    /// <summary>Reuses tracer lines and impact particles instead of creating one per shot.</summary>
    public class EffectsPool : MonoBehaviour
    {
        [SerializeField] private LineRenderer tracerPrefab;
        [SerializeField] private ParticleSystem impactPrefab;
        [SerializeField] private float tracerSeconds = 0.05f;

        private ObjectPool<LineRenderer> tracers;
        private ObjectPool<ParticleSystem> impacts;

        public static EffectsPool Instance { get; private set; }

        public int CreatedImpacts => impacts.CountAll;

        private void Awake()
        {
            Instance = this;
            tracers = Pool(tracerPrefab, 32);
            impacts = Pool(impactPrefab, 32);
        }

        public void Tracer(Vector3 from, Vector3 to)
        {
            LineRenderer line = tracers.Get();
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            StartCoroutine(ReleaseAfter(tracers, line, tracerSeconds));
        }

        public void Impact(Vector3 position, Vector3 normal)
        {
            ParticleSystem impact = impacts.Get();
            impact.transform.SetPositionAndRotation(position, Quaternion.LookRotation(normal));
            impact.Play();
            StartCoroutine(ReleaseAfter(impacts, impact, impact.main.duration + impact.main.startLifetime.constantMax));
        }

        private ObjectPool<T> Pool<T>(T prefab, int capacity) where T : Component =>
            new(() => Instantiate(prefab, transform),
                item => item.gameObject.SetActive(true),
                item => item.gameObject.SetActive(false),
                // Pools can be cleared after the scene (and its items) are already gone.
                item => { if (item != null) Destroy(item.gameObject); },
                defaultCapacity: capacity);

        private static IEnumerator ReleaseAfter<T>(ObjectPool<T> pool, T item, float seconds) where T : class
        {
            yield return new WaitForSeconds(seconds);
            pool.Release(item);
        }
    }
}
