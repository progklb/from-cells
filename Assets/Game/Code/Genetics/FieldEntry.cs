using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// A field guide's entry for the player's creature, written from its genome: what it looks like, how it
    /// eats and moves, what it senses, how it protects itself, and what that makes it like to meet. It is
    /// rewritten as the body changes, so the editor always says what you have made, in plain words.
    /// </summary>
    public static class FieldEntry
    {
        public static string Describe(Genome g, SizeClass size, int legsToWalk)
        {
            var t = g.ComputeTraits();
            bool jointed = size.Jointed;
            int filters = g.Count(PartKind.Filter), jaws = g.Count(PartKind.Jaw), whips = g.Count(PartKind.Flagellum);
            int cilia = g.Count(PartKind.Cilia), jets = g.Count(PartKind.Jet), eyes = g.Count(PartKind.Eyespot);
            int spines = g.Count(PartKind.Spike), plates = g.Count(PartKind.Shell), glands = g.Count(PartKind.Toxin);
            int fur = g.Count(PartKind.Fuzz), lures = g.Count(PartKind.Lure);
            var b = new StringBuilder();

            // Looks.
            string noun = string.IsNullOrEmpty(size.Title) ? "creature" : size.Title.ToLowerInvariant();
            string looks = $"{Shape(g, jointed)}, {ColourName(g.Primary)} {noun}";
            b.Append(Capital(Article(looks))).Append(' ').Append(looks);
            if (!string.IsNullOrEmpty(size.Likeness)) b.Append(", ").Append(size.Likeness);
            b.Append(". ");

            // Eating.
            string mouth = jointed ? "grazing snout" : "fringed mouth";
            string biters = jointed ? "claws" : "mandibles";
            if (filters > 0 && jaws > 0)
                b.Append($"It eats whatever it finds: motes swept up by its {Plural(mouth, filters)}, and smaller creatures caught in its {biters}. ");
            else if (filters > 0)
                b.Append(filters > 1
                    ? $"It sweeps a wide path through the water with {Number(filters)} {Plural(mouth, filters)}, taking every drifting mote it passes. "
                    : $"It sweeps drifting motes out of the water with a {mouth}. ");
            else if (jaws > 0)
                b.Append($"A hunter: it closes its {biters} on anything smaller than itself, and leaves the drifting motes alone. ");
            else
                b.Append("It has no mouth to speak of, and lives on the grit it brushes against. ");

            // Moving.
            int legs = cilia;
            bool walks = jointed && size.CanLeaveWater && legs >= legsToWalk;
            var moves = new List<string>();
            if (cilia > 0) moves.Add(jointed ? $"{Number(legs)} {Plural("leg", legs)}" : $"{Number(cilia / 2)} {Plural("row", cilia / 2)} of beating cilia");
            if (whips > 0) moves.Add(jointed ? "a tail fan" : whips > 1 ? $"{Number(whips)} whip-like tails" : "a whip of a tail");
            if (moves.Count > 0) b.Append($"It gets about on {Join(moves)}");
            else b.Append("It drifts wherever the water takes it");
            if (jets > 0) b.Append(", and can bolt in an instant on a jet of water");
            b.Append(walks ? ". It is strong enough to walk out of the sea. " : ". ");

            // Senses.
            int pairs = eyes / 2;
            if (pairs == 0) b.Append("It has no eyes, and knows the world only as far as it can touch. ");
            else if (pairs == 1) b.Append(jointed ? "A pair of stalked eyes keep watch for movement. " : "A pair of eyespots tell it light from shadow. ");
            else b.Append($"{Capital(Number(pairs))} pairs of eyes give it a wide view of the water around it. ");

            // Protection.
            var guards = new List<string>();
            if (spines > 0) guards.Add(jointed ? "horns that wound whatever bites it" : "spines that prick whatever bites it");
            if (plates > 0) guards.Add(plates > 2 ? "a heavy carapace" : "plates of carapace");
            if (glands > 0) guards.Add("a gland that leaves a cloud of toxin behind it when it bolts");
            if (fur > 0) guards.Add("a coat of fine hairs against the cold");
            if (guards.Count > 0) b.Append($"It carries {Join(guards)}. ");
            if (lures > 0) b.Append("A soft glowing lure puts other creatures at ease, and hunters are slow to notice it. ");

            // Temperament.
            b.Append(Temperament(t, filters, jaws, spines + glands, jets));
            return b.ToString().TrimEnd();
        }

        static string Temperament(Traits t, int filters, int jaws, int weapons, int jets)
        {
            if (jaws > 0 && weapons > 0) return "Bold and well armed: best admired from a distance.";
            if (jaws > 0) return "Quick to take a meal, and quick to make enemies.";
            if (weapons > 0) return "It means no harm, but it is not worth the trouble of eating.";
            if (t.Armor > 0.2f) return "Slow to frighten, and hard to hurt.";
            if (jets > 0) return "Wary and quick, it keeps to the edge of things.";
            return "Timid and soft, it keeps to the shallows, where the large things cannot follow.";
        }

        static string Shape(Genome g, bool jointed)
        {
            float girth = 0f;
            foreach (var x in g.Girth) girth += x;
            girth /= Mathf.Max(1, g.Girth.Length);
            float build = girth / Mathf.Max(0.5f, g.Length);
            string form = jointed ? "segmented" : "soft";
            if (build > 1.15f) return $"plump, {form}";
            if (build < 0.7f) return $"long, slender";
            return jointed ? "segmented" : "rounded";
        }

        /// <summary>A plain name for a colour: its lightness and its hue.</summary>
        public static string ColourName(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            string light = v > 0.8f && s < 0.45f ? "pale " : v < 0.4f ? "dark " : "";
            if (s < 0.18f) return v > 0.75f ? "pale grey" : v < 0.35f ? "charcoal" : "grey";
            float deg = h * 360f;
            string hue =
                deg < 15f ? "red" :
                deg < 40f ? "rust" :
                deg < 65f ? "ochre" :
                deg < 90f ? "olive" :
                deg < 150f ? "green" :
                deg < 190f ? "teal" :
                deg < 250f ? "blue" :
                deg < 290f ? "violet" :
                deg < 335f ? "rose" : "red";
            return light + hue;
        }

        static string Article(string phrase) => "aeiou".IndexOf(char.ToLowerInvariant(phrase[0])) >= 0 ? "an" : "a";

        static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        static string Plural(string word, int n) => n == 1 ? word : word + "s";

        static string Number(int n) => n switch
        {
            1 => "one", 2 => "two", 3 => "three", 4 => "four", 5 => "five", 6 => "six", 7 => "seven", 8 => "eight",
            _ => n.ToString(),
        };

        static string Join(List<string> parts)
        {
            if (parts.Count == 1) return parts[0];
            return string.Join(", ", parts.GetRange(0, parts.Count - 1)) + " and " + parts[parts.Count - 1];
        }
    }
}
