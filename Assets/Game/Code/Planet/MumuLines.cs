using System;

namespace Gloop
{
    /// <summary>Everything the planet has to say for itself.</summary>
    public static class MumuLines
    {
        public static string ForMood(Mood mood, Random rng)
        {
            string[] set;
            switch (mood)
            {
                case Mood.Frost: set = new[] { "Brr. I'm in one of my cold moods. Grow some fuzz.", "Frost! Everything's sluggish. Me included.", "I've decided on winter. No, I won't be taking questions." }; break;
                case Mood.Scorch: set = new[] { "Oof, running a fever. Hope you brought a shell.", "Scorch time! Things will get crispy.", "I feel hot and irritable. Keep moving, little one." }; break;
                case Mood.Bloom: set = new[] { "Ooh, I'm feeling generous. Eat up!", "It's a Bloom! Food everywhere. You're welcome.", "Mmm. Lovely mood. Everything's growing." }; break;
                default: set = new[] { "Ahh. Back to normal. Whatever that is.", "Feeling fine. Don't get used to it.", "A nice mild spell. Enjoy it, it won't last." }; break;
            }
            return set[rng.Next(set.Length)];
        }

        public static string ForDeath(int generation) =>
            generation < 4 ? $"Oh dear. Well, there's always generation {generation}!" :
            generation < 8 ? $"Generation {generation}, hatching now. I'm saving the fossils." :
            $"Generation {generation}. You do keep trying, don't you? I admire that.";
    }
}
