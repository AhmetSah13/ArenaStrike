using System.Collections;
using System.Linq;
using ArenaStrike.Bots;
using ArenaStrike.Effects;
using ArenaStrike.Match;
using ArenaStrike.Net;
using ArenaStrike.Player;
using ArenaStrike.Weapons;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArenaStrike.Tests
{
    /// <summary>Drives the real arena scene, hosted, with simulated devices.</summary>
    public class ArenaGameplayTests : InputTestFixture
    {
        private static readonly Vector3 OpenSpot = new(0f, 0f, -16f);

        private Keyboard keyboard;
        private Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator StopSession()
        {
            Time.timeScale = 1f;
            NetworkManager network = NetworkManager.Singleton;
            if (network == null) yield break;

            // Removed first so that stopping the host does not reload the scene under the next test.
            Object.Destroy(Object.FindAnyObjectByType<NetworkSession>());
            yield return null;
            network.Shutdown();
            while (network.ShutdownInProgress) yield return null;
            Object.Destroy(network.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Player_MovesAndJumpsFromKeyboard()
        {
            yield return HostArena();
            yield return PlacePlayer(OpenSpot);
            Transform player = PlayerController.Local.transform;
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
        public IEnumerator Player_ShootsBotToDeath_ScoresReloadsAndBotRespawns()
        {
            yield return HostArena();
            yield return PlacePlayer(OpenSpot);
            Combatant player = Me();
            var weapons = player.GetComponent<WeaponHolder>();
            Combatant victim = PutBotInFront(player);
            yield return new WaitForFixedUpdate();

            Press(mouse.leftButton);
            yield return WaitUntil(() => !victim.Health.IsAlive, 3f);
            Release(mouse.leftButton);

            Assert.IsFalse(victim.Health.IsAlive, "bot died");
            Assert.AreEqual(1, player.Kills);
            Assert.AreEqual(1, victim.Deaths);
            int shots = weapons.Data.magazineSize - weapons.Ammo;
            Assert.Greater(shots, 0, "ammo consumed");
            Assert.Greater(EffectsPool.Instance.CreatedImpacts, 0, "impact effects played");
            Assert.Less(EffectsPool.Instance.CreatedImpacts, shots, "impact effects are reused");

            Press(keyboard.rKey);
            yield return new WaitForSeconds(weapons.Data.reloadSeconds + 0.2f);
            Release(keyboard.rKey);
            Assert.AreEqual(weapons.Data.magazineSize, weapons.Ammo, "reloaded");

            yield return WaitUntil(() => victim.Health.IsAlive, 5f);
            Assert.AreEqual(victim.Health.Max, victim.Health.Current, "respawned with full health");
        }

        [UnityTest]
        public IEnumerator Bots_PatrolOnNavMesh_ThenKillVisiblePlayer_WhoRespawns()
        {
            yield return HostArena();
            Combatant player = Me();
            BotController[] bots = Object.FindObjectsByType<BotController>();
            Vector3[] starts = bots.Select(b => b.transform.position).ToArray();

            yield return new WaitForSeconds(1f);
            Assert.IsTrue(bots.All(b => b.GetComponent<NavMeshAgent>().isOnNavMesh));
            Assert.IsTrue(bots.Where((b, i) => Vector3.Distance(b.transform.position, starts[i]) > 0.5f).Any(),
                "bots moved");

            yield return PlacePlayer(OpenSpot);
            PutBotInFront(player);
            Time.timeScale = 4f;
            yield return WaitUntil(() => !player.Health.IsAlive, 60f);
            Assert.IsFalse(player.Health.IsAlive, "bots can kill the player");
            Assert.AreEqual(1, player.Deaths);

            yield return WaitUntil(() => player.Health.IsAlive, 10f);
            Assert.IsTrue(player.Health.IsAlive, "player respawned");
            Assert.IsFalse(player.GetComponent<Rigidbody>().isKinematic);
        }

        [UnityTest]
        public IEnumerator Server_RejectsShotsThatDoNotStartAtTheShooter()
        {
            yield return HostArena();
            yield return PlacePlayer(OpenSpot);
            var weapons = Me().GetComponent<WeaponHolder>();
            Vector3 eye = Me().transform.position + Vector3.up * 1.6f;
            int full = weapons.Ammo;

            weapons.RequestFire(eye + Vector3.right * 10f, Vector3.forward);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(full, weapons.Ammo, "spoofed origin ignored");

            weapons.RequestFire(eye, Vector3.forward);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(full - 1, weapons.Ammo, "legitimate shot accepted");
        }

        [UnityTest]
        public IEnumerator Match_EndsOnTime_BlocksFire_AndRematchResets()
        {
            yield return HostArena();
            MatchManager match = MatchManager.Instance;
            Combatant player = Me();
            var weapons = player.GetComponent<WeaponHolder>();
            player.AddKill();

            match.StartMatch(0.5f);
            player.AddKill();
            yield return WaitUntil(() => match.IsFinished, 3f);
            yield return null;

            Assert.IsTrue(match.IsFinished, "clock ran out");
            Assert.IsFalse(weapons.TryFire(player.transform.position + Vector3.up * 1.6f, Vector3.forward));
            Assert.IsTrue(PlayerController.Local.CursorReleased, "result screen has the cursor");

            match.StartMatch();
            Assert.IsFalse(match.IsFinished);
            Assert.AreEqual(0, player.Kills);
            Assert.Greater(match.SecondsLeft, 100f);
        }

        private static IEnumerator HostArena()
        {
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<NetworkSession>().Host(), "host started");
            yield return WaitUntil(() => PlayerController.Local != null, 5f);
            yield return new WaitForSeconds(0.3f);
        }

        private static IEnumerator PlacePlayer(Vector3 position)
        {
            PlayerController.Local.Respawn(position, Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
        }

        private static Combatant PutBotInFront(Combatant player)
        {
            BotController bot = Object.FindAnyObjectByType<BotController>();
            var agent = bot.GetComponent<NavMeshAgent>();
            agent.speed = 0f;
            agent.Warp(player.transform.position + Vector3.forward * 6f);
            return bot.GetComponent<Combatant>();
        }

        private static Combatant Me() => PlayerController.Local.GetComponent<Combatant>();

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeoutSeconds)
        {
            float deadline = Time.time + timeoutSeconds;
            while (!condition() && Time.time < deadline) yield return null;
        }
    }
}
