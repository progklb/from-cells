using System.Text;
using UnityEngine;

namespace LongMemory
{
    /// <summary>What the tide's field notes need to know about the player's progress, and the few things they may ask for.</summary>
    public interface ITideLessons
    {
        bool Guidance { get; }
        /// <summary>Alive, the editor closed, nothing else holding the screen.</summary>
        bool Calm { get; }
        /// <summary>Body lengths swum.</summary>
        float Travelled { get; }
        bool Tasted(Nutrient n);
        bool HuskTaken { get; }
        bool LabOpened { get; }
        bool HunterNear { get; }
        bool HunterGaveUp { get; }
        bool DropNear { get; }
        bool CanAffordGrowth { get; }
        bool HasJets { get; }
        bool Dashed { get; }
        bool CanSnap { get; }
        bool Snapped { get; }
        int MoodShifts { get; }
        /// <summary>Puts a few of each untasted food within reach, so the checklist can't stall.</summary>
        void OfferFoods();
        /// <summary>Lays the first husk near the player, in the shallows.</summary>
        void PlaceFirstHusk();
        /// <summary>From now on hunters come.</summary>
        void WelcomeHunters();
    }

    /// <summary>
    /// The tide's curriculum, in the pool's manner: one idea at a time, each waiting for the last, with the
    /// HUD filling in as the ideas arrive. The core runs swim, eat, nutrients, vigor, taste every food, find
    /// a husk, open the editor; only then does the deep water open up and the hunters come. The situational
    /// notes wait until the thing they describe is in front of you.
    /// </summary>
    public static class TideLessons
    {
        public static void Teach(PoolGuide guide, ITideLessons s)
        {
            if (!s.Guidance) return;
            bool swum = false, fed = false, held = false, toldVigor = false, tasting = false, husk = false, evolved = false, deep = false;
            bool TastedAll() => s.Tasted(Nutrient.Sugar) && s.Tasted(Nutrient.Mineral) && s.Tasted(Nutrient.Lumen);
            bool Settled() => deep && s.Calm;

            guide.Add(new Lesson
            {
                Title = "A warm pool",
                Body = "WASD, or hold the left mouse button, to swim towards the cursor. Without eyes you only sense what is close.",
                Reveal = HudPart.Hint,
                Ready = () => s.Calm,
                Learned = () => s.Travelled > 8f,
                MinTime = 3f, MaxTime = 25f,
                Shown = () => swum = true,
            });
            guide.Add(new Lesson
            {
                Title = "Eat",
                Body = "The green motes are sugar. Your filter mouth draws them in: swim through them.",
                Ready = () => swum && s.Calm,
                Learned = () => s.Tasted(Nutrient.Sugar),
                MaxTime = 40f,
                Shown = () => fed = true,
            });
            guide.Add(new Lesson
            {
                Title = "Nutrients",
                Body = "What you eat is held as nutrients: sugar, grit, lumen and protein. They pay for new genes and for growing. The bar shows how close you are to the next size.",
                Reveal = HudPart.Summary | HudPart.Wallet | HudPart.Growth,
                Ready = () => fed && s.Tasted(Nutrient.Sugar) && s.Calm,
                MinTime = 6f,
                Shown = () => held = true,
            });
            guide.Add(new Lesson
            {
                Title = "Vigor",
                Body = "A bite costs vigor, and the light of a sunbeam mends it. Lose it all and the next generation carries on, with less than you held.",
                Reveal = HudPart.Vigor,
                Ready = () => held && s.Calm,
                MinTime = 6f,
                Shown = () => toldVigor = true,
            });
            guide.Add(new Lesson
            {
                Title = "Taste the pool",
                LiveBody = () => TasteList(s),
                Ready = () => toldVigor && s.Calm,
                Learned = TastedAll,
                MinTime = 6f,
                Persistent = true,
                Shown = () => { tasting = true; s.OfferFoods(); },
            });
            guide.Add(new Lesson
            {
                Title = "An ancestral husk",
                Body = "The empty membrane of an older line lies close by, glowing faintly. Swim into it: your line will read what that body knew how to build.",
                Reveal = HudPart.Log,
                Ready = () => tasting && TastedAll() && s.Calm,
                Learned = () => s.HuskTaken,
                MinTime = 5f,
                Persistent = true,
                Shown = () => { husk = true; s.PlaceFirstHusk(); },
            });
            guide.Add(new Lesson
            {
                Title = "Your body can change",
                Body = "TAB opens the genome editor. Choose a gene, then click your body where it should grow. Nutrients pay for every change, and you can undo anything before you commit.",
                Ready = () => husk && s.HuskTaken && s.Calm,
                Learned = () => s.LabOpened,
                MinTime = 4f,
                Persistent = true,
                Shown = () => evolved = true,
            });
            guide.Add(new Lesson
            {
                Title = "The deep water",
                Body = "The shallows are safe: nothing much larger than you can follow you into them. Beyond, the floor drops away. The deep water holds the grit and lumen you need to grow, and the husks of older lines, but it is hunted.",
                Reveal = HudPart.Readouts,
                Ready = () => evolved && s.LabOpened && s.Calm,
                MinTime = 8f,
                Shown = () => { deep = true; s.WelcomeHunters(); },
            });
            guide.Add(new Lesson
            {
                Title = "Hunters",
                Body = "Something larger has your scent. A hunter lunges a few times and then loses interest: outlast it, or make for water too shallow for it to follow.",
                Ready = () => s.HunterNear && Settled(),
                MinTime = 5f,
            });
            guide.Add(new Lesson
            {
                Title = "It gave up",
                Body = "Hunters tire. Each has its own patience, and when it runs out they leave you alone for a while.",
                Ready = () => s.HunterGaveUp && Settled(),
                MinTime = 4f,
            });
            guide.Add(new Lesson
            {
                Title = "Left behind",
                Body = "Something you killed left a gene behind. Take it before it dissolves. Hunters always carry one worth having.",
                Ready = () => s.DropNear && Settled(),
                MinTime = 5f,
            });
            guide.Add(new Lesson
            {
                Title = "Growing",
                Body = "You hold enough to grow. Growing is bought in the genome editor, and a bigger body has room for more genes. The world grows with you: the shallows that kept you safe will not hold the hunters of your new size.",
                Ready = () => s.CanAffordGrowth && Settled(),
                MinTime = 7f,
            });
            guide.Add(new Lesson
            {
                Title = "Jets",
                Body = "SPACE fires your jets: bolt away, or ram something with your spines.",
                Ready = () => s.HasJets && s.Calm,
                Learned = () => s.Dashed,
                MinTime = 3f, MaxTime = 25f,
            });
            guide.Add(new Lesson
            {
                Title = "Jaws",
                Body = "The right mouse button, or F, snaps your jaws at whatever is in front of you. They kill things bigger than your mouth could swallow.",
                Ready = () => s.CanSnap && s.Calm,
                Learned = () => s.Snapped,
                MinTime = 3f, MaxTime = 25f,
            });
            guide.Add(new Lesson
            {
                Title = "The planet's mood",
                Body = "The climate has shifted. Frost wears down a body without fur; scorch, one without a shell. The planet panel tracks it.",
                Ready = () => s.MoodShifts > 0 && Settled(),
                MinTime = 7f,
            });
        }

        /// <summary>The tasting checklist: what each food looks like, ticked off as it's eaten.</summary>
        static string TasteList(ITideLessons s)
        {
            var b = new StringBuilder();
            Line(b, s, Nutrient.Sugar, "Sugar", "green motes, everywhere");
            Line(b, s, Nutrient.Mineral, "Grit", "pale chips on the floor. Any mouth takes it");
            Line(b, s, Nutrient.Lumen, "Lumen", "violet motes that gather in the sunbeams");
            return b.ToString().TrimEnd('\n');
        }

        static void Line(StringBuilder b, ITideLessons s, Nutrient n, string name, string looks)
        {
            string swatch = ColorUtility.ToHtmlStringRGB(Palette.ForNutrient(n));
            bool done = s.Tasted(n);
            b.Append($"<color=#{swatch}>■</color>  <b>{name}</b>  ");
            b.Append(done
                ? $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Mint)}>tasted</color>"
                : $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Dim)}>{looks}</color>");
            b.Append('\n');
        }
    }
}
