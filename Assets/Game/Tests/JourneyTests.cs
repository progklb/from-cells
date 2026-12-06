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
        public void SittingStillFindsNothing()
        {
            var d = new TideDiscovery(Fresh(), new System.Random(1));
            for (int i = 0; i < 1000; i++) d.Travel(new Vector3(0.01f * (i % 3), 0f, 0f), 1f);
            Assert.AreEqual(0f, d.Explored);
            Assert.IsFalse(d.HuskDue);
        }

        [Test]
        public void CrossingNewWaterTurnsUpHusksButGoingBackAndForthDoesNot()
        {
            var t = JourneySettings.Instance;
            var d = new TideDiscovery(Fresh(), new System.Random(1));
            float step = t.NewGround * 0.5f;
            for (float x = 0f; x < t.HuskEvery * 2f; x += step) d.Travel(new Vector3(x, 0f, 0f), 1f);
            Assert.IsTrue(d.HuskDue, "a long swim through new water");

            var e = new TideDiscovery(Fresh(), new System.Random(1));
            for (int lap = 0; lap < 50; lap++)
            for (float x = 0f; x < t.NewGround * 3f; x += step) e.Travel(new Vector3(x, 0f, 0f), 1f);
            Assert.IsFalse(e.HuskDue, "laps of the same water");
        }

        [Test]
        public void HusksHoldGenesInOrderAndNeverTheSameTwice()
        {
            var lineage = Fresh();
            var d = new TideDiscovery(lineage, new System.Random(1));
            var order = JourneySettings.Instance.HuskGenes;
            var first = d.NextHusk();
            var second = d.NextHusk();
            Assert.AreEqual(order[0], first);
            Assert.AreNotEqual(first, second, "a gene already lying in the water isn't offered again");
            Assert.IsFalse(lineage.Knows(first.Value), "nothing is learned until it is taken");
            Assert.IsTrue(d.Collect(first.Value));
            Assert.IsTrue(lineage.Knows(first.Value));
            Assert.IsFalse(d.Collect(first.Value), "taking a known gene teaches nothing");
        }

        [Test]
        public void KilledCreaturesLeaveGenesTheyCarried()
        {
            var lineage = Fresh();
            var d = new TideDiscovery(lineage, new System.Random(1));
            var carrier = new Genome { Parts = { new PartGene(PartKind.Spike, 0.5f) } };
            Assert.AreEqual(PartKind.Spike, d.DropFrom(carrier, 1f, false));
            Assert.IsNull(d.DropFrom(carrier, 1f, false), "the spine is already lying in the water");
            Assert.IsNull(d.DropFrom(carrier, 0f, true), "no chance, no drop");
            Assert.IsNotNull(d.DropFrom(carrier, 1f, true), "a hunter leaves some other gene");
        }

        [Test]
        public void AGeneLeftBehindCanTurnUpAgain()
        {
            var d = new TideDiscovery(Fresh(), new System.Random(1));
            var first = d.NextHusk().Value;
            d.Release(first);
            Assert.AreEqual(first, d.NextHusk());
        }
    }

    public class HuntPatienceTests
    {
        [Test]
        public void AHunterGivesUpAfterItsLunges()
        {
            var p = new HuntPatience(new System.Random(4));
            var t = JourneySettings.Instance;
            Assert.That(p.Lunges, Is.InRange(t.Patience.x, t.Patience.y));
            for (int i = 1; i < p.Lunges; i++) Assert.IsFalse(p.Lunged());
            Assert.IsTrue(p.Lunged());
            Assert.IsTrue(p.Resting);
            p.Tick(t.GiveUpTime + 0.1f, false, false);
            Assert.IsFalse(p.Resting, "it comes back, rested");
        }

        [Test]
        public void AChaseRunsOutEvenWithoutALunge()
        {
            var p = new HuntPatience(new System.Random(4));
            float chased = 0f;
            while (!p.Tick(0.1f, true, false) && chased < 100f) chased += 0.1f;
            Assert.LessOrEqual(chased, JourneySettings.Instance.ChaseTime.y + 0.2f);
        }

        [Test]
        public void TheShallowsWearOutAHunterQuickly()
        {
            var p = new HuntPatience(new System.Random(4));
            float waited = 0f;
            while (!p.Tick(0.1f, true, true)) waited += 0.1f;
            Assert.Less(waited, JourneySettings.Instance.ChaseTime.x);
        }
    }

    public class FieldEntryTests
    {
        static SizeClass Cell => new SizeClass { Title = "Protocell", Likeness = "no bigger than a grain of sand" };
        static SizeClass Krill => new SizeClass { Title = "Krill", Jointed = true };

        [Test]
        public void TheEntrySaysHowItEatsMovesAndSees()
        {
            var g = new Genome { Parts = { new PartGene(PartKind.Filter, 0f), new PartGene(PartKind.Flagellum, 1f) } };
            string blind = FieldEntry.Describe(g, Cell, 4);
            StringAssert.Contains("protocell", blind);
            StringAssert.Contains("grain of sand", blind);
            StringAssert.Contains("fringed mouth", blind);
            StringAssert.Contains("no eyes", blind);
            g.Parts.Add(new PartGene(PartKind.Eyespot, 0.3f));
            StringAssert.Contains("eyespots", FieldEntry.Describe(g, Cell, 4));
        }

        [Test]
        public void TheSameGenesReadDifferentlyWhenJointed()
        {
            var g = new Genome { Parts = { new PartGene(PartKind.Jaw, 0f), new PartGene(PartKind.Cilia, 0.4f), new PartGene(PartKind.Cilia, 0.6f) } };
            string soft = FieldEntry.Describe(g, Cell, 4);
            string jointed = FieldEntry.Describe(g, Krill, 4);
            StringAssert.Contains("mandibles", soft);
            StringAssert.Contains("cilia", soft);
            StringAssert.Contains("claws", jointed);
            StringAssert.Contains("four legs", jointed);
        }
    }

    public class LabEditTests
    {
        [Test]
        public void FreeChangesStillCountAsEdits()
        {
            var session = new GameSession(3);
            var lab = new EvolutionLab(session, new NutrientPricing(session));
            Assert.IsFalse(lab.IsEdited);
            lab.Paint(Color.red, Color.blue);
            Assert.IsTrue(lab.IsEdited, "pigment costs nothing but is still a change");
            lab.Revert();
            Assert.IsFalse(lab.IsEdited);
            lab.Commit();
            Assert.IsFalse(lab.IsEdited);
        }
    }

    public class FilterReachTests
    {
        [Test]
        public void MoreFilterMouthsSweepAWiderPath()
        {
            var t = JourneySettings.Instance;
            var none = new TideKit(new Traits(), 0, false, 0);
            var one = new TideKit(new Traits(), 0, false, 1);
            var three = new TideKit(new Traits(), 0, false, 3);
            Assert.Less(none.MoteReach(t.FilterReach, t.FilterSweep), one.MoteReach(t.FilterReach, t.FilterSweep));
            Assert.Less(one.MoteReach(t.FilterReach, t.FilterSweep), three.MoteReach(t.FilterReach, t.FilterSweep));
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
        public void TheStartIsAShallowRefugeAndThePoolHasDeepWater()
        {
            var t = JourneySettings.Instance;
            var first = t.Sizes[0].Size;
            foreach (int seed in new[] { 1, 7, 99 })
            {
                var land = new TideLand(seed);
                Assert.IsTrue(land.IsWater(Vector3.zero));
                Assert.IsFalse(land.DeepEnough(Vector3.zero, first * 1.6f), "the smallest hunter of the first size can't reach the start");
                // Somewhere in the pool, the water is deep enough for the hunters of the third size.
                float deepest = 0f;
                for (float x = -300f; x <= 300f; x += 6f)
                for (float z = -300f; z <= 300f; z += 6f)
                    deepest = Mathf.Max(deepest, land.Depth(new Vector3(x, 0f, z)));
                Assert.Greater(deepest, t.Sizes[2].Size * 1.6f * t.Draught, $"seed {seed} has deep trenches");
            }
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
