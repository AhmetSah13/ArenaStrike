using ArenaStrike.Weapons;
using UnityEngine;

namespace ArenaStrike.Effects
{
    /// <summary>Local presentation of a weapon holder: muzzle flash, tracers, impacts and sounds.</summary>
    public class WeaponEffects : MonoBehaviour
    {
        [SerializeField] private WeaponHolder holder;
        [SerializeField] private Transform muzzle;
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private AudioSource audioSource;

        private bool wasReloading;

        private void OnEnable() => holder.Fired += OnFired;
        private void OnDisable() => holder.Fired -= OnFired;

        private void Update()
        {
            bool reloading = holder.IsReloading;
            if (reloading && !wasReloading) Play(holder.Data.reloadSound);
            wasReloading = reloading;
        }

        private void OnFired(Vector3[] ends, Vector3[] normals)
        {
            muzzleFlash.Play();
            Play(holder.Data.fireSound);

            EffectsPool pool = EffectsPool.Instance;
            if (pool == null) return;
            for (int i = 0; i < ends.Length; i++)
            {
                pool.Tracer(muzzle.position, ends[i]);
                if (normals[i] != Vector3.zero) pool.Impact(ends[i], normals[i]);
            }
        }

        private void Play(AudioClip clip)
        {
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
