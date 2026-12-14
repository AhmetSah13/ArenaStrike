using UnityEngine;

namespace ArenaStrike.Weapons
{
    [CreateAssetMenu(fileName = "Weapon", menuName = "ArenaStrike/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        public string displayName = "Weapon";

        [Header("Damage")]
        [Min(0f)] public float damage = 20f;
        [Min(1f)] public float range = 100f;
        [Min(1)] public int pelletsPerShot = 1;
        [Range(0f, 15f)] public float spreadDegrees = 1f;
        [Min(0f)] public float impactForce = 4f;

        [Header("Fire")]
        [Min(0.01f)] public float secondsBetweenShots = 0.1f;
        public bool automatic = true;

        [Header("Audio")]
        public AudioClip fireSound;
        public AudioClip reloadSound;

        [Header("Ammo")]
        [Min(1)] public int magazineSize = 30;
        [Min(0)] public int reserveAmmo = 90;
        [Min(0f)] public float reloadSeconds = 1.5f;
    }
}
