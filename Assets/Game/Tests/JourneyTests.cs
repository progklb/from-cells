using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LongMemory.Tests
{
    public class SizeLadderTests
    {
        static List<SizeClass> Sizes() => new List<SizeClass>
        {
            new SizeClass { Title = "Small", Size = 1f, GeneRoom = 4 },
            new SizeClass { Title = "Large", Size = 3f, GeneRoom = 8, GrowCost = new NutrientBag(5, 2) },
        };

        [Test]
        public void GrowingCostsNutrientsAndGivesRoomForGenes()
        {
            var ladder = new SizeLadder(Sizes());
            var held = new NutrientBag(6, 3);
            Assert.IsTrue(ladder.Grow(ref held));
            Assert.AreEqual(3f, ladder.Size);
            Assert.AreEqual(8, ladder.Current.GeneRoom);
            Assert.AreEqual(new NutrientBag(1, 1), held);
        }

        [Test]
        public void YouCannotGrowWithoutEveryNutrientItAsksFor()
        {
            var ladder = new SizeLadder(Sizes());
            var held = new NutrientBag(50, 1);
            Assert.IsFalse(ladder.Grow(ref held));
            Assert.AreEqual(0, ladder.Index);
            Assert.AreEqual(new NutrientBag(50, 1), held);
        }

        [Test]
        public void ReadinessCountsOnlyWhatTheCostAsksFor()
        {
            var ladder = new SizeLadder(Sizes());
            Assert.AreEqual(5f / 7f, ladder.Readiness(new NutrientBag(50)), 0.001f);
            Assert.AreEqual(1f, ladder.Readiness(new NutrientBag(5, 2)), 0.001f);
        }

        [Test]
        public void TheLargestSizeGrowsNoFurther()
        {
            var ladder = new SizeLadder(Sizes());
            ladder.Set(1);
            var held = new NutrientBag(99, 99, 99, 99);
            Assert.IsTrue(ladder.IsFinal);
            Assert.IsFalse(ladder.Grow(ref held));
            Assert.AreEqual(1, ladder.Index);
        }

        [Test]
        public void TheDefaultSizesGetBiggerAndRoomier()
        {
            var sizes = JourneySettings.Instance.Sizes;
            Assert.Greater(sizes.Count, 1);
            for (int i = 1; i < sizes.Count; i++)
            {
                Assert.Greater(sizes[i].Size, sizes[i - 1].Size);
                Assert.GreaterOrEqual(sizes[i].GeneRoom, sizes[i - 1].GeneRoom);
                Assert.Greater(sizes[i].GrowCost.Total, 0, "growing is never free");
            }
        }
    }

    public class TideKitTests
    {
        static readonly SizeClass Big = new SizeClass { Size = 5f, CanLeaveWater = true, Jointed = true };
        static readonly SizeClass Small = new SizeClass { Size = 1f };

        static Genome With(params PartGene[] parts)
        {
            var g = new Genome();
            g.Parts.AddRange(parts);
            return g;
        }

        static TideKit Kit(Genome g, SizeClass size) => TideKit.Of(g, g.ComputeTraits(), size, 4);

        [Test]
        public void ABodyNeedsEnoughLegsAndEnoughSizeToWalk()
        {
            var legs = With(new PartGene(PartKind.Cilia, 0.4f), new PartGene(PartKind.Cilia, 0.6f));
            Assert.AreEqual(4, Kit(legs, Big).Legs, "mirrored rows count twice");
            Assert.IsTrue(Kit(legs, Big).CanWalk);
            Assert.IsFalse(Kit(legs, Small).CanWalk, "too small to stand");
            Assert.IsFalse(Kit(With(new PartGene(PartKind.Cilia, 0.4f)), Big).CanWalk, "one pair is not enough");
        }

        [Test]
        public void EachVerbComesFromAGene()
        {
            var plain = Kit(With(new PartGene(PartKind.Filter, 0f)), Small);
            Assert.IsFalse(plain.CanDash);
            Assert.IsFalse(plain.CanSnap);
            Assert.IsTrue(plain.EatsMotes);
            Assert.IsFalse(plain.EatsCreatures);

            var armed = Kit(With(new PartGene(PartKind.Jaw, 0f), new PartGene(PartKind.Jet, 1f)), Small);
            Assert.IsTrue(armed.CanDash);
            Assert.IsTrue(armed.CanSnap);
            Assert.IsTrue(armed.EatsCreatures);
            Assert.IsFalse(armed.EatsMotes);
        }

        [Test]
        public void TheShoreSaysWhatIsMissing()
        {
            var kit = Kit(With(new PartGene(PartKind.Cilia, 0.4f)), Big);
            StringAssert.Contains("2", kit.WhyNotAshore(Big, 4));
            Assert.IsNotNull(Kit(With(), Small).WhyNotAshore(Small, 4));
        }
    }

    public class TideDiscoveryTests
    {
        static Lineage Fresh() => new Lineage();

        [Test]
        public void PainTeachesJetsAndRepeatedPainTeachesSpines()
        {
            var lineage = Fresh();
            var d = new TideDiscovery(lineage, new System.Random(1));
            d.Bitten(0.9f);
            Assert.IsTrue(lineage.Knows(PartKind.Jet));
            Assert.IsFalse(lineage.Knows(PartKind.Spike));
            for (int i = 1; i < JourneySettings.Instance.BitesToLearnSpines; i++) d.Bitten(0.9f);
            Assert.IsTrue(lineage.Knows(PartKind.Spike));
        }

        [Test]
        public void WhatYouEatTeachesYou()
        {
            var lineage = Fresh();
            var d = new TideDiscovery(lineage, new System.Random(1));
            d.Ate(Nutrient.Lumen);
            Assert.IsTrue(lineage.Knows(PartKind.Eyespot));
            for (int i = 0; i < JourneySettings.Instance.GritToLearnShell; i++) d.Ate(Nutrient.Mineral);
            Assert.IsTrue(lineage.Knows(PartKind.Shell));
        }

        [Test]
        public void WatchingAHunterFeedTeachesJaws()
        {
            var lineage = Fresh();
            new TideDiscovery(lineage, new System.Random(1)).Witnessed();
            Assert.IsTrue(lineage.Knows(PartKind.Jaw));
        }
    }

    public class LabRoomTests
    {
        [Test]
        public void GrowingMidEditGivesTheLabMoreRoom()
        {
            var session = new GameSession(3);
            session.Nutrients = new NutrientBag(99, 99, 99, 99);
            session.Lineage.LearnEverything();
            var lab = new EvolutionLab(session, new NutrientPricing(session), session.Player.Parts.Count, session.Lineage.Knows);
            Assert.IsFalse(lab.TryAdd(new PartGene(PartKind.Spike, 0.5f)), "the body is full");
            lab.Resize(lab.Capacity + 2);
            Assert.IsTrue(lab.TryAdd(new PartGene(PartKind.Spike, 0.5f)));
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
