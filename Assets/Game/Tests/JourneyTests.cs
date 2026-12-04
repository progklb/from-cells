using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LongMemory.Tests
{
    public class LifeCycleTests
    {
        readonly List<LifeForm> _made = new List<LifeForm>();

        LifeForm Form(float size, float need, Knack knacks = Knack.None)
        {
            var f = ScriptableObject.CreateInstance<LifeForm>();
            f.Size = size;
            f.GrowsTo = 2f;
            f.GrowthNeeded = need;
            f.Knacks = knacks;
            _made.Add(f);
            return f;
        }

        [TearDown]
        public void Clean()
        {
            foreach (var f in _made) Object.DestroyImmediate(f);
            _made.Clear();
        }

        [Test]
        public void FeedingRipensOnceAndStopsAtTheNeed()
        {
            var life = new LifeCycle(new[] { Form(1f, 10f), Form(3f, 10f) });
            int ripened = 0;
            life.Ripened += () => ripened++;
            life.Feed(6f);
            Assert.IsFalse(life.Ripe);
            life.Feed(6f);
            life.Feed(6f);
            Assert.IsTrue(life.Ripe);
            Assert.AreEqual(10f, life.Growth, 0.001f);
            Assert.AreEqual(1, ripened);
        }

        [Test]
        public void BodyGrowsWithinAFormAndJumpsAtTheChange()
        {
            var life = new LifeCycle(new[] { Form(1f, 10f), Form(3f, 10f) });
            Assert.AreEqual(1f, life.Size, 0.001f);
            life.Feed(5f);
            Assert.AreEqual(1.5f, life.Size, 0.001f);
            life.Feed(5f);
            life.Advance();
            Assert.AreEqual(3f, life.Size, 0.001f);
            Assert.AreEqual(0f, life.Growth);
        }

        [Test]
        public void LaterFormsKeepEarlierKnacks()
        {
            var life = new LifeCycle(new[] { Form(1f, 1f, Knack.Bask), Form(2f, 1f, Knack.Dash) });
            life.Advance();
            Assert.IsTrue(life.Has(Knack.Bask));
            Assert.IsTrue(life.Has(Knack.Dash));
            Assert.IsFalse(life.Has(Knack.Snap));
        }

        [Test]
        public void TheLastFormNeverRipens()
        {
            var life = new LifeCycle(new[] { Form(1f, 1f), Form(2f, 1f) });
            life.Advance();
            life.Feed(100f);
            Assert.IsTrue(life.IsFinal);
            Assert.IsFalse(life.Ripe);
            life.Advance();
            Assert.AreEqual(1, life.Index);
        }

        [Test]
        public void BeingTornApartCostsAShareOfGrowth()
        {
            var life = new LifeCycle(new[] { Form(1f, 10f), Form(2f, 10f) });
            life.Feed(8f);
            life.Lose(0.3f);
            Assert.AreEqual(5f, life.Growth, 0.001f);
            life.Lose(1f);
            Assert.AreEqual(0f, life.Growth);
        }
    }

    public class SizeRulesTests
    {
        [Test]
        public void SmallerThingsAreFoodAndBiggerThingsAreDanger()
        {
            var t = JourneySettings.Instance;
            Assert.IsTrue(SizeRules.CanEat(1f, t.EatRatio * 0.99f));
            Assert.IsFalse(SizeRules.CanEat(1f, t.EatRatio * 1.01f));
            Assert.IsTrue(SizeRules.Threatens(t.ThreatRatio, 1f));
            Assert.IsFalse(SizeRules.Threatens(1f, 1f));
        }

        [Test]
        public void ClawsReachPastTheMouth()
        {
            var t = JourneySettings.Instance;
            Assert.Greater(t.SnapRatio, t.EatRatio);
            Assert.IsTrue(SizeRules.CanSnap(1f, t.SnapRatio * 0.99f));
            Assert.IsFalse(SizeRules.CanEat(1f, t.SnapRatio * 0.99f));
        }

        [Test]
        public void BiggerMealsAreWorthMore()
        {
            Assert.Greater(SizeRules.Meal(1f, 0.6f), SizeRules.Meal(1f, 0.2f));
        }
    }

    public class TideLandTests
    {
        [Test]
        public void TheJourneyStartsInWaterAndEndsOnDryLand()
        {
            var land = new TideLand(1234);
            Assert.IsTrue(land.IsWater(Vector3.zero));
            Assert.Greater(land.Height(land.Goal), 0f);
            Assert.IsFalse(land.IsWater(land.Goal));
            Assert.Greater(land.Inland(land.Goal), 0f);
        }

        [Test]
        public void PuddlesHoldWaterAboveTheSea()
        {
            var land = new TideLand(99);
            Assert.Greater(land.Puddles.Count, 0);
            foreach (var p in land.Puddles)
            {
                var centre = new Vector3(p.Centre.x, 0f, p.Centre.y);
                Assert.IsTrue(land.IsWater(centre), "a puddle's middle is under water");
                Assert.AreEqual(p.Level - p.Depth, land.Height(centre), 0.6f, "a puddle is a shallow bowl, not a pit down to the sea");
            }
        }

        [Test]
        public void TheOpenSeaIsDeeperThanThePool()
        {
            var land = new TideLand(7);
            float r = JourneySettings.Instance.PoolRadius * 1.5f;
            var seaward = TideLand.FromAxes(-r, 0f);
            Assert.Less(land.Height(seaward), land.Height(Vector3.zero) - 5f);
        }

        [Test]
        public void TheSameSeedMakesTheSameGround()
        {
            var a = new TideLand(5);
            var b = new TideLand(5);
            var p = new Vector3(37f, 0f, -12f);
            Assert.AreEqual(a.Height(p), b.Height(p));
        }
    }
}
