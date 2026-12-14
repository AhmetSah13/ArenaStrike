using ArenaStrike.Combat;
using ArenaStrike.Match;
using ArenaStrike.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaStrike.UI
{
    /// <summary>Read-only view of the local player's health, ammo and score.</summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private Combatant player;
        [SerializeField] private WeaponHolder weapons;
        [SerializeField] private Text healthText;
        [SerializeField] private Text ammoText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text messageText;
        [SerializeField] private Graphic hitMarker;
        [SerializeField] private float hitMarkerSeconds = 0.12f;

        private float hitMarkerUntil;

        private void OnEnable() => weapons.TargetDamaged += ShowHitMarker;
        private void OnDisable() => weapons.TargetDamaged -= ShowHitMarker;

        private void Update()
        {
            Health health = player.Health;
            WeaponState weapon = weapons.Current;

            healthText.text = $"HP {Mathf.CeilToInt(health.Current)}";
            ammoText.text = weapon.IsReloading
                ? $"{weapon.Data.displayName}  RELOADING"
                : $"{weapon.Data.displayName}  {weapon.Ammo} / {weapon.Reserve}";
            scoreText.text = $"KILLS {player.Kills}   DEATHS {player.Deaths}";
            messageText.text = health.IsAlive ? string.Empty : "YOU DIED - RESPAWNING";
            hitMarker.enabled = Time.time < hitMarkerUntil;
        }

        private void ShowHitMarker() => hitMarkerUntil = Time.time + hitMarkerSeconds;
    }
}
