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

        /// <param name="leniency">How much earlier than the fire rate allows a shot is still accepted (network jitter).</param>
        public bool TryFire(float time, float leniency = 0f)
        {
            Tick(time);
            if (IsReloading || Ammo <= 0 || time + leniency < nextShotTime) return false;

            Ammo--;
            // Advancing from the schedule keeps the average rate even when shots arrive early.
            nextShotTime = Math.Max(nextShotTime, time) + Data.secondsBetweenShots;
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
