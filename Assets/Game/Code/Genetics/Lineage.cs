using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>The behaviour you keep repeating hardens into who your descendants are.</summary>
    public enum Instinct { Undecided, Hunter, Grazer, Diplomat }

    /// <summary>A permanent record of how the player's line has lived. Drives instinct and epilogue.</summary>
    public sealed class Lineage
    {
        public int Generation = 1;
        public int Deaths, PlantsEaten, MeatEaten, Kills, Friendships;
        /// <summary>Your past forms, kept for the fossil record and the ending.</summary>
        public readonly List<Genome> Forms = new List<Genome>();

        public Instinct Instinct
        {
            get
            {
                float hunter = MeatEaten * 0.5f + Kills * 2f;
                float grazer = PlantsEaten * 0.5f;
                float diplomat = Friendships * 8f;
                if (hunter + grazer + diplomat < 8f) return Instinct.Undecided;
                if (diplomat >= hunter && diplomat >= grazer) return Instinct.Diplomat;
                return hunter >= grazer ? Instinct.Hunter : Instinct.Grazer;
            }
        }

        public Traits Apply(Traits t)
        {
            switch (Instinct)
            {
                case Instinct.Hunter: t.Bite *= 1.25f; t.Speed *= 1.08f; break;
                case Instinct.Grazer: t.Armor += 0.08f; t.FrostGuard += 0.15f; t.HeatGuard += 0.15f; break;
                case Instinct.Diplomat: t.Charm += 0.3f; break;
            }
            return t;
        }

        public static string Describe(Instinct i)
        {
            switch (i)
            {
                case Instinct.Hunter: return "Hunter. Harder bites, quicker movement, a long list of enemies.";
                case Instinct.Grazer: return "Grazer. Tough hide, broad climate tolerance.";
                case Instinct.Diplomat: return "Diplomat. Other species listen when you call.";
                default: return "Undecided. No behaviour has hardened into instinct.";
            }
        }
    }
}
