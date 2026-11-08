using System.Text;
using UnityEngine;

namespace LongMemory
{
    /// <summary>What the pool's field notes need to know about the player's progress.</summary>
    public interface IPoolLessons
    {
        bool Guidance { get; }
        bool Hatched { get; }
        bool InCutscene { get; }
        float Travelled { get; }
        int Eaten { get; }
        float VigorFraction { get; }
        bool OtherInView { get; }
        bool Pulsed { get; }
        /// <summary>A peace signal has reached another cell.</summary>
        bool Befriended { get; }
        bool Witnessed { get; }
        bool LabOpened { get; }
        int Capacity { get; }
        bool KnowsJets { get; }
        bool HasJets { get; }
        bool Dashed { get; }
        bool InCurrent { get; }
        bool NearVent { get; }
        bool NearJelly { get; }
        bool NearIce { get; }
        bool NearHusk { get; }
        int MoodShifts { get; }
        Mood Mood { get; }
        /// <summary>Whether the line has eaten this nutrient yet.</summary>
        bool Tasted(Nutrient n);
        /// <summary>How many parts the line knows beyond the ones it was born with.</summary>
        int NewPartsKnown { get; }
        /// <summary>Puts a few of each untasted food within reach, so the checklist can't stall.</summary>
        void OfferFoods();
        /// <summary>Starts the scene in which the player sees a body that has changed.</summary>
        void RequestWitness();
    }

    /// <summary>
    /// The pool's curriculum. Core lessons come in a fixed order, each waiting for the last; the
    /// situational ones wait until the core is done and the thing they describe is on screen.
    ///
    /// The core runs: swim, eat, grow, vigor; taste every food your mouth can take; signal peace to
    /// another cell. Only then does the pool show a hunter feeding, and with it the idea that a body
    /// can change.
    /// </summary>
    public static class PoolLessons
    {
        public static void Teach(PoolGuide guide, IPoolLessons s)
        {
            if (!s.Guidance) return;
            bool swum = false, fed = false, grown = false, toldVigor = false, tasting = false, met = false, evolved = false;
            bool Calm() => s.Hatched && !s.InCutscene;
            bool TastedAll() => s.Tasted(Nutrient.Sugar) && s.Tasted(Nutrient.Mineral) && s.Tasted(Nutrient.Lumen);
            // Situational notes only once the core lessons are over.
            bool Settled() => evolved && s.LabOpened && Calm();

            guide.Add(new Lesson
            {
                Title = "Welcome to the pool",
                Body = "WASD, or hold the left mouse button, to swim towards the cursor. The wheel zooms.",
                Ready = Calm,
                Learned = () => s.Travelled > 14f,
                MinTime = 3f, MaxTime = 25f,
                Shown = () => swum = true,
            });
            guide.Add(new Lesson
            {
                Title = "Eat",
                Body = "The green motes are sugars. Your filter mouth takes them in: swim through them.",
                Reveal = HudPart.Hint,
                Ready = () => swum && Calm(),
                Learned = () => s.Tasted(Nutrient.Sugar),
                MaxTime = 40f,
                Shown = () => fed = true,
            });
            guide.Add(new Lesson
            {
                Title = "Grow",
                Body = "Everything you eat feeds your growth. Fill the bar and your line grows larger.",
                Reveal = HudPart.Summary | HudPart.Growth,
                Ready = () => fed && s.Tasted(Nutrient.Sugar) && Calm(),
                MinTime = 6f,
                Shown = () => grown = true,
            });
            guide.Add(new Lesson
            {
                Title = "Vigor",
                Body = "Living costs vigor; eating restores it. When it runs out this generation ends, and the next hatches with a little less.",
                Reveal = HudPart.Vigor,
                Ready = () => grown && Calm(),
                MinTime = 7f,
                Shown = () => toldVigor = true,
            });
            guide.Add(new Lesson
            {
                Title = "Taste the pool",
                LiveBody = () => TasteList(s),
                Reveal = HudPart.Wallet,
                Ready = () => toldVigor && Calm(),
                Learned = TastedAll,
                MinTime = 6f,
                Persistent = true,
                Shown = () => { tasting = true; s.OfferFoods(); },
            });
            guide.Add(new Lesson
            {
                Title = "Others",
                Body = "Other lineages share the pool; a red core marks a hostile one. Swim close to a cell and press E to signal peace. Every species remembers how you treat it.",
                Reveal = HudPart.Readouts,
                Ready = () => tasting && TastedAll() && s.OtherInView && Calm(),
                Learned = () => s.Befriended,
                MinTime = 5f,
                Persistent = true,
                Shown = () => met = true,
                Completed = s.RequestWitness,
            });
            guide.Add(new Lesson
            {
                Title = "Your body can change",
                LiveBody = () => $"What you absorb is material for new parts. Protein, from the remains of other cells, is the richest of all. Your line already knows {(s.NewPartsKnown > 1 ? "several adaptations" : "one adaptation")}: TAB opens the genome editor to see {(s.NewPartsKnown > 1 ? "them" : "it")}.",
                Reveal = HudPart.Wallet | HudPart.Log | HudPart.Tabs | HudPart.Readouts,
                Ready = () => met && s.Witnessed && Calm(),
                Learned = () => s.LabOpened,
                MinTime = 4f,
                Persistent = true,
                Shown = () => evolved = true,
            });
            guide.Add(new Lesson
            {
                Title = "Discovery",
                Body = "No line starts out knowing every part. Yours learns from what it eats, what wounds it and where it goes. Undiscovered genes show a clue in the editor.",
                Ready = () => evolved && s.LabOpened && Calm(),
                MinTime = 8f,
            });
            guide.Add(new Lesson
            {
                Title = "Room to grow",
                Body = "A small body only has room for a few genes. Each size you reach makes room for more.",
                Ready = () => evolved && s.LabOpened && s.Capacity > 4 && Calm(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Jets",
                Body = "SHIFT fires your jets: ram prey with spines, crack ice for its minerals, or get away.",
                Ready = () => evolved && s.HasJets && Calm(),
                Learned = () => s.Dashed,
                MinTime = 3f, MaxTime = 25f,
            });
            guide.Add(new Lesson
            {
                Title = "Currents",
                Body = "Moving water carries everything in it, food included. Cross at an angle, or ride it.",
                Ready = () => s.InCurrent && Settled(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Ice",
                Body = "Mineral locked in crystal. Too hard to graze, but a dash will shatter it.",
                Ready = () => s.NearIce && Settled(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Ancestral husk",
                Body = "The empty membrane of an older line. Touch it: your line can read what that body knew how to build.",
                Ready = () => s.NearHusk && Settled(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Stinging bells",
                Body = "Their threads sting anything that brushes them. Killed, they spill lumen.",
                Ready = () => s.NearJelly && Settled(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Thermal vent",
                Body = "It scalds any cell without heat tolerance, but sheds minerals constantly. A carapace resists the heat.",
                Ready = () => s.NearVent && Settled(),
                MinTime = 7f,
            });
            guide.Add(new Lesson
            {
                Title = "The planet's mood",
                Body = "The climate has shifted. Frost slows cells without insulation; scorch burns those without a carapace. The planet log tracks it.",
                Reveal = HudPart.Readouts | HudPart.Log,
                Ready = () => s.MoodShifts > 0 && Settled(),
                MinTime = 8f,
            });
        }

        /// <summary>The tasting checklist: what each food looks like, ticked off as it's eaten.</summary>
        static string TasteList(IPoolLessons s)
        {
            var b = new StringBuilder();
            Line(b, s, Nutrient.Sugar, "Sugar", "green motes, drifting everywhere");
            Line(b, s, Nutrient.Mineral, "Minerals", "pale grit that gathers around rock");
            Line(b, s, Nutrient.Lumen, "Lumen", "violet sparks. They flee, so corner them");
            return b.ToString().TrimEnd('\n');
        }

        static void Line(StringBuilder b, IPoolLessons s, Nutrient n, string name, string looks)
        {
            string swatch = ColorUtility.ToHtmlStringRGB(Palette.ForNutrient(n));
            bool done = s.Tasted(n);
            b.Append($"<color=#{swatch}>■</color>  <b>{name}</b>  ");
            b.Append(done
                ? $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Mint)}>tasted</color>"
                : $"<color=#9AA3AD>{looks}</color>");
            b.Append('\n');
        }
    }
}
