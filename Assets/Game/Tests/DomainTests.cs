using NUnit.Framework;

namespace LongMemory.Tests
{
    public class GenomeTests
    {
        [Test]
        public void MirroredPartsCountTwiceInTraits()
        {
            var g = new Genome();
            g.Parts.Add(new PartGene(PartKind.Spike, 0.5f));
            Assert.AreEqual(2, g.Count(PartKind.Spike));
            Assert.AreEqual(14f, g.ComputeTraits().Thorns, 0.001f);
        }

        [Test]
        public void MouthsDecideDiet()
        {
            var g = new Genome();
            g.Parts.Add(new PartGene(PartKind.Filter, 0f));
            Assert.IsTrue(g.ComputeTraits().EatsPlants);
            Assert.IsFalse(g.ComputeTraits().EatsMeat);
        }

        [Test]
        public void CloneDoesNotShareMutableState()
        {
            var a = GenomeFactory.CreatePlayerStart();
            var b = a.Clone();
            b.Parts.Clear();
            b.Girth[0] = 9f;
            Assert.AreEqual(2, a.Parts.Count);
            Assert.AreNotEqual(9f, a.Girth[0]);
        }

        [Test]
        public void HunterMetamorphosisStretchesBodyAndAddsJaw()
        {
            var g = GenomeFactory.CreatePlayerStart();
            float before = g.Length;
            Metamorphosis.Apply(g, Instinct.Hunter);
            Assert.IsTrue(g.Has(PartKind.Jaw));
            Assert.Greater(g.Length, before);
        }

        [Test]
        public void HeavyPartsNeverFreezeTheOrganism()
        {
            var g = new Genome();
            for (int i = 0; i < 30; i++) g.Parts.Add(new PartGene(PartKind.Shell, 0.5f));
            var t = g.ComputeTraits();
            Assert.GreaterOrEqual(t.Speed, 0.5f);
            Assert.LessOrEqual(t.Armor, 0.7f);
        }
    }

    public class LineageTests
    {
        [Test]
        public void InstinctFollowsBehaviour()
        {
            var l = new Lineage();
            Assert.AreEqual(Instinct.Undecided, l.Instinct);
            l.Kills = 10;
            Assert.AreEqual(Instinct.Hunter, l.Instinct);
            l.Friendships = 5;
            Assert.AreEqual(Instinct.Diplomat, l.Instinct);
        }
    }

    public class MemoryTests
    {
        static (SpeciesRegistry reg, Chronicle log) Make()
        {
            var log = new Chronicle();
            var reg = new SpeciesRegistry(log);
            reg.Seed(new System.Random(1));
            return (reg, log);
        }

        [Test]
        public void KillingBuildsGrudgeAndIsRemembered()
        {
            var (reg, log) = Make();
            var s = reg.All[0];
            for (int i = 0; i < 4; i++) reg.RecordKill(s);
            Assert.AreEqual(Attitude.Grudge, s.Attitude);
            Assert.IsNotEmpty(log.Entries);
        }

        [Test]
        public void SpeciesCanGoExtinct()
        {
            var (reg, _) = Make();
            var s = reg.All[0];
            for (int i = 0; i < 40; i++) reg.RecordKill(s);
            Assert.IsTrue(s.Extinct);
            CollectionAssert.DoesNotContain(reg.Living, s);
        }

        [Test]
        public void HuntedSpeciesEvolveDefences()
        {
            var (reg, _) = Make();
            var s = reg.All[0];
            for (int i = 0; i < 3; i++) reg.RecordKill(s);
            reg.EvolveAll(new System.Random(2), Mood.Mild);
            Assert.IsTrue(s.Genome.Has(PartKind.Spike));
            Assert.IsTrue(s.Genome.Has(PartKind.Shell));
        }

        [Test]
        public void EvolutionStaysWithinPartCap()
        {
            var (reg, _) = Make();
            var rng = new System.Random(3);
            for (int i = 0; i < 40; i++) reg.EvolveAll(rng, Mood.Frost);
            foreach (var s in reg.All) Assert.LessOrEqual(s.Genome.Parts.Count, Genome.MaxParts);
        }
    }

    public class ClimateTests
    {
        [Test]
        public void MoodShiftsAndNeverRepeats()
        {
            var c = new PlanetClimate(new System.Random(5));
            var last = c.Current;
            int shifts = 0;
            c.Shifted += m => { Assert.AreNotEqual(last, m); last = m; shifts++; };
            for (int i = 0; i < 2000; i++) c.Tick(1f);
            Assert.Greater(shifts, 10);
        }

        [Test]
        public void StrainShortensMoods()
        {
            var c = new PlanetClimate(new System.Random(5));
            float relaxed = c.MoodLength;
            c.AddStrain(1f);
            Assert.Less(c.MoodLength, relaxed);
        }

        [Test]
        public void WeightsAlwaysSumToOne()
        {
            var c = new PlanetClimate(new System.Random(5));
            c.ShiftTo(Mood.Frost);
            c.Tick(1f);
            float sum = c.Weight(Mood.Mild) + c.Weight(Mood.Bloom) + c.Weight(Mood.Frost) + c.Weight(Mood.Scorch);
            Assert.AreEqual(1f, sum, 0.001f);
        }
    }
}

namespace LongMemory.Tests
{
    public class LabTests
    {
        [NUnit.Framework.Test]
        public void AddingSpendsAndRemovingRefundsHalf()
        {
            var s = new GameSession(1) { Biomass = 30 };
            var lab = new EvolutionLab(s);
            NUnit.Framework.Assert.IsTrue(lab.TryAdd(new PartGene(PartKind.Jaw, 0f)));
            NUnit.Framework.Assert.AreEqual(30, s.Biomass, "nothing is paid before commit");
            lab.Commit();
            NUnit.Framework.Assert.AreEqual(10, s.Biomass);
            lab.RemoveAt(s.Player.Parts.Count - 1);
            lab.Commit();
            NUnit.Framework.Assert.AreEqual(20, s.Biomass);
        }

        [NUnit.Framework.Test]
        public void TryingAndTakingBackChangesIsFree()
        {
            var s = new GameSession(1) { Biomass = 30 };
            var lab = new EvolutionLab(s);
            lab.Stretch(EvolutionLab.LengthStep);
            lab.Stretch(EvolutionLab.LengthStep);
            lab.Stretch(-EvolutionLab.LengthStep);
            lab.Fatten(EvolutionLab.GirthStep);
            lab.Fatten(-EvolutionLab.GirthStep);
            lab.TryAdd(new PartGene(PartKind.Jaw, 0f));
            lab.RemoveAt(s.Player.Parts.Count - 1);
            NUnit.Framework.Assert.AreEqual(1, lab.Bill.ReshapeSteps, "only the net step of length is owed");
            lab.Commit();
            NUnit.Framework.Assert.AreEqual(30 - BiomassPricing.ReshapeCost, s.Biomass);
        }

        [NUnit.Framework.Test]
        public void RevertRestoresTheBodyAndCostsNothing()
        {
            var s = new GameSession(1) { Biomass = 30 };
            float length = s.Player.Length;
            int parts = s.Player.Parts.Count;
            var lab = new EvolutionLab(s);
            lab.Stretch(EvolutionLab.LengthStep);
            lab.TryAdd(new PartGene(PartKind.Jaw, 0f));
            lab.Revert();
            lab.Commit();
            NUnit.Framework.Assert.AreEqual(length, s.Player.Length);
            NUnit.Framework.Assert.AreEqual(parts, s.Player.Parts.Count);
            NUnit.Framework.Assert.AreEqual(30, s.Biomass);
        }

        [NUnit.Framework.Test]
        public void PendingChangesCountAgainstWhatCanBeAfforded()
        {
            var s = new GameSession(1) { Biomass = 25 };
            var lab = new EvolutionLab(s);
            NUnit.Framework.Assert.IsTrue(lab.TryAdd(new PartGene(PartKind.Jaw, 0f)));
            NUnit.Framework.Assert.IsFalse(lab.TryAdd(new PartGene(PartKind.Jaw, 0f)), "the first jaw is already spoken for");
        }

        [NUnit.Framework.Test]
        public void CannotOverspendOrExceedGeneCap()
        {
            var s = new GameSession(1) { Biomass = 5 };
            var lab = new EvolutionLab(s);
            NUnit.Framework.Assert.IsFalse(lab.TryAdd(new PartGene(PartKind.Jaw, 0f)));
            s.Biomass = 9999;
            while (lab.TryAdd(new PartGene(PartKind.Spike, 0.5f))) { }
            NUnit.Framework.Assert.AreEqual(Genome.MaxParts, s.Player.Parts.Count);
        }

        [NUnit.Framework.Test]
        public void TurnOfTheAgeRecordsFormAndAlwaysLeavesAMouth()
        {
            var s = new GameSession(1);
            s.Player.Parts.Clear();
            s.TurnOfTheAge();
            NUnit.Framework.Assert.AreEqual(1, s.Lineage.Forms.Count);
            NUnit.Framework.Assert.IsTrue(s.Player.Has(PartKind.Filter) || s.Player.Has(PartKind.Jaw));
        }

        [NUnit.Framework.Test]
        public void TheLandKnowsOnlyWhatWasFoundCarriedOrNeededToWalk()
        {
            var s = new GameSession(1);
            s.Lineage.Discover(PartKind.Eyespot);
            s.TurnOfTheAge();
            NUnit.Framework.Assert.IsTrue(s.Lineage.Knows(PartKind.Eyespot));
            NUnit.Framework.Assert.IsTrue(s.Lineage.Knows(PartKind.Cilia), "legs are never a secret on land");
            foreach (var gene in s.Player.Parts)
                NUnit.Framework.Assert.IsTrue(s.Lineage.Knows(gene.Kind), $"the body carries an unknown {gene.Kind}");
            NUnit.Framework.Assert.IsFalse(s.Lineage.KnowsEverything);
        }
    }

    public class SpineTests
    {
        static CellSpine Long()
        {
            var s = new CellSpine();
            s.Fit(1.8f, 2.2f);
            s.Tick(0.016f, 0f, 0f);
            return s;
        }

        [NUnit.Framework.Test]
        public void TurningLeftCurlsTheBodyIntoTheTurn()
        {
            var s = Long();
            for (int i = 0; i < 10; i++) s.Tick(0.016f, (i + 1) * 4f, 0f);
            // Both ends sit on the inside (left, +y) of the middle, along the curve the head swam.
            NUnit.Framework.Assert.Greater(s.Map(new UnityEngine.Vector2(1.8f, 0f)).y, s.Map(UnityEngine.Vector2.zero).y);
            NUnit.Framework.Assert.Greater(s.Map(new UnityEngine.Vector2(-1.8f, 0f)).y, s.Map(UnityEngine.Vector2.zero).y);
        }

        [NUnit.Framework.Test]
        public void AKnockBendsTheBodyWhereItLandsAndItSpringsBack()
        {
            var s = Long();
            var head = new UnityEngine.Vector2(1.6f, 0f);
            float rest = s.Map(head).y;
            for (int i = 0; i < 5; i++) { s.Knock(head, new UnityEngine.Vector2(0f, -8f), 0.016f); s.Tick(0.016f, 0f, 0f); }
            NUnit.Framework.Assert.Less(s.Map(head).y, rest - 0.01f, "the head gives the way it was pushed");
            for (int i = 0; i < 300; i++) s.Tick(0.016f, 0f, 0f);
            NUnit.Framework.Assert.AreEqual(rest, s.Map(head).y, 0.01f);
        }

        [NUnit.Framework.Test]
        public void RoundCellsBarelyBend()
        {
            var round = new CellSpine();
            round.Fit(1f, 1f);
            var lng = Long();
            NUnit.Framework.Assert.Less(round.Flex, lng.Flex * 0.5f);
        }
    }

    public class StandingTests
    {
        [NUnit.Framework.Test]
        public void ChangesAreShownAsAShareOfTheWayToTheNextAttitude()
        {
            // Wary spans -0.25 to 0.25, so a kindness of 0.05 is a tenth of the way to friendly.
            NUnit.Framework.Assert.AreEqual(0.1f, Species.BandShare(0f, 0.05f), 1e-4f);
            NUnit.Framework.Assert.AreEqual(-0.1f, Species.BandShare(0f, -0.05f), 1e-4f);
            var s = new Species("Test", Niche.Grazer, new Genome(), 1) { Kinship = 0f };
            NUnit.Framework.Assert.AreEqual(0.5f, s.BandProgress, 1e-4f);
            NUnit.Framework.Assert.AreEqual(Attitude.Friendly, s.Next);
        }

        [NUnit.Framework.Test]
        public void KindnessAndKillsReportTheShift()
        {
            var session = new GameSession(1);
            var s = session.Species.All[0];
            float before = float.NaN;
            session.Species.Shifted += (sp, k) => before = k;
            float start = s.Kinship;
            session.Species.RecordKindness(s, 0.05f);
            NUnit.Framework.Assert.AreEqual(start, before, 1e-5f);
            session.Species.RecordKill(s);
            NUnit.Framework.Assert.AreEqual(start + 0.05f, before, 1e-5f);
        }
    }

    public class SignalTests
    {
        [NUnit.Framework.Test]
        public void GrudgesLengthenTheCallAndCharmShortensIt()
        {
            NUnit.Framework.Assert.Greater(SignalExchange.CallLength(Attitude.Vendetta, 0f), SignalExchange.CallLength(Attitude.Friendly, 0f));
            NUnit.Framework.Assert.Less(SignalExchange.CallLength(Attitude.Grudge, 1f), SignalExchange.CallLength(Attitude.Grudge, 0f));
            NUnit.Framework.Assert.GreaterOrEqual(SignalExchange.CallLength(Attitude.Wary, 10f), 3);
        }
    }

    public class TrustTests
    {
        [TestCase(-0.7f, 0f)]
        [TestCase(0f, 0.5f)]
        [TestCase(0.7f, 1f)]
        public void TrustIsFullExactlyWhereAllianceBegins(float kinship, float trust)
        {
            var s = new Species("Test", Niche.Grazer, new Genome(), 1) { Kinship = kinship };
            Assert.AreEqual(trust, s.Trust, 0.001f);
            if (trust >= 1f) Assert.AreEqual(Attitude.Allied, s.Attitude);
        }
    }

    public class WorldFieldTests
    {
        [Test]
        public void NoTerraceSharesAPlaneWithTheWater()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                var f = new WorldField(seed * 7919);
                for (int z = 0; z < WorldField.Cells; z++)
                for (int x = 0; x < WorldField.Cells; x++)
                {
                    float wx = (x + 0.5f) * WorldField.CellSize - WorldField.Half;
                    float wz = (z + 0.5f) * WorldField.CellSize - WorldField.Half;
                    Assert.Greater(UnityEngine.Mathf.Abs(f.Height(wx, wz) - f.WaterLevel), 0.1f, $"seed {seed}");
                }
            }
        }

        [NUnit.Framework.Test]
        public void ThereIsAlwaysALandingShore()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                var f = new WorldField(seed * 7919);
                var shore = f.FindShore();
                NUnit.Framework.Assert.IsFalse(f.IsWater(shore.x, shore.z), $"seed {seed}");
            }
        }
    }
}

namespace LongMemory.Tests
{
    public class NutrientTests
    {
        [Test]
        public void PoolPartsChargeTheirOwnNutrientsAndRefundHalf()
        {
            var s = new GameSession(1) { Nutrients = new NutrientBag(10, 0, 4) };
            s.Lineage.Discover(PartKind.Jaw);
            var lab = new EvolutionLab(s, new NutrientPricing(s), knows: s.Lineage.Knows);
            Assert.IsTrue(lab.TryAdd(new PartGene(PartKind.Jaw, 0f)));
            lab.Commit();
            Assert.AreEqual(new NutrientBag(5, 0, 2), s.Nutrients);
            lab.RemoveAt(s.Player.Parts.Count - 1);
            lab.Commit();
            Assert.AreEqual(new NutrientBag(7, 0, 3), s.Nutrients);
        }

        [Test]
        public void SugarAloneCannotBuildMineralParts()
        {
            var s = new GameSession(1) { Nutrients = new NutrientBag(99) };
            s.Lineage.LearnEverything();
            var lab = new EvolutionLab(s, new NutrientPricing(s), knows: s.Lineage.Knows);
            Assert.IsFalse(lab.TryAdd(new PartGene(PartKind.Shell, 0.5f)));
            Assert.IsTrue(lab.TryAdd(new PartGene(PartKind.Cilia, 0.5f)));
        }

        [Test]
        public void UndiscoveredPartsCannotBeBuilt()
        {
            var s = new GameSession(1) { Nutrients = new NutrientBag(50, 50, 50, 50) };
            var lab = new EvolutionLab(s, new NutrientPricing(s), knows: s.Lineage.Knows);
            Assert.IsFalse(lab.TryAdd(new PartGene(PartKind.Eyespot, 0.3f)));
            s.Lineage.Discover(PartKind.Eyespot);
            Assert.IsTrue(lab.TryAdd(new PartGene(PartKind.Eyespot, 0.3f)));
        }

        [Test]
        public void CapacityLimitsGenesBelowTheGlobalCap()
        {
            var s = new GameSession(1) { Nutrients = new NutrientBag(99) };
            var lab = new EvolutionLab(s, new NutrientPricing(s), capacity: 4, knows: s.Lineage.Knows);
            while (lab.TryAdd(new PartGene(PartKind.Flagellum, 1f))) { }
            Assert.AreEqual(4, s.Player.Parts.Count);
        }

        [Test]
        public void EveryPartHasAPoolPriceAndAClue()
        {
            foreach (var k in PartCatalog.All)
            {
                var info = PartCatalog.Info(k);
                Assert.Greater(info.PoolCost.Total, 0, k.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(info.Clue), k.ToString());
            }
        }

        [Test]
        public void LeftoverNutrientsBecomeBiomassOnLand()
        {
            var s = new GameSession(1) { Nutrients = new NutrientBag(6, 4) };
            s.TurnOfTheAge();
            Assert.AreEqual(5, s.Biomass);
            Assert.IsTrue(s.Nutrients.IsEmpty);
            Assert.IsFalse(s.Lineage.KnowsEverything);
        }
    }

    public class DiscoveryTests
    {
        [Test]
        public void ALineStartsKnowingOnlyItsInnateParts()
        {
            var l = new Lineage();
            Assert.IsTrue(l.Knows(PartKind.Filter));
            Assert.IsTrue(l.Knows(PartKind.Flagellum));
            Assert.IsFalse(l.Knows(PartKind.Jet));
            Assert.IsFalse(l.KnowsEverything);
        }

        [Test]
        public void DiscoveringTwiceRaisesOnce()
        {
            var l = new Lineage();
            int raised = 0;
            l.Discovered += _ => raised++;
            Assert.IsTrue(l.Discover(PartKind.Shell));
            Assert.IsFalse(l.Discover(PartKind.Shell));
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void RandomDiscoveryRunsOutCleanly()
        {
            var l = new Lineage();
            var rng = new System.Random(4);
            int found = 0;
            while (l.DiscoverAny(rng).HasValue) found++;
            Assert.AreEqual(PartCatalog.All.Length - PartCatalog.Innate.Length, found);
            Assert.IsTrue(l.KnowsEverything);
        }

        [Test]
        public void WildHuntersAlwaysHaveJets()
        {
            var g = GenomeFactory.CreateWild(new System.Random(3), Niche.Hunter, "Test");
            Assert.IsTrue(g.ComputeTraits().CanDash);
            Assert.IsFalse(GenomeFactory.CreatePlayerStart().ComputeTraits().CanDash);
        }
    }

    public class GrowthTests
    {
        [Test]
        public void GrowthCarriesOverIntoTheNextTier()
        {
            var g = new PoolGrowth();
            int grew = -1;
            g.Grew += i => grew = i;
            g.Add(PoolGrowth.Tiers[0].Need + 5);
            Assert.AreEqual(1, g.Index);
            Assert.AreEqual(1, grew);
            Assert.AreEqual(5f, g.Progress, 0.001f);
        }

        [Test]
        public void TheFinalTierMaturesOnceAndStops()
        {
            var g = new PoolGrowth();
            int matured = 0;
            g.Matured += () => matured++;
            g.Add(10000);
            g.Add(10000);
            Assert.IsTrue(g.IsFinal);
            Assert.IsTrue(g.IsMature);
            Assert.AreEqual(1, matured);
        }

        [Test]
        public void TiersGetBiggerRoomierAndHungrier()
        {
            for (int i = 1; i < PoolGrowth.Tiers.Length; i++)
            {
                Assert.Greater(PoolGrowth.Tiers[i].Scale, PoolGrowth.Tiers[i - 1].Scale);
                Assert.Greater(PoolGrowth.Tiers[i].Capacity, PoolGrowth.Tiers[i - 1].Capacity);
                Assert.Greater(PoolGrowth.Tiers[i].Need, PoolGrowth.Tiers[i - 1].Need);
            }
            Assert.LessOrEqual(PoolGrowth.Tiers[PoolGrowth.Tiers.Length - 1].Capacity, Genome.MaxParts);
        }

        [Test]
        public void DeathNeverCostsATier()
        {
            var g = new PoolGrowth();
            g.Add(PoolGrowth.Tiers[0].Need + 10);
            g.Setback(0.3f);
            Assert.AreEqual(1, g.Index);
            Assert.AreEqual(7f, g.Progress, 0.001f);
        }
    }

    public class PlanetTests
    {
        [Test]
        public void PlanetsGetNamesAndRerollsChangeThem()
        {
            var rng = new System.Random(9);
            var p = PlanetIdentity.Generate(rng);
            Assert.IsFalse(string.IsNullOrEmpty(p.Name));
            var names = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 20; i++)
            {
                p.Reroll(rng);
                names.Add(p.Name);
                Assert.That(p.Hue, Is.InRange(0f, 1f));
            }
            Assert.Greater(names.Count, 10);
        }

        [Test]
        public void EveryBiomeIsCompleteAndRerollsReachThemAll()
        {
            var biomes = PlanetSettings.Instance.Biomes;
            Assert.GreaterOrEqual(biomes.Count, 13);
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var b in biomes)
            {
                Assert.IsNotNull(b, "an empty slot in PlanetSettings.Biomes");
                Assert.IsTrue(names.Add(b.name), $"{b.name} is listed twice");
                Assert.IsFalse(string.IsNullOrEmpty(b.Blurb), b.name);
                Assert.That(b.Food, Is.GreaterThan(0f), b.name);
                Assert.That(b.Crowd, Is.GreaterThan(0f), b.name);
                Assert.That(b.Grazers + b.Hunting, Is.GreaterThan(0), b.name);
            }
            var seen = new System.Collections.Generic.HashSet<BiomeProfile>();
            var rng = new System.Random(3);
            var p = PlanetIdentity.Generate(rng);
            for (int i = 0; i < 600; i++) { p.Reroll(rng); seen.Add(p.Biome); }
            Assert.AreEqual(biomes.Count, seen.Count);
        }

        [Test]
        public void TerrainRulesScaleAddAndClampFromTheirTier()
        {
            var odds = new PoolOdds { Eddy = 0.12f, Vent = 0f };
            var rule = new TerrainRule { Feature = PoolFeatureKind.Eddy, Scale = 0f, Add = 0.1f, PerTier = 0.15f, Cap = 0.25f, FromTier = 1 };
            rule.Apply(odds, 0);
            Assert.AreEqual(0.12f, odds.Eddy, 1e-5f, "before its tier a rule does nothing");
            rule.Apply(odds, 3);
            Assert.AreEqual(0.25f, odds.Eddy, 1e-5f, "replaced, then capped");
            new TerrainRule { Feature = PoolFeatureKind.Vent, Floor = 0.25f }.Apply(odds, 2);
            Assert.AreEqual(0.25f, odds.Vent, 1e-5f, "raised to its floor");
        }

        [Test]
        public void ADeadPoolHasFewerSpeciesWhoRememberHarder()
        {
            var plain = new GameSession(4);
            plain.Planet.Biome = PlanetSettings.Instance.Find("Basalt");
            plain.SettleWorld();
            var dead = new GameSession(4);
            dead.Planet.Biome = PlanetSettings.Instance.Find("Dead");
            dead.SettleWorld();
            Assert.AreEqual(5, plain.Species.All.Count);
            Assert.AreEqual(3, dead.Species.All.Count);

            var a = plain.Species.All[0];
            var b = dead.Species.All[0];
            float a0 = a.Kinship, b0 = b.Kinship;
            plain.Species.RecordKindness(a, 0.1f);
            dead.Species.RecordKindness(b, 0.1f);
            Assert.AreEqual((a.Kinship - a0) * 2f, b.Kinship - b0, 0.001f);
        }

        [Test]
        public void AWorldThatLeansKeepsReturningToItsMood()
        {
            int Count(PlanetClimate climate)
            {
                int frost = 0;
                climate.Shifted += m => { if (m == Mood.Frost) frost++; };
                for (int i = 0; i < 20000; i++) climate.Tick(1f);
                return frost;
            }
            int plain = Count(new PlanetClimate(new System.Random(5)));
            int leaning = Count(new PlanetClimate(new System.Random(5), () => Mood.Frost));
            Assert.Greater(leaning, plain * 1.3f);
        }
    }
}
