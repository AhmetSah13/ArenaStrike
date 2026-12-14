using System;

namespace ArenaStrike.Weapons
{
    /// <summary>
    /// Runtime ammo, cooldown and reload rules of one weapon. Time is passed in, so the rules
    /// are deterministic and testable without a scene.
    /// </summary>
    public class WeaponState
    {
        private float nextShotTime;
        private float reloadDoneTime;

        public WeaponState(WeaponData data)
        {
            Data = data;
            Refill();
        }

        public WeaponData Data { get; }
        public int Ammo { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; private set; }

        public bool TryFire(float time)
        {
            Tick(time);
            if (IsReloading || Ammo <= 0 || time < nextShotTime) return false;

            Ammo--;
            nextShotTime = time + Data.secondsBetweenShots;
            return true;
        }

        public bool TryStartReload(float time)
        {
            if (IsReloading || Reserve <= 0 || Ammo >= Data.magazineSize) return false;

            IsReloading = true;
            reloadDoneTime = time + Data.reloadSeconds;
            return true;
        }

        public void Tick(float time)
        {
            if (!IsReloading || time < reloadDoneTime) return;

            int loaded = Math.Min(Data.magazineSize - Ammo, Reserve);
            Ammo += loaded;
            Reserve -= loaded;
            IsReloading = false;
        }

        public void CancelReload() => IsReloading = false;

        public void Refill()
        {
            Ammo = Data.magazineSize;
            Reserve = Data.reserveAmmo;
            IsReloading = false;
            nextShotTime = 0f;
        }
    }
}
