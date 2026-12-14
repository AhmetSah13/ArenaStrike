using ArenaStrike.Combat;
using ArenaStrike.Match;
using ArenaStrike.Player;
using ArenaStrike.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaStrike.UI
{
    /// <summary>Read-only view of the local player's health, ammo, score and the match clock.</summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Text healthText;
        [SerializeField] private Text ammoText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text messageText;
        [SerializeField] private Graphic hitMarker;
        [SerializeField] private float hitMarkerSeconds = 0.12f;

        private PlayerController bound;
        private WeaponHolder weapons;
        private float hitMarkerUntil;

        private void OnDestroy() => Bind(null);

        private void Update()
        {
            if (PlayerController.Local != bound) Bind(PlayerController.Local);
            root.SetActive(bound != null);
            if (bound == null) return;

            var me = bound.GetComponent<Combatant>();
            Health health = me.Health;

            healthText.text = $"HP {Mathf.CeilToInt(health.Current)}";
            ammoText.text = weapons.IsReloading
                ? $"{weapons.Data.displayName}  RELOADING"
                : $"{weapons.Data.displayName}  {weapons.Ammo} / {weapons.Reserve}";
            scoreText.text = Scoreboard(me);
            messageText.text = health.IsAlive ? string.Empty : "YOU DIED - RESPAWNING";
            hitMarker.enabled = Time.time < hitMarkerUntil;
        }

        private static string Scoreboard(Combatant me)
        {
            MatchManager match = MatchManager.Instance;
            int seconds = match != null ? Mathf.CeilToInt(match.SecondsLeft) : 0;
            string text = $"{seconds / 60}:{seconds % 60:00}\nKILLS {me.Kills}   DEATHS {me.Deaths}";

            foreach (Combatant other in Combatant.All)
                if (other.IsPlayer && other != me)
                    text += $"\nOPPONENT {other.Kills} / {other.Deaths}";
            return text;
        }

        private void Bind(PlayerController player)
        {
            if (weapons != null) weapons.TargetDamaged -= ShowHitMarker;
            bound = player;
            weapons = player != null ? player.GetComponent<WeaponHolder>() : null;
            if (weapons != null) weapons.TargetDamaged += ShowHitMarker;
        }

        private void ShowHitMarker() => hitMarkerUntil = Time.time + hitMarkerSeconds;
    }
}
