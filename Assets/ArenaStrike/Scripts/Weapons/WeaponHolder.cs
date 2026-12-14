using System;
using System.Collections.Generic;
using ArenaStrike.Combat;
using UnityEngine;

namespace ArenaStrike.Weapons
{
    /// <summary>Carries weapons and fires them. Shared by the player and the bots.</summary>
    [RequireComponent(typeof(Health))]
    public class WeaponHolder : MonoBehaviour
    {
        [SerializeField] private WeaponData[] loadout = Array.Empty<WeaponData>();

        private readonly List<WeaponState> weapons = new();
        private Health health;
        private int index;

        /// <summary>Raised once per pellet with its end point.</summary>
        public event Action<Vector3> PelletFired;
        public event Action TargetDamaged;

        public WeaponState Current => weapons[index];
        public int CurrentIndex => index;

        private void Awake()
        {
            health = GetComponent<Health>();
            foreach (WeaponData data in loadout) weapons.Add(new WeaponState(data));
        }

        private void Update() => Current.Tick(Time.time);

        public void Select(int newIndex)
        {
            if (newIndex == index || newIndex < 0 || newIndex >= weapons.Count) return;
            Current.CancelReload();
            index = newIndex;
        }

        public void Reload() => Current.TryStartReload(Time.time);

        public bool TryFire(Vector3 origin, Vector3 direction)
        {
            WeaponState weapon = Current;
            if (!weapon.TryFire(Time.time))
            {
                if (weapon.Ammo == 0) weapon.TryStartReload(Time.time);
                return false;
            }

            WeaponData data = weapon.Data;
            var damage = new DamageInfo(data.damage, gameObject, health.Team);
            bool damagedSomething = false;

            for (int i = 0; i < data.pelletsPerShot; i++)
            {
                Vector3 pellet = Hitscan.ApplySpread(direction, data.spreadDegrees);
                Vector3 end = origin + pellet * data.range;
                if (Hitscan.TryGetHit(new Ray(origin, pellet), data.range, transform, out RaycastHit hit))
                {
                    end = hit.point;
                    damagedSomething |= Hitscan.ApplyHit(hit, data, pellet, damage);
                }

                PelletFired?.Invoke(end);
            }

            if (damagedSomething) TargetDamaged?.Invoke();
            return true;
        }

        public void RefillAll()
        {
            foreach (WeaponState weapon in weapons) weapon.Refill();
            index = 0;
        }
    }
}
