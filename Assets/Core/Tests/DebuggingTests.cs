using Groundwork.Motion;
using NUnit.Framework;

namespace Core.Tests
{
    public class InfiniteStashTests
    {
        [Test]
        public void ResourcesAreReturnedWhenSwitchedOff()
        {
            int held = 12;
            var stash = new InfiniteStash<int>();
            stash.Sustain(true, () => held, v => held = v, v => System.Math.Max(v, 999));
            Assert.AreEqual(999, held);
            held -= 50; // spent while infinite
            stash.Sustain(false, () => held, v => held = v, v => System.Math.Max(v, 999));
            Assert.AreEqual(12, held, "back to what it was before");
        }

        [Test]
        public void StayingOffChangesNothing()
        {
            int held = 7;
            var stash = new InfiniteStash<int>();
            stash.Sustain(false, () => held, v => held = v, v => 999);
            Assert.AreEqual(7, held);
        }
    }

    public class EaseTests
    {
        [Test]
        public void EasesStartAtZeroAndEndAtOne()
        {
            Assert.AreEqual(0f, Ease.OutCubic(0f), 1e-5f);
            Assert.AreEqual(1f, Ease.OutCubic(1f), 1e-5f);
        }
    }
}
