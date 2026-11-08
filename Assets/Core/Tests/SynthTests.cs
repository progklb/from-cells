using NUnit.Framework;

namespace Core.Tests
{
    public class SynthRecipeTests
    {
        [Test]
        public void StepsPlayTheirPitchesInEqualParts()
        {
            var layer = new SynthLayer { Wave = SynthWave.Sine, Level = 1f, Envelope = SynthEnvelope.Hold, Steps = new[] { 100f, 200f } };
            float t = 0.0025f; // a quarter cycle at 100 Hz, half a cycle at 200 Hz
            Assert.AreEqual(1f, layer.Sample(t, 0.2f), 1e-4f, "first half: 100 Hz");
            Assert.AreEqual(0f, layer.Sample(t, 0.7f), 1e-4f, "second half: 200 Hz");
        }

        [Test]
        public void EnvelopesShapeTheVolume()
        {
            var swell = new SynthLayer { Wave = SynthWave.Square, StartHz = 1f, EndHz = 1f, Level = 1f, Envelope = SynthEnvelope.Swell, Power = 1f };
            Assert.AreEqual(1f, swell.Sample(0.1f, 0.5f), 1e-4f, "a swell peaks in the middle");
            Assert.AreEqual(0f, swell.Sample(0.1f, 0f), 1e-4f, "and starts silent");
            var fade = new SynthLayer { Wave = SynthWave.Square, StartHz = 1f, EndHz = 1f, Level = 1f, Envelope = SynthEnvelope.Hold, FadeOut = true };
            Assert.AreEqual(0.25f, fade.Sample(0.1f, 0.75f), 1e-4f);
        }

        [Test]
        public void LayersAreMixed()
        {
            var a = new SynthLayer { Wave = SynthWave.Square, StartHz = 1f, EndHz = 1f, Level = 0.25f, Envelope = SynthEnvelope.Hold };
            var b = new SynthLayer { Wave = SynthWave.Square, StartHz = 1f, EndHz = 1f, Level = 0.5f, Envelope = SynthEnvelope.Hold };
            var recipe = new SynthRecipe { Layers = new System.Collections.Generic.List<SynthLayer> { a, b } };
            Assert.AreEqual(0.75f, recipe.Sample(0.1f, 0.5f), 1e-4f);
        }
    }
}
