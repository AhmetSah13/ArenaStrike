using System.Collections;
using System.Linq;
using ArenaStrike.Bots;
using ArenaStrike.Match;
using ArenaStrike.Player;
using ArenaStrike.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArenaStrike.Tests
{
    /// <summary>Drives the real arena scene with simulated devices.</summary>
    public class ArenaGameplayTests : InputTestFixture
    {
        private Keyboard keyboard;
        private Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTest]
        public IEnumerator Player_MovesAndJumpsFromKeyboard()
        {
            yield return LoadArena();
            Transform player = Player().transform;
            Vector3 start = player.position;

            Press(keyboard.wKey);
            yield return new WaitForSeconds(0.5f);
            Release(keyboard.wKey);
            Assert.Greater(player.position.z - start.z, 2f, "moved forward");

            yield return new WaitForSeconds(0.2f);
            Press(keyboard.spaceKey);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(player.position.y, 0.8f, "left the ground");
            Release(keyboard.spaceKey);
        }

        [UnityTest]
        public IEnumerator Player_ShootsBotToDeath_ScoresAndBotRespawns()
        {
            yield return LoadArena();
            Combatant player = Player();
            BotController bot = Object.FindAnyObjectByType<BotController>();
            var victim = bot.GetComponent<Combatant>();
            bot.GetComponent<NavMeshAgent>().speed = 0f;
            bot.GetComponent<NavMeshAgent>().Warp(player.transform.position + Vector3.forward * 6f);
            yield return new WaitForFixedUpdate();

            Press(mouse.leftButton);
            yield return WaitUntil(() => !victim.Health.IsAlive, 3f);
            Release(mouse.leftButton);

            Assert.IsFalse(victim.Health.IsAlive, "bot died");
            Assert.AreEqual(1, player.Kills);
            Assert.AreEqual(1, victim.Deaths);
            WeaponState weapon = player.GetComponent<WeaponHolder>().Current;
            Assert.Less(weapon.Ammo, weapon.Data.magazineSize, "ammo consumed");

            Press(keyboard.rKey);
            yield return new WaitForSeconds(weapon.Data.reloadSeconds + 0.2f);
            Release(keyboard.rKey);
            Assert.AreEqual(weapon.Data.magazineSize, weapon.Ammo, "reloaded");

            yield return WaitUntil(() => victim.Health.IsAlive, 5f);
            Assert.AreEqual(victim.Health.Max, victim.Health.Current, "respawned with full health");
        }

        [UnityTest]
        public IEnumerator Bots_PatrolOnNavMesh_ThenKillVisiblePlayer_WhoRespawns()
        {
            yield return LoadArena();
            Combatant player = Player();
            BotController[] bots = Object.FindObjectsByType<BotController>();
            Vector3[] starts = bots.Select(b => b.transform.position).ToArray();

            yield return new WaitForSeconds(1f);
            Assert.IsTrue(bots.All(b => b.GetComponent<NavMeshAgent>().isOnNavMesh));
            Assert.IsTrue(bots.Where((b, i) => Vector3.Distance(b.transform.position, starts[i]) > 0.5f).Any(),
                "bots moved");

            bots[0].GetComponent<NavMeshAgent>().Warp(player.transform.position + Vector3.forward * 6f);
            Time.timeScale = 4f;
            yield return WaitUntil(() => !player.Health.IsAlive, 60f);
            Assert.IsFalse(player.Health.IsAlive, "bots can kill the player");
            Assert.AreEqual(1, player.Deaths);

            yield return WaitUntil(() => player.Health.IsAlive, 10f);
            Assert.IsTrue(player.Health.IsAlive, "player respawned");
            Assert.IsFalse(player.GetComponent<Rigidbody>().isKinematic);
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static IEnumerator LoadArena()
        {
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return new WaitForSeconds(0.3f);
        }

        private static Combatant Player() =>
            Object.FindAnyObjectByType<PlayerController>().GetComponent<Combatant>();

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeoutSeconds)
        {
            float deadline = Time.time + timeoutSeconds;
            while (!condition() && Time.time < deadline) yield return null;
        }
    }
}
