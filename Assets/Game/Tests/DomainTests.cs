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
