using System;
using System.Text;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// What the pool is made of. Each part is built from a particular mix, so where you feed decides
    /// what you can become: grazing makes sugar, hunting makes protein, rock and ice give minerals,
    /// and the glowing things give lumen.
    /// </summary>
    public enum Nutrient { Sugar, Protein, Mineral, Lumen }

    /// <summary>A small immutable-by-convention bundle of nutrient counts.</summary>
    [Serializable]
    public struct NutrientBag
    {
        public static readonly Nutrient[] All = (Nutrient[])Enum.GetValues(typeof(Nutrient));

        public int Sugar, Protein, Mineral, Lumen;

        public NutrientBag(int sugar, int protein = 0, int mineral = 0, int lumen = 0)
        {
            Sugar = sugar;
            Protein = protein;
            Mineral = mineral;
            Lumen = lumen;
        }

        public static NutrientBag Of(Nutrient n, int amount)
        {
            var b = new NutrientBag();
            b[n] = amount;
            return b;
        }

        public int this[Nutrient n]
        {
            get
            {
                switch (n)
                {
                    case Nutrient.Sugar: return Sugar;
                    case Nutrient.Protein: return Protein;
                    case Nutrient.Mineral: return Mineral;
                    default: return Lumen;
                }
            }
            set
            {
                switch (n)
                {
                    case Nutrient.Sugar: Sugar = value; break;
                    case Nutrient.Protein: Protein = value; break;
                    case Nutrient.Mineral: Mineral = value; break;
                    default: Lumen = value; break;
                }
            }
        }

        public int Total => Sugar + Protein + Mineral + Lumen;
        public bool IsEmpty => Total == 0;

        /// <summary>True when this bag holds at least as much of every nutrient as the cost.</summary>
        public bool Covers(NutrientBag cost)
        {
            foreach (var n in All) if (this[n] < cost[n]) return false;
            return true;
        }

        public static NutrientBag operator +(NutrientBag a, NutrientBag b) =>
            new NutrientBag(a.Sugar + b.Sugar, a.Protein + b.Protein, a.Mineral + b.Mineral, a.Lumen + b.Lumen);

        public static NutrientBag operator -(NutrientBag a, NutrientBag b) =>
            new NutrientBag(a.Sugar - b.Sugar, a.Protein - b.Protein, a.Mineral - b.Mineral, a.Lumen - b.Lumen);

        /// <summary>Scales every count, rounding down. Used for refunds and death losses.</summary>
        public NutrientBag Scaled(float k) => new NutrientBag(
            Mathf.FloorToInt(Sugar * k), Mathf.FloorToInt(Protein * k), Mathf.FloorToInt(Mineral * k), Mathf.FloorToInt(Lumen * k));

        /// <summary>Rich text such as "3 sugar  2 mineral", each count in its nutrient's colour.</summary>
        public string ToRichText(NutrientBag? held = null, bool names = true)
        {
            var sb = new StringBuilder();
            foreach (var n in All)
            {
                if (this[n] <= 0) continue;
                bool short_ = held.HasValue && held.Value[n] < this[n];
                Color c = short_ ? Palette.Rose : Palette.ForNutrient(n);
                if (sb.Length > 0) sb.Append("  ");
                sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{this[n]}{(names ? " " + Name(n) : Glyph(n))}</color>");
            }
            return sb.Length == 0 ? "free" : sb.ToString();
        }

        public static string Name(Nutrient n) => n.ToString().ToLowerInvariant();

        /// <summary>One-letter tag for tight spaces.</summary>
        public static string Glyph(Nutrient n) => n.ToString().Substring(0, 1);

        public override string ToString() => $"S{Sugar} P{Protein} M{Mineral} L{Lumen}";
    }
}
