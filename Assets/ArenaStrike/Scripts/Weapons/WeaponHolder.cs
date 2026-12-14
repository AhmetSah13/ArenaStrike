using System;
using System.Collections.Generic;
using ArenaStrike.Combat;
using ArenaStrike.Match;
using Unity.Netcode;
using UnityEngine;

namespace ArenaStrike.Weapons
{
    /// <summary>
    /// Carries weapons and fires them. Shared by the player and the bots. Ammo, reloading and hit
    /// detection live on the server; the owning client only sends requests.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class WeaponHolder : NetworkBehaviour
    {
        private const float ShotLeniencySeconds = 0.05f;
        private const float MaxOriginError = 2f;
        private const float EyeHeight = 1.6f;

        [SerializeField] private WeaponData[] loadout = Array.Empty<WeaponData>();

        private readonly List<WeaponState> weapons = new();
        private readonly NetworkVariable<int> netIndex = new();
        private readonly NetworkVariable<int> netAmmo = new();
        private readonly NetworkVariable<int> netReserve = new();
        private readonly NetworkVariable<bool> netReloading = new();
        private Health health;
        private int index;
        private float nextRequestTime;

        /// <summary>
        /// Raised on every peer for each shot: pellet end points and surface normals
        /// (zero where a pellet hit nothing).
        /// </summary>
        public event Action<Vector3[], Vector3[]> Fired;
        /// <summary>Raised on the shooter's peer when a shot damaged something.</summary>
        public event Action TargetDamaged;

        private bool HasAuthorityOverAmmo => !IsSpawned || IsServer;

        public int CurrentIndex => HasAuthorityOverAmmo ? index : netIndex.Value;
        public WeaponData Data => loadout[CurrentIndex];
        public int Ammo => HasAuthorityOverAmmo ? weapons[index].Ammo : netAmmo.Value;
        public int Reserve => HasAuthorityOverAmmo ? weapons[index].Reserve : netReserve.Value;
        public bool IsReloading => HasAuthorityOverAmmo ? weapons[index].IsReloading : netReloading.Value;

        private void Awake()
        {
            health = GetComponent<Health>();
            foreach (WeaponData data in loadout) weapons.Add(new WeaponState(data));
        }

        public override void OnNetworkSpawn() => Publish();

        private void Update()
        {
            if (!HasAuthorityOverAmmo) return;
            weapons[index].Tick(Time.time);
            Publish();
        }

        // --- Requests from the owning client ---

        public void RequestFire(Vector3 origin, Vector3 direction)
        {
            if (Time.time < nextRequestTime || IsReloading) return;
            nextRequestTime = Time.time + Data.secondsBetweenShots;
            FireRpc(origin, direction);
        }

        public void RequestReload() => ReloadRpc();

        public void RequestSelect(int slot) => SelectRpc(slot);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void FireRpc(Vector3 origin, Vector3 direction)
        {
            // Movement is owner-authoritative, but a shot must still start near the shooter.
            Vector3 eye = transform.position + Vector3.up * EyeHeight;
            if ((origin - eye).sqrMagnitude > MaxOriginError * MaxOriginError) return;
            if (direction.sqrMagnitude < 0.5f) return;

            TryFire(origin, direction.normalized, ShotLeniencySeconds);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ReloadRpc() => Reload();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SelectRpc(int slot) => Select(slot);

        // --- Server side ---

        public void Select(int newIndex)
        {
            if (!HasAuthorityOverAmmo || newIndex == index || newIndex < 0 || newIndex >= weapons.Count) return;
            weapons[index].CancelReload();
            index = newIndex;
        }

        public void Reload()
        {
            if (HasAuthorityOverAmmo) weapons[index].TryStartReload(Time.time);
        }

        public bool TryFire(Vector3 origin, Vector3 direction, float leniency = 0f)
        {
            if (!HasAuthorityOverAmmo || !health.IsAlive || !MatchManager.AcceptsFire) return false;

            WeaponState weapon = weapons[index];
            if (!weapon.TryFire(Time.time, leniency))
            {
                if (weapon.Ammo == 0) weapon.TryStartReload(Time.time);
                return false;
            }

            WeaponData data = weapon.Data;
            var damage = new DamageInfo(data.damage, gameObject, health.Team);
            var ends = new Vector3[data.pelletsPerShot];
            var normals = new Vector3[data.pelletsPerShot];
            bool damagedSomething = false;

            for (int i = 0; i < data.pelletsPerShot; i++)
            {
                Vector3 pellet = Hitscan.ApplySpread(direction, data.spreadDegrees);
                ends[i] = origin + pellet * data.range;
                if (!Hitscan.TryGetHit(new Ray(origin, pellet), data.range, transform, out RaycastHit hit)) continue;

                ends[i] = hit.point;
                normals[i] = hit.normal;
                damagedSomething |= Hitscan.ApplyHit(hit, data, pellet, damage);
            }

            if (IsSpawned)
            {
                ShotRpc(ends, normals);
                if (damagedSomething) HitConfirmedRpc();
            }

            return true;
        }

        public void RefillAll()
        {
            if (!HasAuthorityOverAmmo) return;
            foreach (WeaponState weapon in weapons) weapon.Refill();
            index = 0;
        }

        private void Publish()
        {
            if (!IsSpawned || !IsServer) return;
            WeaponState weapon = weapons[index];
            netIndex.Value = index;
            netAmmo.Value = weapon.Ammo;
            netReserve.Value = weapon.Reserve;
            netReloading.Value = weapon.IsReloading;
        }

        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        private void ShotRpc(Vector3[] ends, Vector3[] normals) => Fired?.Invoke(ends, normals);

        [Rpc(SendTo.Owner)]
        private void HitConfirmedRpc() => TargetDamaged?.Invoke();
    }
}
