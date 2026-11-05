using System;

namespace Gloop
{
    /// <summary>Generates silly, memorable species names; you'll be hearing them for three stages.</summary>
    public static class NameForge
    {
        static readonly string[] Heads = { "Snor", "Blip", "Gloo", "Wob", "Murk", "Ziz", "Pud", "Fen", "Quil", "Ooz", "Thrum", "Nib", "Skrim", "Dol", "Bulb", "Vex", "Mop", "Kel" };
        static readonly string[] Tails = { "lings", "ps", "oids", "umps", "ites", "oozles", "ers", "kins", "ibbles", "angs", "ogs", "ules" };

        public static string Next(Random rng) => Heads[rng.Next(Heads.Length)] + Tails[rng.Next(Tails.Length)];
    }
}
