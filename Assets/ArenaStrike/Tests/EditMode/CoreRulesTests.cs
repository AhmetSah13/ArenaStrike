using ArenaStrike.Bots;
using ArenaStrike.Combat;
using ArenaStrike.Match;
using ArenaStrike.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace ArenaStrike.Tests
{
    public class CoreRulesTests
    {
        private WeaponData data;
        private GameObject target;

        [SetUp]
        public void SetUp()
        {
            data = ScriptableObject.CreateInstance<WeaponData>();
            data.magazineSize = 2;
            data.reserveAmmo = 3;
            data.secondsBetweenShots = 0.5f;
            data.reloadSeconds = 1f;
            target = new GameObject("Target");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(data);
            Object.DestroyImmediate(target);
        }

        [Test]
        public void Weapon_RespectsFireRateAndEmptyMagazine()
        {
            var weapon = new WeaponState(data);

            Assert.IsTrue(weapon.TryFire(0f));
            Assert.IsFalse(weapon.TryFire(0.1f), "cooldown");
            Assert.IsTrue(weapon.TryFire(0.5f));
            Assert.IsFalse(weapon.TryFire(2f), "empty");
        }

        [Test]
        public void Weapon_ReloadMovesReserveIntoMagazineAfterDelay()
        {
            var weapon = new WeaponState(data);
            weapon.TryFire(0f);
            weapon.TryFire(1f);

            Assert.IsTrue(weapon.TryStartReload(1f));
            Assert.IsFalse(weapon.TryFire(1.5f), "still reloading");
            weapon.Tick(2f);

            Assert.AreEqual(2, weapon.Ammo);
            Assert.AreEqual(1, weapon.Reserve);
        }

        [Test]
        public void Weapon_PartialReloadUsesWhatIsLeft()
        {
            data.reserveAmmo = 1;
            var weapon = new WeaponState(data);
            weapon.TryFire(0f);
            weapon.TryFire(1f);
            weapon.TryStartReload(1f);
            weapon.Tick(2f);

            Assert.AreEqual(1, weapon.Ammo);
            Assert.AreEqual(0, weapon.Reserve);
            Assert.IsFalse(weapon.TryStartReload(3f), "nothing left");
        }

        [Test]
        public void Weapon_LeniencyForgivesJitterWithoutRaisingTheFireRate()
        {
            data.magazineSize = 10;
            var weapon = new WeaponState(data);

            Assert.IsTrue(weapon.TryFire(0f, 0.05f));
            Assert.IsTrue(weapon.TryFire(0.46f, 0.05f), "arrived slightly early");
            Assert.IsFalse(weapon.TryFire(0.91f, 0.05f), "early arrivals do not accumulate");
            Assert.IsTrue(weapon.TryFire(1f, 0.05f));
        }

        [TestCase(3, 1, 2, 0, MatchOutcome.Victory)]
        [TestCase(1, 0, 2, 5, MatchOutcome.Defeat)]
        [TestCase(2, 1, 2, 3, MatchOutcome.Victory)]
        [TestCase(2, 2, 2, 2, MatchOutcome.Draw)]
        public void MatchResult_ComparesKillsThenDeaths(int kills, int deaths, int otherKills, int otherDeaths,
            MatchOutcome expected) =>
            Assert.AreEqual(expected, MatchResult.For(kills, deaths, otherKills, otherDeaths));

        [Test]
        public void Health_IgnoresFriendlyFireAndDiesOnce()
        {
            var health = target.AddComponent<Health>();
            health.Configure(50f, 1);
            int deaths = 0;
            health.Died += _ => deaths++;

            Assert.IsFalse(health.TakeDamage(new DamageInfo(10f, null, 1)), "same team");
            Assert.IsTrue(health.TakeDamage(new DamageInfo(80f, null, 0)));
            Assert.IsFalse(health.TakeDamage(new DamageInfo(10f, null, 0)), "already dead");

            Assert.AreEqual(0f, health.Current);
            Assert.AreEqual(1, deaths);
            health.Revive();
            Assert.AreEqual(50f, health.Current);
        }

        [TestCase(BotState.Patrol, true, true, 10f, false, BotState.Attack)]
        [TestCase(BotState.Patrol, true, true, 25f, false, BotState.Chase)]
        [TestCase(BotState.Attack, true, false, 10f, false, BotState.Chase)]
        [TestCase(BotState.Chase, true, false, 10f, true, BotState.Patrol)]
        [TestCase(BotState.Patrol, true, false, 10f, false, BotState.Patrol)]
        [TestCase(BotState.Attack, false, true, 10f, false, BotState.Patrol)]
        public void BotBrain_Transitions(BotState current, bool alive, bool visible, float distance,
            bool arrived, BotState expected)
        {
            var perception = new BotPerception
            {
                TargetAlive = alive,
                CanSeeTarget = visible,
                Distance = distance,
                ReachedLastKnownPosition = arrived
            };

            Assert.AreEqual(expected, BotBrain.Next(current, perception, 30f, 18f));
        }

        [Test]
        public void SpawnSelector_PicksPointFarthestFromNearestThreat()
        {
            var spawns = new[] { Vector3.zero, new Vector3(10, 0, 0), new Vector3(20, 0, 0) };
            var threats = new[] { new Vector3(1, 0, 0), new Vector3(19, 0, 0) };

            Assert.AreEqual(1, SpawnSelector.Farthest(spawns, threats));
        }
    }
}
